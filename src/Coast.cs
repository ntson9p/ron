using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;
internal partial class Battle
{
    readonly Batch[] district = new Batch[2], cast = new Batch[2];
    readonly List<Batch> groundDetail = new();
    readonly Transform3D[,] breaks = new Transform3D[7,61];

    void LayoutCoast()
    {
        // The first ten lots retain the same identifiers as the artillery exercise.
        (int art, float x, float z, float width)[] layout = [
            (1,-44,-10,9), (7,-24,11,11), (0,-26,-13,14), (9,-25,21,11), (6,-27,-38,14),
            (2,45,-8,10), (7,25,11,11), (8,25,-13,14), (9,45,21,13), (6,26,-37,14),
            (2,-46,-21,10), (3,-18,-22,7), (4,-44,10,10), (1,-44,20,9),
            (3,-46,37,8), (5,-34,38,10), (3,-15,37,8), (8,-41,-39,11),
            (5,-27,-23,9), (11,-15,-45,11), (1,-55,-13,9), (3,-55,-4,7),
            (3,-54,9,8), (1,-53,18,8), (2,-63,14,9), (0,46,-20,13),
            (1,26,-22,8), (5,19,21,10), (3,29,21,8), (2,47,9,10),
            (3,56,16,8), (1,54,5,8), (4,40,-39,11), (5,14,-42,10),
            (3,15,-34,7), (11,17,39,13), (6,31,40,13), (1,56,-8,8),
            (3,57,-18,8), (8,48,37,11), (3,28,50,9), (7,-33,54,11)
        ];
        for (int i = 0; i < layout.Length; i++)
        {
            var lot = layout[i];
            if (i >= sites.Count) sites.Add(new Site { Team = lot.x < 0 ? 0 : 1, Kind = 0 });
            var b = sites[i];
            b.Pos = new(lot.x, lot.z);
            b.Art = lot.art;
            b.Width = lot.width;
        }
        if(aurelia) LayoutValley();
        // Rigid facade sections follow staggered paths sampled at 30 Hz.
        for (int j = 0; j < 7; j++)
        for (int f = 0; f <= 60; f++)
        {
            float dt = Max(0, f / 60f - (j * 5 % 7) * .038f);
            float t = Clamp01(dt * dt * 1.92f);
            var pivot = new Vector3((j - 3) / 7f, -.33f, 0);
            var rot = new Basis(Vector3.Back, (3 - j + Sin(8*j)) * t * .19f);
            breaks[j,f] = new(rot, pivot - rot * pivot + new Vector3(.042f * (j - 3) * t, -1.05f * t, .001f * j));
        }
    }
    Site PickCoastSite(Vector2 p)
    {
        if(aurelia)return PickEstate(p);
        Site found = null;
        foreach (var b in sites)
        {
            if (b.Down || b.Team != 0 && !Seen(b.Pos)) continue;
            var local = (p - Project(Ground(b.Pos))) / (b.Width * orderScale);
            if (Abs(local.X) < .46f && local.Y < .18f && local.Y > -.77f && (found == null || b.Pos.Y > found.Pos.Y)) found = b;
        }
        return found;
    }
    static float Road(Vector2 p) => Min(Abs(p.Y - Span(p.Y)) + 13 * Mathf.SmoothStep(54,73,Abs(p.X)),
        Abs(Abs(p.X)-36.5f)+12*Mathf.SmoothStep(41,48,Abs(p.Y)));

