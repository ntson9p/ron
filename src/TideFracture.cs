using Godot;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        readonly record struct Parcel(int Group,int Start,int Count,string Name);
        readonly record struct Scar(Vector3 Hit,float When,Round Shot,List<Chip> Chips=null,Fall[] Settled=null);
        class Site
        {
            public int Id;
            public string Name;
            public MeshInstance3D Model,Debris,Pile;
            public ShaderMaterial Failure;
            public ArrayMesh Split;
            public Vector3[] Points;
            public Vector3[] Normals;
            public Vector2[] Uv;
            public Color[] Paint;
            public Task<Queue<Cutter>> Cutting;
            public Queue<Cutter> Upload;
            public Task<Shape> Settling;
            public Task<Remnant> Rebuild;
            public Remnant PendingWall;
            public readonly List<MeshInstance3D> Loose=new();
            public Mesh Undamaged;
            public SunTile OriginalSun,LastSun;
            public int[] Indices;
            public Rect2 Bounds;
            public Vector3 Center;
            public float Size;
            public int Chunks;
            public bool Cleared;
        }
        readonly Dictionary<int,Site> sites=new();
        Parcel[] LoadParcels(int era){
            var data=Godot.FileAccess.GetFileAsBytes($"res://assets/tide/lots{PortFile(era)}.dat");
            using var input=new BinaryReader(new MemoryStream(data));
            var lots=new Parcel[data.Length/36];
            for(int i=0;i<lots.Length;i++)
                lots[i]=new(input.ReadInt32(),input.ReadInt32(),input.ReadInt32(),
                    System.Text.Encoding.ASCII.GetString(input.ReadBytes(24)).TrimEnd('\0'));
            return lots;
        }
        // The light baker preserves face order. Split only the two blocks that
        // contain multiple lots. Shared trees, cars and street lamps stay put.
        void DivideBlock(BinaryReader reader,int block,int total,Parcel[] lots){
            using var rest=new MemoryStream();
            int cursor=0;
            void SkipTo(int end){
                if(end<cursor||end>total)throw new InvalidDataException("Parcel outside city geometry");
                if(end>cursor)rest.Write(reader.ReadBytes((end-cursor)*80));
            }
            for(int i=0;i<lots.Length;i++){
                var lot=lots[i];
                if(lot.Group!=block)continue;
                SkipTo(lot.Start);
                var node=Put(ReadShell(reader,lot.Count,stone,ref triangles),lot.Name);
                node.Layers=5;
                Register(30+i,lot.Name,node);
                cursor=lot.Start+lot.Count;
            }
            SkipTo(total);
            if(rest.Length==0)return;
            rest.Position=0;
            using var props=new BinaryReader(rest);
            Put(ReadShell(props,(int)rest.Length/80,stone,ref triangles),"Street furniture").Layers=5;
        }
        void Register(int id,string label,MeshInstance3D node){
            using var a=node.Mesh.SurfaceGetArrays(0);
            var box=node.GetAabb();
            var p=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            Rect2 rect=new(Chart(p[0]),Vector2.Zero);
            // Project the reflection onto the sea plane. Even at the
            // lowest tide line (240) and maximum ripple displacement a
            // point this far inland cannot be sampled by the water shader.
            bool reflected=false;
            foreach(var v in p){
                rect=rect.Expand(Chart(v));
                if(!reflected){
                    var onWater=v+Vector3.Back*(Cos(Tilt)/S*v.Y);
                    reflected=Local(onWater).Y>=207;
                }
            }
            if(!reflected)node.Layers&=~4u;
            // ReadShell writes one flat normal and paint value per quartet.
            // Keep the same decoded values the GPU sees, once per face.
            static T[] PerFace<T>(T[] data){
                var result=new T[data.Length/4];
                for(int i=0;i<result.Length;i++)result[i]=data[4*i];
                return result;
            }
            sites.Add(id,new Site{Id=id,Name=label,Model=node,Points=p,Indices=a[(int)Mesh.ArrayType.Index].AsInt32Array(),
                Normals=PerFace(a[(int)Mesh.ArrayType.Normal].AsVector3Array()),Paint=PerFace(a[(int)Mesh.ArrayType.Color].AsColorArray()),
                Uv=a[(int)Mesh.ArrayType.TexUV].AsVector2Array(),
                Bounds=rect.Grow(.1f),Center=box.GetCenter(),Size=Math.Clamp(box.Size.Length()*.007f,.54f,1.32f)});
        }

        // Orthographic picking in the same basis as the renderer. The nearest
        // visible triangle wins, including when a roof overlaps another block.
        Site Aim(Vector2 map,out Vector3 hit){
            Site best=null;hit=default;
            float z=float.NegativeInfinity;
            foreach(var s in sites.Values){
                if(!s.Bounds.HasPoint(map)||port.Damage.ContainsKey(s.Id))continue;
                port.Walls.TryGetValue(s.Id,out var wall);
                var ix=s.Indices;var p=s.Points;
                List<int> faces=null;
                if(wall!=null&&!wall.Tiles.TryGetValue(Remnant.Tile(map),out faces))continue;
                int count=faces?.Count??ix.Length/3;
                for(int i=0;i<count;i++){
                    int j=faces==null?3*i:faces[i];
                    var a=wall==null?p[ix[j]]:wall.Surface[j];
                    var b=wall==null?p[ix[j+1]]:wall.Surface[j+1];
                    var c=wall==null?p[ix[j+2]]:wall.Surface[j+2];
                    var u=Chart(b-a);var v=Chart(c-a);var t=map-Chart(a);
                    float d=u.Cross(v);
                    if(Abs(d)<.0001f)continue;
                    float m=t.Cross(v)/d,n=u.Cross(t)/d;
                    if(m<0||n<0||m+n>1)continue;
                    var x=a+(b-a)*m+(c-a)*n;
                    if(x.Y<-.01f||x.Z<=z)continue;
                    best=s;z=x.Z;hit=x;
                }
            }
            return best;
        }

        // Cut every face on the same oblique lattice, including long window
        // bands and roof slabs. Neighbouring faces share one motion per cell.
        readonly record struct Corner(Vector3 P,Vector2 Uv,Vector3 Grid){
            public Corner Mix(Corner b,float t)=>new(P.Lerp(b.P,t),Uv.Lerp(b.Uv,t),Grid.Lerp(b.Grid,t));
        }
        static Vector3 Lattice(Vector3 p)=>new((p.X+.27f*p.Y-.16f*p.Z)/15,
            (p.Y+.08f*p.X+.11f*p.Z)/12,(p.Z-.25f*p.Y+.12f*p.X)/15);
        class Cutter
        {
            readonly List<Vector3> points=new(),normals=new();
            readonly List<Vector2> light=new(),cells=new();
            readonly List<Color> palette=new();
            readonly List<int> indices=new();
            public readonly HashSet<Vector2> Keys;
            Cutter(HashSet<Vector2> keys)=>Keys=keys;
            Vector3 normal;
            Color color;
            void Slice(ReadOnlySpan<Corner> poly){
                var lo=poly[0].Grid;var hi=lo;
                for(int i=1;i<poly.Length;i++){lo=lo.Min(poly[i].Grid);hi=hi.Max(poly[i].Grid);}
                var low=(lo+Vector3.One*.0001f).Floor();
                var high=(hi-Vector3.One*.0001f).Floor();
                int axis=(int)(high-low).MaxAxisIndex();
                if(high[axis]>low[axis]){
                    float plane=Floor((low[axis]+high[axis]+1)*.5f);
                    Span<Corner> l=stackalloc Corner[14],r=stackalloc Corner[14];
                    int nl=0,nr=0;
                    var prev=poly[^1];float a=prev.Grid[axis]-plane;
                    foreach(var cur in poly){
                        float b=cur.Grid[axis]-plane;
                        if(a*b<0){
                            var mid=prev.Mix(cur,a/(a-b));
                            l[nl++]=r[nr++]=mid;
                        }
                        if(b<=0)l[nl++]=cur;
                        if(b>=0)r[nr++]=cur;
                        prev=cur;a=b;
                    }
                    if(nl>=3)Slice(l[..nl]);
                    if(nr>=3)Slice(r[..nr]);
                    return;
                }
                var q=((lo+hi)*.5f).Floor();
                var key=new Vector2(q.X+512*q.Y,q.Z);
                Keys.Add(key);
                int start=points.Count;
                foreach(var v in poly){
                    points.Add(v.P);light.Add(v.Uv);normals.Add(normal);palette.Add(color);cells.Add(key);
                }
                for(int i=2;i<poly.Length;i++){indices.Add(start);indices.Add(start+i-1);indices.Add(start+i);}
                // Give the fresh break on a large slab a rough concrete edge.
                // Only edges on a cutting plane need thickness.
                for(int i=0;i<poly.Length;i++){
                    var a=poly[i];var b=poly[(i+1)%poly.Length];
                    var segment=b.P-a.P;
                    if(segment.LengthSquared()<22)continue;
                    var da=(a.Grid-a.Grid.Round()).Abs();
                    var db=(b.Grid-b.Grid.Round()).Abs();
                    var delta=da+db;
                    if(Min(delta.X,Min(delta.Y,delta.Z))>.0003f)continue;
                    var edge=segment.Cross(normal).Normalized();
                    var depth=normal*1.81f;
                    int k=points.Count;
                    points.Add(a.P);points.Add(b.P);points.Add(b.P-depth);points.Add(a.P-depth);
                    for(int j=0;j<4;j++){
                        light.Add(a.Uv);normals.Add(edge);cells.Add(key);
                        palette.Add(new Color(.41f,.387f,.336f,1));
                    }
                    indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                    indices.Add(k);indices.Add(k+2);indices.Add(k+3);
                }
            }
            public static Queue<Cutter> Cut(Site s){
                var keys=new HashSet<Vector2>();
                var batches=new Queue<Cutter>();
                var part=new Cutter(keys);
                batches.Enqueue(part);
                Span<Corner> face=stackalloc Corner[3];
                for(int i=0;i<s.Indices.Length;i+=3){
                    // Keep the buffer upload small enough for a single frame.
                    if(part.points.Count>=8700){
                        part=new Cutter(keys);
                        batches.Enqueue(part);
                    }
                    for(int j=0;j<3;j++){
                        int a=s.Indices[i+j];
                        var p=s.Points[a];
                        face[j]=new(p,s.Uv[a],Lattice(p));part.normal=s.Normals[a/4];part.color=s.Paint[a/4];
                    }
                    part.Slice(face);
                }
                return batches;
            }
            public void Bake(ArrayMesh mesh){
                using var arr=new Godot.Collections.Array();
                arr.Resize((int)Mesh.ArrayType.Max);
                arr[(int)Mesh.ArrayType.Vertex]=points.ToArray();
                arr[(int)Mesh.ArrayType.Normal]=normals.ToArray();
                arr[(int)Mesh.ArrayType.Color]=palette.ToArray();
                arr[(int)Mesh.ArrayType.TexUV]=light.ToArray();
                arr[(int)Mesh.ArrayType.TexUV2]=cells.ToArray();
                arr[(int)Mesh.ArrayType.Index]=indices.ToArray();
                mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arr);
            }
        }
        // Workers only process immutable geometry and value types. Scene and
        // GPU operations stay on the main thread. Switching ports discards
        // the old Site instances, so obsolete work cannot affect the new city.
        void ScheduleCut(Site s){
            if(s.Cutting!=null||s.Split!=null)return;
            int era=age;
            s.Cutting=Task.Run(()=>Cutter.Cut(s));
            s.Settling=Task.Run(()=>RubbleGeometry(s,era));
        }
        void Prepare(Site s,bool finish=true){
            if(s.Split==null){
                ScheduleCut(s);
                s.Upload=s.Cutting.GetAwaiter().GetResult();
                s.Cutting=null;
                s.Chunks=s.Upload.Peek().Keys.Count;
                s.Split=new ArrayMesh();
                s.Failure=(ShaderMaterial)stone.Duplicate();
                s.Failure.SetShaderParameter("breaking",true);
            }
            while(s.Upload!=null){
                s.Upload.Dequeue().Bake(s.Split);
                s.Split.SurfaceSetMaterial(s.Split.GetSurfaceCount()-1,s.Failure);
                if(s.Upload.Count==0)s.Upload=null;
                if(!finish)break;
            }
        }
        // Erase long baked cast shadows as their source falls. The base of the
        // rubble keeps its ambient occlusion. Only update the small mask on impact.
        const int ShadeW=672,ShadeH=378;
        readonly byte[] released=new byte[ShadeW*ShadeH];
        ImageTexture clearance;
        void UploadShade(){
            using var im=Image.CreateFromData(ShadeW,ShadeH,false,Image.Format.R8,released);
            if(clearance==null){clearance=ImageTexture.CreateFromImage(im);sea.SetShaderParameter("cleared",clearance);}
            else clearance.Update(im);
        }
        void ReleaseShade(Site s){
            sunDirty=true;
            foreach(var v in s.Points){
                if(v.Y<5)continue;
                int x=(int)((v.X-.98f*v.Y)*.5f);
                int y=(int)((v.Z+.185f*v.Y)*S*.5f);
                if(x>=0&&x<ShadeW&&y>=0&&y<ShadeH&&released[y*ShadeW+x]==255)continue;
                for(int j=Math.Max(0,y-5);j<=Math.Min(ShadeH-1,y+5);j++)
                    for(int i=Math.Max(0,x-6);i<=Math.Min(ShadeW-1,x+6);i++){
                        int k=j*ShadeW+i;
                        int d=(i-x)*(i-x)+(j-y)*(j-y)*2;
                        released[k]=Math.Max(released[k],(byte)Math.Clamp((46-d)*11,0,255));
                    }
            }
            UploadShade();
        }
        void RestoreDamage(){
            sunDirty=true;
            Array.Clear(released);UploadShade();
            foreach(var s in sites.Values){
                if(!Localized(s))continue;
                s.Undamaged??=s.Model.Mesh;
                s.Model.Mesh=port.Walls.TryGetValue(s.Id,out var remnant)?remnant.Display:s.Undamaged;
            }
            foreach(var r in port.Rounds)PlanDamage(sites[r.Id],r.Hit);
            foreach(var pair in port.Damage)Break(sites[pair.Key],pair.Value);
        }
        void RestoreCity(){
            port.Rounds.Clear();port.Damage.Clear();
            port.Breaches.Clear();port.Walls.Clear();
            foreach(var ship in port.Fleet)ship.Reload=0;
            foreach(var s in sites.Values){
                s.Cleared=false;
                s.Cutting=null;s.Settling=null;s.Upload=null;
                s.PendingWall=null;s.Rebuild=null;
                ClearFalling(s);
                s.Model.Visible=true;
                s.Debris?.QueueFree();s.Debris=null;
                s.Pile?.QueueFree();s.Pile=null;
                s.Split=null;s.Failure=null;
            }
            if(age!=2)parts[103].Node.Visible=true;
            RestoreDamage();
            Notice("Buildings restored");
        }
        void Break(Site s,Scar scar){
            s.Model.Visible=false;
            if(s.Id==9&&age!=2)parts[103].Node.Visible=false;
            if(port.Clock-scar.When>=3.38f){
                RaiseRubble(s);
                s.Debris=s.Pile;s.Pile=null;
                ReleaseShade(s);s.Cleared=true;
                return;
            }
            Prepare(s);
            s.Failure.SetShaderParameter("contact",scar.Hit);
            s.Failure.SetShaderParameter("fell_at",scar.When);
            s.Debris=Put(s.Split,"Fracture");
            s.Debris.Layers=s.Model.Layers;s.Debris.ExtraCullMargin=170;
        }
        // Compact static wreckage follows the actual footprint, including
        // separate wings. Do not leave the animated high-detail mesh on the GPU.
        static Shape RubbleGeometry(Site s,int era){
            var m=new Shape();
            var rng=new Random(933+s.Id);
            float Rand()=>rng.NextSingle();
            var ground=new Dictionary<Vector2I,int>();
            // Sample broad roof faces, not only the narrow facade geometry.
            // Large roofs leave debris in the centre of the footprint as well.
            for(int j=0;j<s.Indices.Length;j+=3){
                var a=s.Points[s.Indices[j]];
                var b=s.Points[s.Indices[j+1]];
                var c=s.Points[s.Indices[j+2]];
                if(Max(a.Y,Max(b.Y,c.Y))<2)continue;
                int n=1+(int)(Abs((b-a).Cross(c-a).Y)/32);
                for(int i=0;i<n;i++){
                    float x=Rand(),y=Rand();
                    if(x+y>1){x=1-x;y=1-y;}
                    var tile=(Vector2I)(Local(a+x*(b-a)+y*(c-a))/12).Round();
                    ground[tile]=ground.GetValueOrDefault(tile)+(n>1?5:1);
                }
            }
            var colors=new[]{C("47413c"),C("74675a"),C("928779"),C("393637"),C("5f564e"),era==2?C("48616b"):C("90563c")};
            foreach(var (tile,count) in ground){
                var p=District((Vector2)tile*12);
                float size=Min(1,.53f+count*.025f);
                float h=Min(13,2+Sqrt(count)*.86f)*(.68f+.62f*Rand());
                m.Rock(p+Vector3.Up*.68f,new(13*size,h*.7f,12*size),C("393330"),6);
                for(int i=0;i<6;i++){
                    var a=p+new Vector3(Rand()*13-6,.7f+Rand()*h,Rand()*13-6);
                    var b=Yaw(-.71f+Rand()*1.7f)*new Basis(Vector3.Right,Rand()-.5f);
                    var w=new Vector3(3+Rand()*9,1+Rand()*3,2+Rand()*5)*size;
                    m.Block(a,w,b,colors[rng.Next(colors.Length)]);
                    if(i==3&&Rand()<.26f){
                        var rot=Yaw(-.71f)*new Basis(Vector3.Right,Rand()*.85f-.28f);
                        m.Block(a+Vector3.Up*3,new(17,2,10),rot,colors[2]);
                        for(int k=-1;k<=1;k++)
                            m.Beam(a+rot.X*(k*4)+Vector3.Up*3,a+rot.X*(k*4)+rot.Y*9,.57f,C("3c3129"));
                    }
                    if(i==1&&Rand()<.24f){
                        var end=a+new Vector3(5*Rand()-3,h+9*Rand(),6*Rand()-3);
                        m.Beam(a,end,1.73f,C("292728"));
                        m.Beam(end,end+b.X*6,.68f,C("5f4838"));
                    }
                }
            }
            return m;
        }
        void RaiseRubble(Site s){
            if(s.Pile!=null)return;
            var m=s.Settling?.GetAwaiter().GetResult()??RubbleGeometry(s,age);
            s.Settling=null;
            s.Pile=Put(m.Mesh(rubblePaint),"Collapsed "+s.Name);
            s.Pile.Layers=s.Model.Layers;
        }
    }
}
