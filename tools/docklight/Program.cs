using System.Numerics;
using System.IO.Compression;
using static System.MathF;
using V=System.Numerics.Vector3;

// Offline light transport for the North Quay mesh. Bake in horizontal X,Y and elevation Z.
class Program
{
    record Part(byte[] Label, int Site, Face[] Faces);
    class Face
    {
        public uint Paint;
        public V A,B,C,D,N;
        public int X,Y,W,H;
    }
    struct Sample
    {
        public V P,N;
        public float Sun,Sky,Weight;
    }
    const int Width=4096, Ground=1600;
    static List<Part> parts = new();
    static int height,offset;
    static Sample[] texels;
    static byte[] trees;
    static V Read(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static void ReadMesh()
    {
        using var r=new BinaryReader(File.OpenRead(port==null?"build/dock-cache/shell.raw":$"build/cities-cache/{port}.raw"));
        int count=r.ReadInt32();
        for(int i=0;i<count;i++)
        {
            var part=new Part(r.ReadBytes(40),r.ReadInt32(),new Face[r.ReadInt32()]);
            parts.Add(part);
            for(int j=0;j<part.Faces.Length;j++)
            {
                var f=part.Faces[j]=new Face{Paint=r.ReadUInt32(),A=Read(r),B=Read(r),C=Read(r),D=Read(r)};
                V n=V.Cross(f.B-f.A,f.C-f.A);
                f.N=n.LengthSquared()<1e-10f ? V.UnitZ : V.Normalize(n);
                float a=Max(V.Distance(f.A,f.B),V.Distance(f.C,f.D));
                float b=f.C==f.D?V.Distance(f.B,f.C):Max(V.Distance(f.A,f.D),V.Distance(f.B,f.C));
                int span=Min(a,b)<1.5f?10:360;
                float density=port==null?.98f:part.Site==17?0:part.Site>=100?.34f:.85f;
                f.W=Math.Min(span,1+(int)(a*density));
                f.H=Math.Min(span,1+(int)(b*density));
            }
        }
        if(port!=null)trees=r.ReadBytes((int)(r.BaseStream.Length-r.BaseStream.Position));
    }
    static void Allocate()
    {
        int x=0,y=0,row=0;
        var faces=parts.SelectMany(p=>p.Faces).OrderByDescending(f=>f.H).ToList();
        foreach(var f in faces)
        {
            if(x+f.W>Width){x=0;y+=row;row=0;}
            f.X=x;f.Y=y;row=Math.Max(row,f.H);x+=f.W;
        }
        height=y+row;
        offset=Width*height;
        Console.WriteLine($"{faces.Count} faces. Atlas {Width}x{height}, ground {Ground}x{Ground}");
        texels=new Sample[offset+Ground*Ground];
        foreach(var f in faces)
        {
            float U(int i,int dim)=>dim==1?.5f:(.14f+i)/(dim-.72f);
            for(int j=0;j<f.H;j++)
            for(int i=0;i<f.W;i++)
            {
                float u=U(i,f.W),v=U(j,f.H);
                // Interpolate in the same two triangles as the game. At the edge
                // of a triangle fan extend the plane into the unused half-texel.
                var p=v<=u||f.C==f.D ? f.A+(f.B-f.A)*u+(f.C-f.B)*v
                                      : f.A+(f.D-f.A)*v+(f.C-f.D)*u;
                texels[f.X+i+(f.Y+j)*Width]=new Sample{P=p,N=f.N};
            }
        }
        for(int j=0;j<Ground;j++)
        for(int i=0;i<Ground;i++)
            texels[offset+j*Ground+i]=new Sample{P=new V((i+.5f)*1344/Ground,(j+.5f)*756/Ground/Sin(.59f),0),N=V.UnitZ};
    }
    static float[] depth=new float[4800*4800];
    static void Triangle(V a,V b,V c,int size)
    {
        int left=(int)Max(0,Ceiling(Min(a.X,Min(b.X,c.X)))),right=(int)Min(size-1,Max(a.X,Max(b.X,c.X)));
        int top=(int)Max(0,Ceiling(Min(a.Y,Min(b.Y,c.Y)))),bottom=(int)Min(size-1,Max(a.Y,Max(b.Y,c.Y)));
        V e=b-a,f=c-a;
        float d=e.X*f.Y-e.Y*f.X;
        if(Abs(d)<1e-6f)return;
        float ux=f.Y/d,uy=-f.X/d,vx=-e.Y/d,vy=e.X/d;
        for(int y=top;y<=bottom;y++)
        {
            float u=(left-a.X)*ux+(y-a.Y)*uy,v=(left-a.X)*vx+(y-a.Y)*vy;
            for(int x=left;x<=right;x++,u+=ux,v+=vx)
                if(u>=-.0001f && v>=-.0001f && u+v<1.0001f)
                {
                    int k=y*size+x;
                    depth[k]=Max(depth[k],a.Z+e.Z*u+f.Z*v);
                }
        }
    }
    record Stage(float X,float Y,float Span,int[] Indices);
    static readonly Stage[] stages=[
        new(184,376,540,[0,1]),new(451,324,960,[2,3]),new(1167,560,570,[5,6,7]),
        new(768,358,320,[8]),new(993,139,1100,[11]),new(87,112,462,[10])];
    static Stage stage;
    static void Light(V dir,bool sun)
    {
        int size=stage==null?(sun?4800:2160):(sun?1952:1064);
        float scale=size/(stage==null?2160f:stage.Span*1.52f);
        Array.Fill(depth,float.MinValue,0,size*size);
        V s=scale*V.Normalize(V.Cross(dir,V.UnitZ)),t=V.Cross(dir,s);
        V center=stage==null?new V(672,680,64):new V(stage.X,stage.Y/Sin(.59f),20);
        float sx=size/2-V.Dot(s,center)+.5f,sy=size/2-V.Dot(t,center)+.5f;
        V Project(V p)=>new(V.Dot(p,s)+sx,V.Dot(p,t)+sy,V.Dot(p,dir));
        foreach(var part in parts.Where((p,i)=>port!=null?p.Site<100:stage==null?p.Site<4&&i!=7:stage.Indices.Contains(i)))
        foreach(var f in part.Faces)
        {
            var a=Project(f.A);var b=Project(f.B);var c=Project(f.C);
            Triangle(a,b,c,size);
            if(f.C!=f.D)Triangle(a,c,Project(f.D),size);
        }
        Parallel.For(0,(texels.Length+8191)/8192,new ParallelOptions{MaxDegreeOfParallelism=4},chunk=>{
            int end=Math.Min(texels.Length,8192*(chunk+1));
            for(int i=8192*chunk;i<end;i++)
            {
                ref var p=ref texels[i];
                float cosine=V.Dot(dir,p.N);
                if(cosine<=0)continue;
                V q=p.P+p.N*(.54f/scale);
                int x=(int)(V.Dot(q,s)+sx+.5f),y=(int)(V.Dot(q,t)+sy+.5f);
                if((uint)x>=size||(uint)y>=size)continue;
                float gap=depth[x+y*size]-V.Dot(q,dir);
                if(sun)
                    p.Sun+=gap<.18f?1:0;
                else
                {
                    p.Sky+=cosine*(gap<.38f?1:1-39/(39+gap));
                    p.Weight+=cosine;
                }
            }
        });
    }

    const int Rays=9,Hemisphere=36;
    // Height in the direct sun's projection. Keep vegetation and permanent
    // props in this layer, even when a damaged facade no longer casts shade.
    static void PermanentSun(BinaryWriter w)
    {
        const int side=1536;
        var movable=new Dictionary<int,List<(int From,int To)>>();
        using(var lots=new BinaryReader(File.OpenRead(Path.Combine(destination,$"lots{port}.dat")))){
            while(lots.BaseStream.Position<lots.BaseStream.Length){
                int group=lots.ReadInt32(),offset=lots.ReadInt32(),count=lots.ReadInt32();
                lots.ReadBytes(24);
                if(!movable.ContainsKey(group))movable[group]=new();
                movable[group].Add((offset,offset+count));
            }
        }
        Array.Fill(depth,0f,0,side*side);
        V Project(V v)=>new(v.X-.98f*v.Z+160,v.Y+.185f*v.Z+48,v.Z);
        foreach(var part in parts.Where(p=>p.Site is >=13 and <100)){
            var ranges=movable.GetValueOrDefault(part.Site);
            for(int i=0;i<part.Faces.Length;i++){
                if(ranges!=null&&ranges.Any(r=>r.From<=i&&i<r.To))continue;
                var f=part.Faces[i];
                var a=Project(f.A);var b=Project(f.B);var c=Project(f.C);
                Triangle(a,b,c,side);
                if(f.C!=f.D)Triangle(a,c,Project(f.D),side);
            }
        }
        var heights=new byte[side*side];
        for(int i=0;i<heights.Length;i++)heights[i]=(byte)Math.Clamp((int)Round(depth[i]*1.25f),0,255);
        w.Write(0x314E5553);w.Write(side);w.Write(heights);
    }
    static void Save()
    {
        Directory.CreateDirectory("assets/dock");
        using var file=File.Create(port==null?"assets/dock/quay.dat":Path.Combine(destination,port+".dat"));
        using var w=new BinaryWriter(port==null?file:new BrotliStream(file,CompressionLevel.Fastest));
        w.Write(0x51555932);
        void Layer(int x,int y,int start)
        {
            w.Write(x);w.Write(y);
            byte[] bytes=new byte[x*y*2];
            for(int i=0;i<x*y;i++)
            {
                ref var q=ref texels[i+start];
                bytes[2*i]=(byte)Round(255*q.Sun/Rays);
                bytes[2*i+1]=(byte)Round(255*q.Sky/Max(.01f,q.Weight));
            }
            w.Write(bytes);
        }
        Layer(Width,height,0);
        Layer(Ground,Ground,offset);
        var rendered=parts.Where(p=>port==null||p.Site!=17).ToList();
        w.Write(rendered.Count);
        void Vector(V p){w.Write(p.X);w.Write(p.Z);w.Write(p.Y);}
        foreach(var part in rendered)
        {
            w.Write(part.Label);w.Write(part.Site);w.Write(part.Faces.Length);
            foreach(var f in part.Faces)
            {
                w.Write(f.Paint);
                Vector(f.N);Vector(f.A);Vector(f.B);Vector(f.C);Vector(f.D);
                w.Write((f.X+.5f)/Width);w.Write((f.Y+.5f)/height);
                w.Write((f.X+f.W-.5f)/Width);w.Write((f.Y+f.H-.5f)/height);
            }
        }
        if(port!=null){w.Write(trees);PermanentSun(w);return;}
        const int N=864;
        texels=new Sample[N*N];
        foreach(var s in stages)
        {
            stage=s;
            for(int j=0;j<N;j++)
            for(int i=0;i<N;i++)
                texels[j*N+i]=new Sample{P=new V(s.X+((i+.5f)/N-.5f)*s.Span,s.Y/Sin(.59f)+((j+.5f)/N-.5f)*s.Span,0),N=V.UnitZ};
            Bake();
            w.Write(s.Span);
            Layer(N,N,0);
            Console.WriteLine($"Studio floor for group {s.Indices[0]+1}");
        }
    }
    static void Bake()
    {
        for(int i=0;i<Rays;i++)
        {
            float a=i*2.39996f,r=.024f*Sqrt(i/(float)Rays);
            Light(V.Normalize(new V(.98f+r*Cos(a),-.185f+r*Sin(a),1)),true);
        }
        if(stage==null)Console.WriteLine("Sun baked");
        int rays=stage==null?Hemisphere:19;
        for(int i=0;i<rays;i++)
        {
            float h=(i+.5f)/rays,r=Sqrt(1-h*h),a=i*2.39996f;
            Light(new V(r*Cos(a),r*Sin(a),h),false);
            if(stage==null&&i%12==11)Console.WriteLine($"Skylight {i+1}/{Hemisphere}");
        }
    }
    static string port;
    static string destination="assets/tide";
    static void Main(string[] args)
    {
        if(args.Length>0)port=int.Parse(args[0]).ToString();
        if(args.Length>1)destination=args[1];
        ReadMesh();Allocate();Bake();
        Save();
    }
}