    void CoastSurface()
    {
        river.SetShaderParameter("materials", GD.Load<Texture2D>("res://assets/strait/surfaces.png"));
        // A single low-frequency control map, independent of output resolution.
        const int n = 512;
        var bytes = new byte[n*n*3];
        var noise = new FastNoiseLite { Seed = 216, Frequency = .066f, FractalOctaves = 5 };
        static byte Quant(float v) => (byte)(Clamp01(v)*255);
        for (int y=0; y<n; y++)
        {
            float z = (y+.5f)*176/n-88;
            float bend = Bend(z), edge = Bank(z);
            for (int x=0; x<n; x++)
            {
                var p = new Vector2((x+.5f)*176/n-88,z);
                float dry = noise.GetNoise2D(p.X+82,z);
                float soil = noise.GetNoise2D(p.X*1.7f,z*1.7f);
                float bank = Abs(p.X - bend)-edge;
                float roads = Road(p);
                float wear = Max(1.08f-bank*.24f,1.1f-roads*.12f);
                float pad = 0;
                foreach(var b in sites)
                {
                    float dx=Abs(p.X-b.Pos.X), dz=Abs(p.Y-b.Pos.Y);
                    if(dx>11 || dz>11) continue;
                    float d = dx + dz - b.Width*.56f;
                    pad = Max(pad,1.28f-d*.52f);
                    wear = Max(wear,1.19f-.115f*d);
                }
                int k=(x+y*n)*3;
                bytes[k]=Quant(.48f+dry*.74f+soil*.18f);
                bytes[k+1]=Quant(Max(.24f+.45f*dry,wear)+soil*.42f);
                bytes[k+2]=Quant(pad + .12f*soil);
            }
        }
        using var mask=Image.CreateFromData(n,n,false,Image.Format.Rgb8,bytes);
        river.SetShaderParameter("district",ImageTexture.CreateFromImage(mask));
    }

    static ShaderMaterial Art(string sheet, bool shadow)
    {
        var mat=Mat(shadow ? "strait/cast" : "strait/cutout");
        mat.SetShaderParameter("sheet",GD.Load<Texture2D>("res://assets/strait/"+sheet+".png"));
        mat.SetShaderParameter("plant",sheet=="grove");
        if (!shadow) mat.SetShaderParameter("street",sheet=="street");
        if(shadow) mat.RenderPriority=-6;
        return mat;
    }
    // Anchor the bottom edge of a screen-aligned sprite to its ground footprint.
    static Transform3D Upright(Vector3 p, float w, float h, float bottom, float lean = 0)
    {
        var axes = new Basis(Vector3.Right*w,Vector3.Up*(h/Cos(Tilt)),Vector3.Back*(w/Sin(Tilt)));
        return new(axes,p+new Vector3(lean*w,h*(bottom-.5f)/Cos(Tilt),0));
    }
    static Transform3D Cast(Vector3 p, float w, float h, float bottom, float lean=0)
    {
        // Project the same alpha silhouette away from the sun.
        var along = new Vector3(.65f,0,-.66f)*h;
        return new(new Basis(Vector3.Right*w,along,Vector3.Up),p+new Vector3(lean*w,.18f,0)+along*(bottom-.5f));
    }
    static Color Index(int art, float slice=0, int team=0) => new((art%6)/5f,0,slice,team);
    static readonly float[] bottoms=[.945f,.96f,.963f,.95f,.94f,.91f,.86f,.92f,.95f,.91f,.85f,.95f];

