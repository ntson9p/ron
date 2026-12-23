using System;
using System.Collections.Generic;
using Godot;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;

internal partial class Battle
{
    readonly HashSet<Vector2I> permanent = new();
    readonly List<(Vector2 Start,Vector2 Dir,float Length,float Width)> tracks = new();
    readonly List<(Vector2 Center,float Angle,Vector2 Radius)> fields = new();
    ImageTexture fieldChart;
    ImageTexture levels;
    ColorRect grade;
    Batch scars;
    readonly (Vector3 position,float radius,float born)[] marks=new (Vector3,float,float)[80];
    int lastMark;
    void LightMap()
    {
        var data=new byte[185*185];
        for(int i=0;i<185;i++)
            for(int j=0;j<185;j++)
                data[i+j*185]=(byte)(255*Clamp01(Ridge(i*176f/184-88,j*176f/184-88)/9));
        using var image=Image.CreateFromData(185,185,false,Image.Format.R8,data);
        levels=ImageTexture.CreateFromImage(image);
        var mat=Mat("aurelia/scorch");
        mat.SetShaderParameter("atlas",GD.Load<Texture2D>("res://assets/aurelia/earth.png"));
        mat.RenderPriority=-7;
        scars=new Batch(this,Card(mat,true),marks.Length,"Scorch");
        var effectsLayer=new CanvasLayer {Layer=0};
        grade=new ColorRect {Material=Mat("meridian/light"), MouseFilter=Control.MouseFilterEnum.Ignore};
        AddChild(effectsLayer);effectsLayer.AddChild(grade);
        grade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }
    void Atmosphere()
    {
        grade.Visible=true;
        var tonemap=(ShaderMaterial)grade.Material;
        tonemap.SetShaderParameter("economy",economy);
        tonemap.SetShaderParameter("clock_time",time);
        tonemap.SetShaderParameter("focus",focus);
        tonemap.SetShaderParameter("field",Delta(screen));
        foreach(var mark in marks)
        {
            float t=time-mark.born;
            if(t>22 || mark.radius<=0 || !Seen(Xz(mark.position)))continue;
            scars.Add(Shadow(mark.position,mark.radius,mark.radius*.92f),White(Clamp01((22-t)*.2f)));
        }
        scars.Flush();
    }
    readonly List<ShaderMaterial> leaves = new();
    static float Bearing(int z) => z==0?.455f:z<0?.15f:.224f;
    Vector2 Crossing(int z) => new(Bend(z),z);
    Vector2 Across(int z,float x,float d=0) => Crossing(z)+new Vector2(x,d).Rotated(Bearing(z));
    Vector2 BridgeLocal(Vector2 p)
    {
        int z=Span(p.Y);
        return (p-Crossing(z)).Rotated(-Bearing(z));
    }
    static bool OnArch(Vector2 local, float width=2.84f) => Abs(local.X)<=11 && Abs(local.Y)<=width;
    static float Deck(float x) => 2.52f-1.34f*x*x/121;
    Vector2 TankLane(Vector2 p)
    {
        var v=BridgeLocal(p);
        if(Abs(v.X)>12.5f || Abs(v.Y)>3.42f)return p;
        var center=Across(Span(p.Y),v.X,Mathf.Clamp(v.Y,-1.14f,1.14f));
        return nav.IsPointSolid(Cell(center))?p:center;
    }
    float RawRidge(float x,float z)
    {
        float dist=Abs(x-Bend(z))-Bank(z);
        float high=Mathf.SmoothStep(29,69,Max(Abs(x),Abs(z)));
        float h=1.16f+.15f*Sin(x*.38f)*Cos(z*.29f)+.24f*Sin(x*.12f+z*.18f);
        h+=high*(2+1.59f*Cos(x*.16f+z*.09f)+2.46f*Sin(z*.25f-x*.07f));
        h+=1.44f*Clamp01(1-((x+32)*(x+32)+(z+17)*(z+17))*.0044f);
        return Max(.045f,h*Mathf.SmoothStep(-.4f,3.45f,dist));
    }
    void LayoutValley()
    {
        (int art,int x,int z,float width)[] lots=[
            (2,-41,-10,10), (6,-26,8,10), (0,-31,-17,16), (3,-38,17,11), (7,-14,-18,7),
            (4,34,-16,9), (7,22,-5,8), (1,34,12,14), (8,20,17,8), (6,39,-22,12),
            (9,-43,-21,10),(5,-32,-6,9),(4,-45,3,10),(10,-53,-11,10),
            (1,-54,-24,13),(5,-48,15,8),(8,-16,3,7),(4,-21,18,8),
            (7,-37,29,7),(6,-45,40,11),(4,-55,33,8),(3,-14,-42,11),
            (4,-22,-50,9),(8,-3,-43,8),(5,-9,-56,7),(2,-61,15,9),
            (7,-56,4,7),(0,50,-4,16),(5,31,-3,9),(2,39,-6,9),
            (4,46,9,9),(5,43,19,8),(3,53,27,12),(8,22,34,8),
            (2,11,38,9),(4,2,45,9),(6,11,52,10),(7,-5,52,8),
            (8,34,-44,9),(4,40,-36,10),(3,50,-30,11),(7,7,-49,7)
        ];
        string[] names=["Citadel","Duomo","Temple","Power station","Offices","Palazzo","Mech hangar","Bastion","Rail battery","Triumphal arch","Arcology"];
        for(int i=0;i<lots.Length;i++)
        {
            var l=lots[i]; var b=sites[i];
            // Preserve the surveyed footprints as taller silhouettes gain extra headroom.
            b.Art=l.art; b.Width=l.width*Epochs.Library[b.Art].Cell/Estate.Library[b.Art].Cell; b.Pos=new(l.x,l.z); b.Title=names[l.art];
            b.Team=l.x<Bend(l.z)?0:1;
        }
        PrepareTerraces();
        void Way(float width, params Vector2[] points)
        {
            for(int j=1;j<points.Length;j++)
            {
                var vec=points[j]-points[j-1];
                tracks.Add((points[j-1],vec.Normalized(),vec.Length(),width));
            }
        }
        Way(2.25f,new(-86,0),new(-58,6),new(-50,-2),new(-39,-5),new(-29,-12),new(-19,-10),
            Across(0,-10),Across(0,10),new(19,9),new(28,5),new(39,3),new(55,-12),new(82,-15));
        Way(1.95f,new(-78,-44),new(-44,-36),new(-22,-27),new(-7,-32),Across(-29,-10),Across(-29,10),
            new(38,-29),new(58,-21),new(86,-26));
        Way(1.75f,new(-78,39),new(-51,29),new(-32,24),Across(29,-10),Across(29,10),new(7,32),new(22,27),new(47,32),new(78,54));
        Way(1.18f,new(-17,-76),new(-8,-44),new(-7,-32),new(-20,-17),new(-21,-7),new(-31,9),new(-32,24),new(-40,44),new(-46,83));
        Way(1.4f,new(40,-66),new(23,-39),new(35,-28),new(29,-12),new(22,3),new(24,18),new(10,31),new(5,50),new(11,80));
        Way(1.24f,new(-54,-41),new(-36,-26),new(-49,-15),new(-38,-2),new(-39,9),new(-53,24),new(-51,29));
        Way(1.25f,new(54,-26),new(41,-15),new(43,-1),new(31,6),new(28,18),new(40,27),new(42,53));
        Way(1,new(-17,-10),new(-12,-16),new(4,-25),new(4,-31));
        fields.AddRange([
            (new(-29,16),-.46f,new(7,4.7f)), (new(-47,23),.37f,new(7,4.5f)),
            (new(-19,-36),.33f,new(7,5)),(new(-27,-43),.33f,new(4.4f,7)),
            (new(35,24),-.32f,new(5.5f,5)),(new(47,-37),-.32f,new(8,5)),
            (new(22,-17),-.39f,new(6.7f,5.2f)),(new(-7,43),.19f,new(6,4.2f)),
            (new(37,37),.17f,new(10,5)),(new(57,19),.17f,new(7,6))
        ]);
        foreach(var unit in units)
        {
            int row=unit.Row, side=unit.Team==0?-1:1, z=(unit.Group-1)*29;
            float x=12.8f+(row/10%5)*1.49f;
            float across=(row%10-4.5f)*1.18f;
            if(!massBattle)
            {
                x=13.3f+(row%12/4)*5.03f+(row%2)*1.54f;
                across=(row%4-1.5f)*5.76f;
            }
            if(unit.Kind==1){x=14.6f;across=row==152?0:row<152?-4.12f:4.12f;}
            if(!massBattle && unit.Kind==1)
            {
                x=row==151?15.45f:row<153?18.1f:22.7f;
                across=row==151?0:row==152?1.46f:row<153?-2.46f:5.05f;
            }
            unit.Home=Across(z,side*x,across);
        }
    }
    float TrackDistance(Vector2 p)
    {
        float best=20;
        foreach(var path in tracks)
        {
            var diff=p-path.Start;
            float s=Mathf.Clamp(diff.Dot(path.Dir),0,path.Length);
            best=Min(best,(diff-s*path.Dir).Length()-path.Width);
        }
        return best;
    }
    float FieldDistance(Vector2 p)
    {
        float d=80;
        foreach(var field in fields)
        {
            var edge=(p-field.Center).Rotated(-field.Angle).Abs()-field.Radius;
            d=Min(d,Max(edge.X,edge.Y));
        }
        return d;
    }
    // Low-frequency coverage map shared by all zoom levels and the tactical map.
    // Stamp distances only inside each feature's bounding box.
    void ValleyFloor()
    {
        const int n=768;
        const float step=176f/n;
        var path=new float[n*n]; var farm=new float[n*n]; var town=new float[n*n];
        Array.Fill(path,6); Array.Fill(farm,6); Array.Fill(town,6);
        void Stamp(float[] layer,Vector2 center,Vector2 reach,Func<Vector2,float> distance)
        {
            Vector2 low=(center-reach+Vector2.One*88)/step, high=(center+reach+Vector2.One*88)/step;
            for(int j=Math.Max(0,(int)low.Y);j<Math.Min(n,(int)high.Y+1);j++)
            for(int i=Math.Max(0,(int)low.X);i<Math.Min(n,(int)high.X+1);i++)
            {
                int k=j*n+i;
                layer[k]=Min(layer[k],distance(new((i+.5f)*step-88,(j+.5f)*step-88)));
            }
        }
        foreach(var t in tracks)
        {
            var h=t.Dir*(t.Length*.5f);
            Stamp(path,t.Start+h,h.Abs()+Vector2.One*6,p=>{
                var q=p-t.Start;
                return (q-t.Dir*Mathf.Clamp(q.Dot(t.Dir),0,t.Length)).Length()-t.Width;
            });
        }
        foreach(var s in sites)
            Stamp(town,s.Pos,Vector2.One*16,p=>s.Pad.Distance(p)-.44f);
        foreach(var f in fields)
            Stamp(farm,f.Center,Vector2.One*16,p=>{
                var v=(p-f.Center).Rotated(-f.Angle).Abs()-f.Radius;
                return Max(v.X,v.Y);
            });
        var ctrl=new byte[4*n*n];
        var chart=new byte[3*256*256];
        using var noise=new FastNoiseLite { Seed=739, Frequency=.082f, FractalOctaves=4 };
        byte Byte(float v)=>(byte)(Clamp01(v)*255);
        for(int j=0;j<n;j++)
        {
            float z=(j+.5f)*step-88, bend=Bend(z), edge=Bank(z);
            for(int i=0;i<n;i++)
            {
                float x=(i+.5f)*step-88;
                int k=j*n+i;
                float cloud=noise.GetNoise2D(x,z);
                float n1=noise.GetNoise2D(x*4+80,z*4);
                float width=path[k]-.35f*cloud-.34f*n1;
                float plaza=town[k]-.54f*n1;
                ctrl[k*4]=Byte(.51f+.55f*cloud+.37f*n1);
                ctrl[k*4+1]=Byte(.61f-width*.39f);
                ctrl[k*4+2]=Byte(.72f-plaza*.27f);
                ctrl[k*4+3]=Byte(.48f-farm[k]*.89f+n1*.45f);
                if(i%3==1 && j%3==1)
                {
                    bool bridge=OnBridge(new(x,z));
                    Color c=bridge ? C("f4d79b") : Abs(x-bend)<edge ? C("256583") : width<0?C("cda569"):
                        plaza<0?C("7e6246"):farm[k]<0?C("cb9638"):C("748458");
                    c*=1+cloud*.52f;
                    int idx=(j/3*256+i/3)*3;
                    chart[idx]=Byte(c.R); chart[idx+1]=Byte(c.G); chart[idx+2]=Byte(c.B);
                }
            }
        }
        using var mask=Image.CreateFromData(n,n,false,Image.Format.Rgba8,ctrl);
        using var map=Image.CreateFromData(256,256,false,Image.Format.Rgb8,chart);
        fieldChart=ImageTexture.CreateFromImage(map);
        river.SetShaderParameter("mask",ImageTexture.CreateFromImage(mask));
        river.SetShaderParameter("atlas",GD.Load<Texture2D>("res://assets/aurelia/earth.png"));
        river.SetShaderParameter("sea",GD.Load<Texture2D>("res://assets/strait/surfaces.png"));
    }

