using System;
using Godot;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;

internal partial class Battle
{
    readonly Batch[] estates=new Batch[Epochs.Library.Length];
    readonly Bitmap[] outlines=new Bitmap[Epochs.Library.Length];
    Batch ruins;
    void BuildEstates()
    {
        var masks=new ShadowMask[estates.Length];
        for(int i=0;i<estates.Length;i++)
        {
            var model=Epochs.Library[i];
            string path="res://assets/meridian/"+model.Name;
            var paint=GD.Load<Texture2D>(path+".png");
            using var image=paint.GetImage();
            outlines[i]=new Bitmap();
            outlines[i].CreateFromImageAlpha(image,.47f);
            masks[i]=new(GD.Load<Texture2D>(path+"_shade.png"));
            var mat=Mat("estates/estate");
            mat.SetShaderParameter("paint",paint);
            mat.SetShaderParameter("height_map",GD.Load<Texture2D>(path+"_height.png"));
            mat.SetShaderParameter("slope",new Vector2(Sin(Tilt),Cos(Tilt)));
            mat.SetShaderParameter("lift",model.Lift/model.Cell);
            mat.SetShaderParameter("peak",model.Top);
            int copies=sites.FindAll(b=>b.Art==i).Count;
            estates[i]=new(this,Card(mat),7*copies,"Estate"+i);
            estates[i].Node.SetMeta("plan",new Vector3(model.Width/model.Cell,model.Depth/model.Cell,model.Yaw));
        }
        var stone=new Shape();
        foreach(var b in sites)
        {
            Masonry(stone,b.Pad);
            ProjectEstate(b,masks[b.Art]);
        }
        var paving=Mat("aurelia/masonry");
        paving.SetShaderParameter("atlas",GD.Load<Texture2D>("res://assets/aurelia/earth.png"));
        Put(stone.Mesh(paving),"Terraces",Transform3D.Identity);
        var rubble=new Shape();
        var rng=new Random(143);
        const int fragments=92;
        for(int j=0;j<fragments;j++)
        {
            float a=2.399f*j,r=.91f*Sqrt(j/(float)fragments);
            float s=Rnd(rng,.095f,.25f)*(1.12f-.54f*r);
            var rot=Yaw(a*2)*new Basis(Vector3.Right,Rnd(rng,-1,1));
            var pos=new Vector3(Cos(a)*r,.18f*(1-r)*rng.NextSingle(),Sin(a)*r);
            var col=C(j%5==0?"773921":j%3==0?"755440":"b09b81").Darkened(.39f*rng.NextSingle());
            rubble.Block(pos,new Vector3(j%11==0?s*3:s,s*.86f,s*1.28f),rot,col);
        }
        ruins=new(this,rubble.Mesh(solid),sites.Count,"Rubble");
    }
    static Transform3D EstatePose(Site b) =>
        Billboard(b.Pad.Origin+ScreenPlane.Y*(b.Pad.Model.Lift*b.Pad.Scale),b.Width);

    Site PickEstate(Vector2 p)
    {
        Site found=null;
        foreach(var b in sites)
        {
            if(b.Down || b.Team!=0 && !Seen(b.Pos))continue;
            var uv=(p-Project(EstatePose(b).Origin))/(b.Width*orderScale)+Vector2.One*.5f;
            if(uv.X<0 || uv.Y<0 || uv.X>=1 || uv.Y>=1)continue;
            var mask=outlines[b.Art];
            if(mask.GetBitv((Vector2I)(uv*(Vector2)mask.GetSize())) && (found==null || b.Pos.Y>found.Pos.Y))found=b;
        }
        return found;
    }
    void DrawEstate(Site b,float build)
    {
        var pad=b.Pad;
        float opacity=b.Down ? Clamp01(1-b.Age*1.16f) : build;
        if(opacity!=pad.Light)
        {
            pad.Light=opacity;
            pad.Shade.SetShaderParameter("strength",opacity*.84f);
        }
        var home=EstatePose(b);
        var tint=White().Darkened(.21f*Clamp01(1-b.Hp/965)+.024f*(1+Sin(b.Pos.X)));
        if(!b.Down)estates[b.Art].Add(home,tint,new Color(build,0,0,b.Team));
        else if(b.Age<2)
        {
            int frame=Math.Clamp((int)(b.Age*30),0,60);
            for(int j=0;j<7;j++)
                estates[b.Art].Add(home*breaks[j,frame],tint,new Color(1,0,j+1,b.Team));
        }
        float reveal=b.Down ? Clamp01((b.Age-.28f)*1.81f) : Clamp01(1-build/.68f);
        if(reveal>0)
        {
            var scale=new Vector3(pad.Half.X,reveal*Min(pad.Half.X,pad.Half.Y),pad.Half.Y);
            ruins.Add(new(Yaw(pad.Model.Yaw)*Basis.FromScale(scale),pad.Origin));
        }
    }
}