    void DrawCoastSite(Site b,float build)
    {
        float w=b.Width;
        if (Abs(b.Pos.X-focus.X)>screen.X/(2*orderScale)+w || Abs(b.Pos.Y-focus.Y)>size/(2*Sin(Tilt))+w*2.2f) return;
        if(aurelia){ DrawEstate(b,build); return; }
        int id=b.Art, sheet=id/6;
        var center=Ground(b.Pos);
        center.Y=Max(.07f,center.Y);
        var front=center+Vector3.Back*w*.31f;
        float h = w*(b.Down ? 1 : build);
        float baseY=bottoms[id];
        var home=Upright(front,w,h,baseY);
        float intensity=b.Down ? Clamp01(1-b.Age*.83f) : build;
        var tint=b.Team==0 ? new Color(.98f,1,1) : new Color(1,.966f,.91f);
        tint=tint.Darkened(.22f*Clamp01(1-b.Hp/965));
        if (!b.Down) district[sheet].Add(home,tint,Index(id,0,b.Team));
        else if(b.Age<2)
        {
            int f=Math.Clamp((int)(b.Age*30),0,60);
            for(int j=0;j<7;j++) district[sheet].Add(home*breaks[j,f],tint,Index(id,(j+1)*.1f,b.Team));
        }
        if (b.Down && b.Age>.32f || !b.Down && build<.7f)
        {
            float reveal=b.Down ? Clamp01((b.Age-.32f)*1.7f) : 1-build/.7f;
            district[1].Add(Upright(front+new Vector3(0,.02f,.04f),w,w*.8f*reveal,.85f),White(.99f),Index(10));
        }
        if(intensity>0 && !economy)
            cast[sheet].Add(Cast(center+Vector3.Back*w*.16f,w,w*intensity,baseY),White(.46f),Index(id));
        shadows.Add(Shadow(center+new Vector3(w*.05f,.16f,.04f*w),w*1.65f,w*1.59f),White(.99f));
    }
    void FlushCoast()
    {
        foreach(var mat in leaves)mat.SetShaderParameter("clock_time",time);
        if(aurelia)
        {
            foreach(var layer in estates)layer.Flush();
            ruins.Flush();
            return;
        }
        foreach(var layer in district) layer.Flush();
        foreach(var layer in cast) layer.Flush();
    }

    void CoastScenery()
    {
        for(int i=0;i<2;i++)
        {
            string sheet=i==0?"port":"base";
            var sprites=Card(Art(sheet,false));
            sprites.SubdivideWidth=1;
            district[i]=new(this,sprites,350,"Buildings"+i);
            cast[i]=new(this,Card(Art(sheet,true)),64,"BuildingShadows"+i);
        }
        foreach(int z in new[]{-29,0,29}) Highway(z);
        foreach(var site in sites) SetFootprint(site,true);
        var trees=Scenery(Card(Art("grove",false)),3200,"Canopy");
        var shade=Scenery(Card(Art("grove",true)),2400,"ProjectedCanopy");
        var under=Scenery(Card(haze,true),3800,"AmbientShade");
        Streets(under);
        groundTufts=Scenery(Card(Art("grove",false)),1800,"Gardens");
        groundDetail.Add(groundTufts); groundDetail.Add(shade);
        var rng=new Random(351);
        float[] roots=[.944f,.955f,.939f,.97f,.87f,.86f];
        void Plant(Vector2 p, int id, float size)
        {
            if(Abs(p.X)>87 || Abs(p.Y)>87 || Road(p)<3.38f) return;
            var at=Ground(p); at.Y=Max(.07f,at.Y);
            bool tree=id<4;
            if((tree || id==5) && (at.Y<=.11f || Abs(p.X-Bend(p.Y))<Bank(p.Y)+.54f)) return;
            foreach(var b in sites)
                if(p.DistanceSquaredTo(b.Pos)<Pow(b.Width*.39f+size*.16f,2)) return;
            float lean=id==0?.19f:0;
            float height=size*Rnd(rng,.89f,1.1f);
            float warmth=Rnd(rng,.74f,1.03f);
            Color tone=new(warmth*.99f,warmth,Min(1,warmth+.058f));
            (id==5?groundTufts:trees).Add(Upright(at,size,height,roots[id],lean),tone,Index(id));
            if(tree)
            {
                shade.Add(Cast(at,size,height,roots[id],lean),White(.48f),Index(id));
                if(size>3.6f && Abs(p.X)>18)
                {
                    nav.SetPointSolid(Cell(p)); forest.Add((p,size));
                }
            }
            at.Y+=.035f;
            under.Add(Shadow(at,size*1.34f,size*1.19f),White(tree?.65f:.84f));
        }
        // Limestone outcrops, isolated palms, then denser groves outside town.
        for(int j=0;j<640;j++)
        {
            float z=Rnd(rng,-86,86);
            var p=new Vector2(Bend(z)+(rng.Next(2)*2-1)*(Bank(z)+Rnd(rng,-.5f,1.1f)),z);
            if(rng.NextSingle()<.48f+.27f*Sin(z*.82f))
                Plant(p,4,Rnd(rng,.45f,1.75f));
        }
        for(int i=0;i<189;i++)
        {
            var core=new Vector2(Rnd(rng,-85,85),Rnd(rng,-85,85));
            if(Abs(core.X)<49 && Abs(core.Y)<43) continue;
            int species=rng.Next(4);
            for(int j=0;j<17;j++)
            {
                var p=core+new Vector2(Rnd(rng,-7,7),Rnd(rng,-7,7));
                int id=j%4==0?rng.Next(6):species;
                Plant(p,id,Rnd(rng,2.4f,6.7f)*(id>=4?.56f:1));
            }
        }
        foreach(var b in sites)
        {
            for(int j=0;j<8;j++)
            {
                var p=b.Pos+Vector2.FromAngle(j*2.399f+b.Pos.X)*(b.Width*.46f+Rnd(rng,.42f,1.23f));
                int id=j%3==0?rng.Next(4):5;
                if (id==5 && j%2==0) continue;
                Plant(p,id,id<4?Rnd(rng,3.2f,5.3f):Rnd(rng,1.3f,2.4f));
            }
        }
        for(int j=0;j<2;j++)
        for(float z=-52;z<50;z+=Rnd(rng,4,7))
        {
            float sign=j==0?-1:1;
            var p=new Vector2(Bend(z)+sign*(Bank(z)+1.33f),z);
            if(Abs(z-Span(z))<5.6f) continue;
            Plant(p,rng.Next(5)==0?2:0,Rnd(rng,3.7f,5.4f));
            Plant(p+new Vector2(.73f*sign,.26f),5,1.54f);
            Plant(p+new Vector2(.54f*sign,-.73f),4,1.32f);
        }
    }