    readonly MeshInstance3D[] standards=new MeshInstance3D[3];
    readonly Mesh[,] silks=new Mesh[3,3];
    void Viaduct(int z)
    {
        // Three independent arch spans with a curved stone deck and voussoirs.
        var stone=new Shape(); var trim=new Shape();
        var pale=C("e6d5b8"); var gold=C("c19a62"); var iron=C("454944");
        float rail=2.93f;
        var at=At(new(Bend(z),0,z),Bearing(z));
        var rng=new Random(z+131);
        void Beam(Shape m,float x,float x1,float dy,float y,float w,float d,Color c)=>
            m.Beam(new(x,Deck(x)+dy,y),new(x1,Deck(x1)+dy,y),w,c,d);
        if(z==29)
        {
            for(int n=-28;n<28;n++)
            {
                float x=n*.39285f;
                Beam(trim,x,x+.378f,-.123f,0,.239f,6.12f,C("b9854d").Darkened(rng.NextSingle()*.23f));
                foreach(float k in new[]{-1,1})
                {
                    Beam(trim,x,x+.396f,-.34f,k*2.81f,.42f,.41f,C("75442a"));
                    Beam(trim,x,x+.396f,.72f,k*rail,.09f,.115f,C("b19768"));
                    if(n%4!=0)continue;
                    trim.Box(x,Deck(x)+.04f,k*rail,.184f,1.72f,.19f,C("563922"));
                    trim.Box(x,Deck(x)+.82f,k*rail,.196f,.146f,.2f,pale);
                    if(n%8==0)trim.Frustum(x,0,k*2.83f,.286f,.249f,Deck(x),7,C("624533"));
                }
            }
        }
        else for(int i=-22;i<22;i++)
        {
            float x=i*.5f;
            Beam(stone,x,x+.5f,-.135f,0,.27f,6.14f,C("c6c1b0"));
            foreach(int sign in new[]{-1,1})
            {
                float p=rail*sign;
                Beam(stone,x,x+.503f,.105f,p,.58f,.266f,C("b3ac92"));
                Beam(trim,x,x+.491f,.435f,p,.111f,.34f,pale.Darkened(rng.NextSingle()*.189f));
                Beam(trim,x,x+.501f,-.105f,p,.18f,.414f,C("796956"));
                if (i%7==0)
                {
                    trim.Box(x,Deck(x)+.31f,p,.46f,.9f,.46f,C("a59983"));
                    trim.Box(x,Deck(x)+.779f,p,.55f,.142f,.55f,pale);
                    if(i%14!=0)
                    {
                        trim.Frustum(x,Deck(x)+.83f,p,.088f,.051f,1.04f,6,iron);
                        trim.Frustum(x,Deck(x)+1.8f,p,.113f,.168f,.28f,6,C("ffda8a"));
                        trim.Frustum(x,Deck(x)+2.08f,p,.225f,0,.175f,6,iron);
                    }
                }
            }
        }
        if(z!=29)for(int bay=-1;bay<=1;bay++)
        {
            float mid=bay*7;
            float h=Deck(mid)-.779f;
            for(int i=0;i<18;i++)
            {
                float a=PI*i/18,b=PI*(i+1)/18;
                Vector3 Edge(float angle,float extra,float s)=>new(mid+(3.09f+extra)*Cos(angle),.041f+(h+extra)*Sin(angle),s);
                stone.Face(Edge(a,0,3),Edge(b,0,3),Edge(b,0,-3),Edge(a,0,-3),C("524840"));
                float u=mid+3.09f*Cos(a),v=mid+3.09f*Cos(b);
                foreach(float l in new[]{3f,-3f})
                {
                    stone.Face(Edge(a,0,l),new(u,Deck(u)-.12f,l),new(v,Deck(v)-.12f,l),Edge(b,0,l),C("b0a48d"));
                    float d=l*1.015f;
                    trim.Face(Edge(a,0,d),Edge(a,.283f,d),Edge(b-.011f,.283f,d),Edge(b-.011f,0,d),pale.Darkened(Rnd(rng,.02f,.25f)));
                }
            }
        }
        if(z!=29)for(int j=-3;j<=3;j+=2)
        {
            float x=j*3.5f;
            stone.Box(x,Deck(x)*.43f,0,1.02f,Deck(x)*.98f,6.12f,C("9a907e"));
            foreach(int k in new[]{-1,1})
            {
                stone.Frustum(x,0,k*2.95f,.687f,.437f,Deck(x)-.17f,8,C("a9a388"));
                trim.Frustum(x,Deck(x)-.32f,k*2.95f,.456f,.41f,.162f,8,pale);
                if(z==-29 && Abs(j)==3)
                {
                    float a=k*3.35f;
                    stone.Frustum(x,0,a,.838f,.755f,3.62f,8,C("d7b599"));
                    trim.Frustum(x,3.44f,a,.831f,.863f,.251f,8,pale);
                    trim.Frustum(x,3.69f,a,1,0,1.55f,8,C("9f4c2d"));
                    trim.Frustum(x,5.19f,a,.1f,.035f,.4f,6,gold);
                    trim.Box(x,2.898f,a+.744f,.255f,.664f,.08f,iron);
                }
            }
        }
        trim.Frustum(0,Deck(0),-rail,.089f,.047f,4.39f,7,iron);
        trim.Frustum(0,Deck(0)+4.38f,-rail,.144f,0,.39f,6,gold);
        var mat=Mat("aurelia/masonry");
        mat.SetShaderParameter("atlas",GD.Load<Texture2D>("res://assets/aurelia/earth.png"));
        if(z!=29)Put(stone.Mesh(mat),"Pont",at);
        Put(trim.Mesh(solid),"Detail",at);
        int bridgeId=z/29+1;
        for(int team=0;team<3;team++)
        {
            var cloth=new Shape();
            var dye=C(team==0?"1d65af":team==1?"c13524":"e4cf9e");
            for(int v=0;v<14;v++)
            {
                float x=v*.173f;
                float bottom=.15f+x*.145f;
                cloth.Face(new(x,bottom,0),new(x,1.23f,0),new(x+.174f,1.23f,0),new(x+.174f,bottom+.025f,0),v==2||v==3?gold:dye);
            }
            silks[bridgeId,team]=cloth.Mesh(flag);
        }
        standards[bridgeId]=Put(silks[bridgeId,2],"Standard",At(at*new Vector3(0,Deck(0)+3,-rail)));
    }

