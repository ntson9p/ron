using System;
using System.Collections.Generic;
using Godot;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;

// Model axes in map space. All four corners, picking and navigation share this frame.
internal sealed class Plinth
{
    public readonly Estate Model;
    public readonly Vector2 Center, Half, X, Z;
    public readonly float Scale;
    public float Top;
    public float Bottom=float.PositiveInfinity;
    public MeshInstance3D Shadow;
    public ShaderMaterial Shade;
    public float Light=-1;
    public Plinth(Site b)
    {
        Model=Epochs.Library[b.Art];
        Center=b.Pos;
        X=Vector2.FromAngle(Model.Yaw);
        Z=new(-X.Y,X.X);
        Scale=b.Width/Model.Cell;
        Half=new Vector2(Model.Width,Model.Depth)*(.5f*Scale)+Vector2.One*.24f;
    }
    public Vector2 Point(float x,float z) => Center+X*x+Z*z;
    public float Distance(Vector2 p)
    {
        var v=p-Center;
        float x=Abs(X.Dot(v))-Half.X,z=Abs(Z.Dot(v))-Half.Y;
        return x>0 && z>0 ? Sqrt(x*x+z*z) : Max(x,z);
    }
    public bool Blocks(Vector2 p) => Distance(p)<=.38f;
    public Vector3 Origin => new(Center.X,Top,Center.Y);
}

internal partial class Battle
{
    const int TerrainN=184, Stride=TerrainN+1;
    const float Pitch=176f/TerrainN;
    float[] landY;
    List<Plinth>[] support;
    static int TerrainIndex(float v) => Math.Clamp((int)((v+88)/Pitch),0,TerrainN-1);

    // Blend a shallow cut and fill into each hillside. A triangle touching the
    // deck can reach one full diagonal outside it, so grade a collar as well.
    void PrepareTerraces()
    {
        landY=new float[Stride*Stride];
        support=new List<Plinth>[TerrainN*TerrainN];
        var ceiling=new float[landY.Length];
        Array.Fill(ceiling,float.PositiveInfinity);
        for(int z=0;z<Stride;z++)
        for(int x=0;x<Stride;x++)
            landY[z*Stride+x]=RawRidge(x*Pitch-88,z*Pitch-88);
        foreach(var site in sites)
        {
            var pad=site.Pad=new Plinth(site);
            float sum=0;
            for(int z=-2;z<=2;z++)
            for(int x=-2;x<=2;x++)
            {
                var p=pad.Point(x*.5f*pad.Half.X,z*.5f*pad.Half.Y);
                sum+=RawRidge(p.X,p.Y);
            }
            pad.Top=Max(.5f,sum/25)+.155f;
            float reach=pad.Half.Length()+9;
            for(int z=TerrainIndex(site.Pos.Y-reach);z<=TerrainIndex(site.Pos.Y+reach);z++)
            for(int x=TerrainIndex(site.Pos.X-reach);x<=TerrainIndex(site.Pos.X+reach);x++)
            {
                var p=new Vector2(x*Pitch-88,z*Pitch-88);
                float d=pad.Distance(p);
                if(d>9)continue;
                int j=z*Stride+x;
                float edge=d-Pitch*1.415f;
                if(edge<=0)(support[z*TerrainN+x]??=new()).Add(pad);
                // Ease the uphill cut, keeping the approach below the camera's
                // sight line. Leave water and the approaches to the bridges alone.
                float shore=Abs(p.X-Bend(p.Y))-Bank(p.Y);
                if(edge>0 && (shore<=0 || OnArch(BridgeLocal(p),3.1f)))continue;
                ceiling[j]=Min(ceiling[j],pad.Top-.12f+Max(0,edge)*.49f);
                if(d>3.9f)continue;
                float grade=pad.Top-.155f;
                float blend=Mathf.SmoothStep(landY[j]>grade?.9f:-.55f,3.9f,d);
                landY[j]=Mathf.Lerp(landY[j],grade,(1-blend)*Mathf.SmoothStep(0,1.1f,shore));
            }
        }
        for(int k=0;k<landY.Length;k++)
        {
            landY[k]=Max(.045f,Min(landY[k],ceiling[k]));
            int x=k%Stride,z=k/Stride;
            if(x==TerrainN || z==TerrainN)continue;
            var pads=support[z*TerrainN+x];
            if(pads!=null)foreach(var pad in pads)pad.Bottom=Min(pad.Bottom,landY[k]-.18f);
        }
    }
    // Use the very same diagonal as Surface(), including for moving units.
    float Ridge(float x,float z)
    {
        int i=TerrainIndex(x),j=TerrainIndex(z),k=j*Stride+i;
        float u=Clamp01((x+88)/Pitch-i),v=Clamp01((z+88)/Pitch-j);
        float a=landY[k],b=landY[k+1],c=landY[k+Stride],d=landY[k+Stride+1];
        return u+v<=1 ? a+(b-a)*u+(c-a)*v : d+(b-d)*(1-v)+(c-d)*(1-u);
    }
    float FloorHeight(Vector2 p)
    {
        var nearby=support[TerrainIndex(p.X)+TerrainN*TerrainIndex(p.Y)];
        if(nearby!=null)foreach(var pad in nearby)
            if(pad.Distance(p)<=0)return pad.Top;
        return Ridge(p.X,p.Y);
    }