    void Streets(Batch shade)
    {
        var props=Scenery(Card(Art("street",false)),120,"StreetFurniture");
        void Prop(int item,float x,float z,float w,float h)
        {
            float bottom=item switch { 0=>.95f, 1=>.965f, 2=>.842f, _=>.94f };
            var point=new Vector2(x,z);
            var at=Ground(point);
            float dep=item<2?1.23f:item==5?1.47f:.56f;
            props.Add(Upright(at+Vector3.Back*dep,w,h,bottom),White(),Index(item));
            shade.Add(Shadow(at+new Vector3(.18f,.06f,-.01f),item<2?w:1.52f*w,item<2?h*1.94f:h*1.5f));
            // Reserve parked vehicles and plaza furniture on the movement grid.
            nav.SetPointSolid(Cell(point));
            if(item<2 || item==5)
            {
                nav.SetPointSolid(Cell(point+Vector2.Up));
                nav.SetPointSolid(Cell(point+Vector2.Down));
            }
            if(item>=2)
            {
                nav.SetPointSolid(Cell(point+Vector2.Left));
                nav.SetPointSolid(Cell(point+Vector2.Right));
            }
        }
        Prop(5,-30,-6,4.13f,3.92f);
        Prop(5,30,-7,3.87f,3.67f);
        Prop(5,53,-27,3.63f,3.52f);
        foreach(int side in new[]{-1,1})
        {
            Prop(0,side*38.14f,side*15,2.76f,2.68f);
            Prop(1,side*34.87f,-side*10,3.23f,2.87f);
            Prop(2,side*46,side*1.84f,3.82f,3.24f);
            Prop(3,side*32.12f,-16,3.39f,2.94f);
            Prop(3,side*31.88f,-11,3.51f,3.13f);
            Prop(4,side*20,6,4.12f,3.68f);
            Prop(4,side*18,-36,4,3.38f);
        }
        Prop(1,-38.17f,-20,3.21f,2.86f);
        Prop(2,-31.6f,30.81f,3.8f,3.27f);
        Prop(0,38.12f,20.2f,2.78f,2.61f);
        Prop(3,-40.78f,14,3.02f,2.97f);
        Prop(3,41.12f,-11,3.02f,2.97f);
        Shape light=new();
        Color iron=C("475155");
        light.Frustum(0,0,0,.14f,.102f,.48f,7,iron);
        light.Frustum(0,.42f,0,.067f,.049f,2.83f,6,iron);
        light.Beam(new(0,3.23f,0),new(.58f,3.51f,0),.078f,iron);
        light.Box(.77f,3.53f,0,.51f,.083f,.214f,iron);
        light.Box(.79f,3.47f,0,.448f,.056f,.157f,C("fff0b7"));
        var lamps=Scenery(light.Mesh(solid),96,"Lamps");
        for(int k=-1;k<=1;k+=2)
        {
            foreach(float x in new[]{33.57f,39.43f})
            for(int j=-4;j<=4;j++)
            {
                var p=new Vector2(k*x,j*9.66f+(j%3==0?4.78f:0));
                var v=Ground(p);
                lamps.Add(At(v,(x>36?k:-k)>0?PI:0));
                shade.Add(Shadow(v,.68f,.72f));
            }
        }
    }
    void Highway(int z)
    {
        var m=new Shape();
        Color rail=C("d9d5c2"), steel=C("3c5963"), deck=C("6a6b66"), yellow=C("ffa338");
        Vector3 Mid(float x,float y,float off)=>new(x,.88f-.4f*x*x/81+y,off);
        for(int i=-9;i<9;i++)
        {
            var a=Mid(i,0,0); var b=Mid(i+1,0,0);
            m.Beam(a-Vector3.Up*.15f,b-Vector3.Up*.15f,.30f,deck,6.35f);
            if(i%3==0) m.Beam(a+Vector3.Up*.008f,b+Vector3.Up*.008f,.033f,rail,.1f);
            foreach(int k in new[]{1,-1})
            {
                void Strip(float y,float dist,float width,float d,Color col)=>m.Beam(Mid(i,y,k*dist),Mid(i+1,y,k*dist),width,col,d);
                Strip(.018f,2.31f,.024f,.124f,rail);
                Strip(-.17f,2.93f,.5f,.68f,rail);
                Strip(-.4f,3.17f,.29f,.09f,steel);
                Strip(.65f,3.09f,.069f,.072f,rail);
                Strip(.36f,3.09f,.05f,.06f,steel);
                m.Block(Mid(i,.35f,k*3.09f),new(.079f,.73f,.089f),Basis.Identity,steel);
                if(Abs(i)==4 || Abs(i)==8)
                {
                    m.Block(Mid(i,-.53f,k*2.75f),new(.65f,1.17f,.77f),Basis.Identity,rail);
                    m.Block(Mid(i,.37f,k*3.09f),new(.24f,1,.28f),Basis.Identity,rail);
                    m.Block(Mid(i,.95f,k*3.09f),new(.17f,.13f,.18f),Basis.Identity,yellow);
                }
                if(Abs(i)==6)
                {
                    var baseAt=Mid(i,0,k*3.1f);
                    float high=z==0?4.82f:2.48f;
                    m.Block(baseAt+Vector3.Up*(high*.5f),new(.23f,high,.26f),Basis.Identity,rail);
                    m.Block(baseAt+Vector3.Up*(high-.35f),new(.25f,.41f,.28f),Basis.Identity,steel);
                    m.Block(baseAt+Vector3.Up*high,new(.24f,.17f,.27f),Basis.Identity,yellow);
                    if(z==0) for(int j=0;j<5;j++)
                    {
                        var top=baseAt+Vector3.Up*(high-.2f-j*.43f);
                        m.Beam(top,Mid(Sign(i)*(j+.15f),.23f,k*3.1f),.044f,rail);
                        if(j%2==0) m.Beam(top,Mid(Sign(i)*(8.8f-j*.39f),.23f,k*3.1f),.048f,steel);
                    }
                }
            }
        }
        Put(m.Mesh(solid),"Viaduct",At(new(Bend(z),0,z)));
    }
}