    ShaderMaterial SetArt(string name,bool plant=false,bool castLight=false)
    {
        var mat=Mat(castLight?"aurelia/cast":"aurelia/objects");
        mat.SetShaderParameter("sheet",GD.Load<Texture2D>("res://assets/aurelia/"+name+".png"));
        if(castLight){mat.RenderPriority=-6;mat.SetShaderParameter("levels",levels);}
        else if(plant){mat.SetShaderParameter("plant",true);leaves.Add(mat);}
        return mat;
    }
    void DressValley()
    {
        LightMap();
        BuildEstates();
        foreach(int z in new[]{-29,0,29}) Viaduct(z);
        var canopy=Scenery(Card(SetArt("canopy",true)),2200,"Grove");
        var projected=Scenery(new QuadMesh{Material=SetArt("canopy",false,true),SubdivideWidth=2,SubdivideDepth=2},2000,"SunShadows");
        groundDetail.Add(projected);
        var shade=Scenery(Card(haze,true),3800,"Grounding");
        var detail=Scenery(Card(SetArt("outpost")),300,"Fields");
        groundTufts=Scenery(Card(SetArt("canopy",true)),2000,"Flowers");
        groundDetail.Add(groundTufts);
        var r=new Random(303);
        void Place(Vector2 p,int id,float width,float height,bool block=false)
        {
            if(Abs(p.X)>87 || Abs(p.Y)>87 || OnBridge(p))return;
            foreach(var site in sites)
                if(site.Pad.Distance(p)<(block?width*.21f:.22f))return;
            var point=Ground(p);
            float root=id switch{0=>.94f,1=>.944f,2=>.974f,3=>.86f,4=>.884f,_=>.9f};
            var start=point;
            if(id==3)start.Z+=width*.18f;
            start.Y+=.03f;
            float a=Rnd(r,.75f,1.015f);
            var tint=new Color(a,Min(1,a*Rnd(r,.94f,1.12f)),Min(1,a*Rnd(r,.85f,1.15f)));
            (id==5 ? groundTufts : canopy).Add(Upright(start,width,height,root),tint,Index(id));
            if(width>=1.3f)
                projected.Add(Cast(point,width,height*.96f,root),White(id>=4?.32f:.52f),Index(id));
            shade.Add(Shadow(point+new Vector3(.06f*width,.074f,-.04f*width),width*1.58f,width*1.42f),White(.8f));
            if(block)
            {
                nav.SetPointSolid(Cell(p));
                forest.Add((p,width));
            }
        }
        bool Clear(Vector2 p,float radius)
        {
            if(Abs(p.X-Bend(p.Y))<Bank(p.Y)+radius || TrackDistance(p)<radius*.76f || FieldDistance(p)<.55f)return false;
            foreach(var site in sites)
                if(site.Pad.Distance(p)<radius*.62f)return false;
            return true;
        }
        // Asymmetric clusters leave the routes to all three bridges readable.
        for(int i=0;i<210;i++)
        {
            var c=new Vector2(Rnd(r,-87,87),Rnd(r,-87,87));
            if(Abs(c.X)<45 && Abs(c.Y)<40)continue;
            for(int j=0;j<9;j++)
            {
                var p=c+new Vector2(Rnd(r,-8,8),Rnd(r,-7,7));
                int id=j==0 && i%4==1?3:r.Next(9)<2?2:i%2;
                float w=Rnd(r,4.4f,8.2f)*(id==3?1.85f:1);
                if(Clear(p,w*.306f))Place(p,id,w,w*Rnd(r,.87f,1.25f),true);
            }
        }
        foreach((float x,float y,int id,float w) in new (float,float,int,float)[]{
            (-23,-19,3,9),(-21,-17,0,6),(-36,-13,1,6),(-16,-22,0,7),(-23,-24,2,6),(-20,-22,1,5),
            (-38,2,2,7),(-43,-3,1,6),(-38,5,0,5),(-20,13,1,5),(-24,11,2,4),
            (-31,31,0,8),(-31,33,3,11),(-25,36,2,7),(-28,37,0,6),(-40,37,1,7),
            (12,-15,3,8),(17,-14,0,6),(16,-10,2,5),(12,-18,0,6),(14,-15,0,5),
            (36,-13,1,6),(30,-10,2,6),(27,-29,1,5),(43,-17,0,8),
            (6,16,1,5),(3,16,0,5),(7,20,2,5),(15,12,1,4),(28,13,1,6),(30,16,2,6),
            (38,20,0,6),(24,22,3,9),(20,22,0,6),(26,21,1,6),
            (7,40,0,6),(-12,36,1,6),(-18,40,3,9),(-19,41,0,6),(-20,44,2,7),
            (0,-24,0,6),(-5,-18,1,6),(-7,-18,2,4),(-17,8,1,6)})
        {
            var p=new Vector2(x,y);
            if(Abs(x-Bend(y))>Bank(y)+1 && TrackDistance(p)>.25f)Place(p,id,w,w*(id==3?.89f:1),true);
        }
        for(int i=0;i<2;i++)
        {
            float sign=2*i-1;
            for(float z=-86;z<86;z+=Rnd(r,.34f,1.1f))
            {
                var p=new Vector2(Bend(z)+sign*(Bank(z)+Rnd(r,-.94f,1.37f)),z);
                if(Abs(BridgeLocal(p).Y)<3.45f)continue;
                float s=Rnd(r,.51f,2.38f);
                if(r.Next(4)==0 || Sin(z*.76f+i)<-.68f)
                    Place(p,3,s*1.45f,s*.67f);
                else Place(p,4,s,s*Rnd(r,.56f,.97f));
            }
        }
        for(int i=0;i<2100;i++)
        {
            var p=new Vector2(Rnd(r,-86,86),Rnd(r,-86,86));
            if(!Clear(p,.54f))continue;
            float w=Rnd(r,.46f,1.92f);
            Place(p,5,w,w*.68f);
        }
        foreach(var lot in sites)
        for(int i=0;i<6;i++)
        {
            var p=lot.Pos+Vector2.FromAngle(i*2.399f+lot.Pos.X)*lot.Width*.489f;
            if(TrackDistance(p)<.46f)continue;
            float w=Rnd(r,1.17f,2.23f);
            Place(p,5,w,w*.79f);
        }
        var fence=new Shape();
        foreach(var f in fields)
        {
            var start=f.Center+new Vector2(-f.Radius.X,f.Radius.Y).Rotated(f.Angle);
            if(!OnBridge(start) && !sites.Exists(b=>b.Pad.Distance(start)<1.2f)){
                detail.Add(Upright(Ground(start),3.73f,3.24f,.948f),White(),Index(3));
                shade.Add(Shadow(Ground(start),5,4));
            }
            Vector3? last=null;
            for(int j=0;j<=f.Radius.X*1.22f;j++)
            {
                var p=start+new Vector2(1.33f*j,0).Rotated(f.Angle);var pos=Ground(p);
                if(sites.Exists(b=>b.Pad.Distance(p)<.68f)){last=null;continue;}
                fence.Box(pos.X,pos.Y+.38f,pos.Z,.132f,.95f,.143f,C("745234"));
                if(last.HasValue)foreach(float h in new[]{.25f,.64f})fence.Beam(last.Value+Vector3.Up*h,pos+Vector3.Up*h,.091f,C("ad8655"));
                last=pos;
            }
        }
        Put(fence.Mesh(solid),"SplitRails",Transform3D.Identity);
        foreach(int z in new[]{-14,14,43,-52})
        {
            var p=new Vector2(Bend(z)-Bank(z),z);
            detail.Add(Upright(Ground(p),5.63f,4.14f,.954f),White(),Index(4));
        }
        for(int y=-82;y<=82;y++)for(int x=-82;x<=82;x++)
            if(nav.IsPointSolid(new(x,y)))permanent.Add(new(x,y));
        foreach(var site in sites)SetFootprint(site,true);
    }
}