    void Masonry(Shape stone, Plinth pad)
    {
        var frame=Yaw(pad.Model.Yaw);
        float x=pad.Half.X,z=pad.Half.Y;
        void Block(float u,float v,float y,float width,float depth,float height,Color color) =>
            stone.Block(pad.Origin+frame*new Vector3(u,y,v),new(width,height,depth),frame,color);
        float h=pad.Top-pad.Bottom;
        bool rustic=pad.Model.Name is "citadel" or "bastion" or "works";
        Block(0,0,-h*.5f-.056f,2*x-.04f,2*z-.04f,h,C("937959"));
        Block(0,0,-.044f,2*x-.072f,2*z-.072f,.088f,C(rustic?"927455":"a29682"));
        // Individual coping blocks cast a thin lip beyond the retaining course.
        var rng=new Random((int)(pad.Center.X*313+pad.Center.Y));
        var cap=C(rustic?"b19169":"c8b59c");
        for(int side=0;side<4;side++)
        {
            bool along=side%2==0;
            float len=2*(along?x:z-.19f), dir=side<2?1:-1;
            int count=(int)Ceiling(len/.86f);
            for(int j=0;j<count;j++)
            {
                float u=len*((j+.5f)/count-.5f), w=len/count-.014f;
                var tint=cap.Darkened(.19f*rng.NextSingle());
                if(along)Block(u,dir*(z-.094f),-.06f,w,.188f,.138f,tint);
                else Block(dir*(x-.094f),u,-.06f,.188f,w,.138f,tint);
            }
        }
    }

    // Summed coverage avoids sending empty areas of the projected square to
    // the GPU. Include a margin for the filter at the widest camera setting.
    sealed class ShadowMask
    {
        public readonly Texture2D Map;
        readonly int[] pixels;
        readonly int size,row;
        public ShadowMask(Texture2D map)
        {
            Map=map;
            using var image=map.GetImage();
            image.ClearMipmaps();
            image.Convert(Image.Format.L8);
            size=image.GetWidth();
            row=size+1;
            pixels=new int[row*row];
            var data=image.GetData();
            for(int y=0;y<size;y++)
            {
                int sum=0;
                for(int x=0;x<size;x++)
                {
                    sum+=data[y*size+x];
                    pixels[(y+1)*row+x+1]=pixels[y*row+x+1]+sum;
                }
            }
        }
        public bool Covers(Vector2 uv,float step)
        {
            int x=Math.Clamp((int)(uv.X*size)-8,0,size);
            int y=Math.Clamp((int)(uv.Y*size)-8,0,size)*row;
            int u=Math.Clamp((int)((uv.X+step)*size)+9,0,size);
            int v=Math.Clamp((int)((uv.Y+step)*size)+9,0,size)*row;
            return pixels[v+u]+pixels[y+x]>pixels[y+u]+pixels[v+x];
        }
    }
    // The shadow reuses the exact triangles of the terrain and has a separate
    // receiver on top of the plinth. Neither pass can paint over passing troops.
    void ProjectEstate(Site b,ShadowMask texture)
    {
        var pad=b.Pad;
        var center=pad.Center+new Vector2(.19f,-.18f)*b.Width;
        int x0=TerrainIndex(center.X-b.Width), z0=TerrainIndex(center.Y-b.Width);
        int nx=TerrainIndex(center.X+b.Width)+2-x0,nz=TerrainIndex(center.Y+b.Width)+2-z0;
        var positions=new Vector3[nx*nz+4];
        var uv=new Vector2[positions.Length];
        var plan=new Vector2[positions.Length];
        var idx=new int[6*((nx-1)*(nz-1)+1)];
        int n=0;
        void Vertex(int i,Vector2 p,float h)
        {
            positions[i]=new(p.X,h+.018f,p.Y);
            uv[i]=(p-center)/(2*b.Width)+Vector2.One*.5f;
            plan[i]=new(pad.X.Dot(p-pad.Center),pad.Z.Dot(p-pad.Center));
        }
        void CellFaces(int k,int row)
        {
            idx[n++]=k;idx[n++]=k+1;idx[n++]=k+row;
            idx[n++]=k+1;idx[n++]=k+row+1;idx[n++]=k+row;
        }
        for(int j=0;j<nz;j++)
        for(int i=0;i<nx;i++)
        {
            int x=x0+i,z=z0+j;
            Vertex(j*nx+i,new(x*Pitch-88,z*Pitch-88),landY[z*Stride+x]);
            var corner=new Vector2(x*Pitch-88,z*Pitch-88);
            if(i<nx-1 && j<nz-1 && (pad.Distance(corner)<.95f+Pitch*1.415f ||
                texture.Covers(uv[j*nx+i],Pitch/(2*b.Width))))CellFaces(j*nx+i,nx);
        }
        for(int i=0;i<4;i++)
            Vertex(nx*nz+i,pad.Point((i%2*2-1)*pad.Half.X,(i/2*2-1)*pad.Half.Y),pad.Top);
        CellFaces(nx*nz,2);
        Array.Resize(ref idx,n);
        var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=positions;
        arrays[(int)Mesh.ArrayType.TexUV]=uv;
        arrays[(int)Mesh.ArrayType.TexUV2]=plan;
        arrays[(int)Mesh.ArrayType.Index]=idx;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        pad.Shade=Mat("estates/shade");
        pad.Shade.RenderPriority=-6;
        pad.Shade.SetShaderParameter("shade",texture.Map);
        pad.Shade.SetShaderParameter("half_plan",pad.Half);
        mesh.SurfaceSetMaterial(0,pad.Shade);
        pad.Shadow=Put(mesh,"EstateShade",Transform3D.Identity);
    }
}
