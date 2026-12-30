using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        const int TowerId=3,CustomsId=6;
        bool Localized(Site s)=>Plans.ContainsKey(s.Id);

        // The outer mesh remains the authored one. This profile describes
        // only the floor plan inside the cladding, in the district's axes.
        readonly record struct FramePlan(Vector3 Origin,Basis Axes,float X,float Z,float Lobby,float Pitch,int Floors,int Bays,
            float Radius,bool Masonry=false,BuildingPlan Design=null){
            public Vector3 LocalPoint(Vector3 world)=>Axes.Transposed()*(world-Origin);
            public Vector3 World(Vector3 local)=>Origin+Axes*local;
            public float Roof=>Design?.Eaves??Lobby+Pitch*Floors;
            public bool Customs=>Masonry&&Design==null;
            public int Start{get;init;}
            public int End{get;init;}
            public FramePlan[] Wings{get;init;}
            public FramePlan SectionAt(Vector3 hit){
                float Gap(FramePlan f){
                    var p=f.LocalPoint(hit).Abs();
                    var distance=p-new Vector3(f.X,f.Roof+(f.Design?.Rise??0),f.Z);
                    return distance.Max(Vector3.Zero).LengthSquared();
                }
                var best=this;
                if(Wings!=null)foreach(var wing in Wings)if(Gap(wing)<Gap(best))best=wing;
                return best;
            }
            public Vector3 Out(Vector3 p){
                if(p.Y>=Roof-(Masonry?.45f:1))return Vector3.Up;
                return Abs(p.X)-X>Abs(p.Z)-Z?Vector3.Right*Sign(p.X):Vector3.Back*Sign(p.Z);
            }
        }
        // Construct lazily. Static fields in other parts of Tide initialize in
        // unspecified order, including the district axes and building anchors.
        static class Profiles{
            public static readonly Dictionary<int,FramePlan> All=new(){
                [TowerId]=new(District(anchors[TowerId]),Yaw(-.71f),38.5f,40.5f,19,13.5f,8,7,28),
                [CustomsId]=new(District(anchors[CustomsId]),Yaw(-.71f),44,28.5f,2,19.5f,2,5,17,true)
            };
        }
        readonly Dictionary<int,FramePlan> Plans=new();
        static FramePlan TowerPlan=>Profiles.All[TowerId];
        // Share corners only when every shader attribute agrees. The direct
        // mapped table is a bounded cache. A collision only reduces reuse.
        readonly record struct WallVertex(Vector3 Position,Vector3 Normal,Vector2 UV,Color Paint,float Burn);
        sealed class WallBatch{
            readonly List<WallVertex> points;
            readonly List<int> indices;
            readonly int[] slots;
            public int Count=>indices.Count;
            public WallVertex this[int index]=>points[indices[index]];
            public WallBatch(int capacity=48){
                points=new(capacity/2);indices=new(capacity);
                slots=new int[capacity>512?2048:128];
            }
            public void Add(Vector3 p,Vector3 n,Vector2 uv,Color tint,float soot)=>Add(new WallVertex(p,n,uv,tint,soot));
            public void Add(WallVertex v){
                int key=v.Position.GetHashCode()&(slots.Length-1);
                int prev=slots[key]-1;
                if(prev<0||points[prev]!=v){
                    prev=points.Count;points.Add(v);
                    slots[key]=prev+1;
                }
                indices.Add(prev);
            }
            public void Upload(ArrayMesh mesh,Material paint){
                int count=points.Count;
                var pos=new Vector3[count];var normals=new Vector3[count];
                var colors=new Color[count];var uv=new Vector2[count];var soot=new Vector2[count];
                for(int i=0;i<count;i++){
                    var v=points[i];pos[i]=v.Position;normals[i]=v.Normal;colors[i]=v.Paint;
                    uv[i]=v.UV;soot[i]=new(v.Burn,2);
                }
                using var arr=new Godot.Collections.Array();
                arr.Resize((int)Mesh.ArrayType.Max);
                arr[(int)Mesh.ArrayType.Vertex]=pos;
                arr[(int)Mesh.ArrayType.Normal]=normals;
                arr[(int)Mesh.ArrayType.Color]=colors;
                arr[(int)Mesh.ArrayType.TexUV]=uv;
                arr[(int)Mesh.ArrayType.TexUV2]=soot;
                arr[(int)Mesh.ArrayType.Index]=indices.ToArray();
                mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arr);
                mesh.SurfaceSetMaterial(mesh.GetSurfaceCount()-1,paint);
            }
        }
        readonly record struct Chip(Vector3 Position,int Material,Color Paint);
        sealed class Remnant{
            public List<Chip> Chips;
            public readonly Queue<WallBatch> Batches=new();
            public readonly PickSurface Surface=new();
            public float Intact;
            public float StruckAt;
            public SunTile Sun;
            public readonly Dictionary<int,Loss[]> Failures=new();
            public readonly List<Fall> Falling=new();
            public ArrayMesh Mesh;
            public ArrayMesh Far;
            public WallBatch Coarse;
            public Vector3[] ReplayHits;
            public bool Loading;
            public int ColdFrames;
            public int CoarseFaces,DetailFaces;
            public bool Distant;
            public ArrayMesh Display=>Distant?Far:Mesh;
            public int InteriorFaces,HitCount;
            // A small screen-space grid for isometric picking. The camera
            // pans and zooms without changing this projection.
            public readonly Dictionary<Vector2I,List<int>> Tiles=new();
            public static Vector2I Tile(Vector2 p)=>(Vector2I)(p/12).Floor();
            public void IndexFaces(){
                for(int i=0;i<Surface.Count;i+=3){
                    var a=Chart(Surface[i]);var b=Chart(Surface[i+1]);var c=Chart(Surface[i+2]);
                    var lo=Tile(a.Min(b).Min(c));var hi=Tile(a.Max(b).Max(c));
                    for(int y=lo.Y;y<=hi.Y;y++)for(int x=lo.X;x<=hi.X;x++){
                        var tile=new Vector2I(x,y);
                        if(!Tiles.TryGetValue(tile,out var bucket))Tiles[tile]=bucket=new();
                        bucket.Add(i);
                    }
                }
                foreach(var bucket in Tiles.Values)bucket.TrimExcess();
            }
        }
        void PlanDamage(Site s,Vector3 point){
            if(!Localized(s)){ScheduleCut(s);return;}
            var hits=port.Breaches.Where(x=>x.Shot.Id==s.Id).Select(x=>x.Hit).Append(point).ToArray();
            var profile=Plans[s.Id];
            // Recut the unmodified source against the union of all holes.
            // Repeated impacts never retessellate an already cut surface.
            var previous=port.Walls.GetValueOrDefault(s.Id)?.Failures;
            bool stream=StreamDetails&&profile.Design!=null;
            s.Rebuild=Task.Run(()=>new WallCut(profile,hits,previous).Build(s,stream));
        }
        void UploadWall(Site s,bool complete){
            if(s.Rebuild!=null){
                s.PendingWall=s.Rebuild.GetAwaiter().GetResult();
                s.Rebuild=null;
            }
            var result=s.PendingWall;
            int budget=4;
            foreach(var fall in result.Falling){
                if(fall.Batch==null)continue;
                fall.Mesh=new ArrayMesh();
                fall.Batch.Upload(fall.Mesh,stone);
                fall.Batch=null;
                if(!complete&&--budget==0)return;
            }
            if(result.Coarse!=null){
                result.Far=new ArrayMesh();
                result.Coarse.Upload(result.Far,stone);
                result.Coarse=null;
                if(result.ReplayHits!=null&&Scale<1.85f){
                    result.Distant=true;
                    result.Batches.Clear();
                }
                if(!complete)return;
            }
            if(!result.Distant)result.Mesh??=new ArrayMesh();
            while(result.Batches.TryDequeue(out var batch)){
                batch.Upload(result.Mesh,stone);
                if(result.Batches.Count==0&&automated&&!args.Contains("--benchmark"))
                    GD.Print($"{s.Name} ready at frame {frame}, {result.Surface.Count/3} triangles, {result.Mesh.GetSurfaceCount()} uploads, retained {result.Intact:P1}");
                if(!complete)break;
            }
        }

        // Solid sections are more resistant than glass. A signed distance
        // field lets one impact cross corners and cut several different layers.
        sealed partial class WallCut
        {
            FramePlan frame;
            readonly FramePlan root,impactSection;
            readonly Vector3[] worldHits;
            Vector3[] strikes;
            readonly Remnant result=new();
            readonly Random rng=new(124);
            WallBatch batch;
            float original,remaining;
            const int Concrete=201,Post=202,Room=203,Edge=204,Steel=205;
            readonly record struct Point(Vector3 P,Vector2 UV,float Distance){
                public Point EdgeTo(Point q){
                    float t=Distance/(Distance-q.Distance);
                    return new(P.Lerp(q.P,t),UV.Lerp(q.UV,t),0);
                }
            }
            public WallCut(FramePlan plan,Vector3[] hits,Dictionary<int,Loss[]> previous){
                this.previous=previous;
                root=plan;impactSection=plan.SectionAt(hits[^1]);worldHits=hits;
                result.HitCount=hits.Length;
                if(plan.Masonry)result.Chips=new(128);
            }
            float Rand()=>rng.NextSingle();
            static Color Tone(string hex,int id)=>new(C(hex),id/255f);
            static readonly Color slab=Tone("6a6155",Concrete),beam=Tone("73695a",Post),
                wall=Tone("3a3530",Room),dark=Tone("211f1e",Room),rust=Tone("4f382e",Steel),
                mineral=Tone("ab9276",Edge),steel=Tone("393837",Steel);
            float Sdf(Vector3 p,float strength){
                float dist=float.MaxValue;
                foreach(var hit in strikes){
                    var d=p-hit;
                    d.Y*=hit.Y>=frame.Roof-1?.96f:1.26f;
                    float radius=d.Length();
                    if(frame.Masonry&&radius<28){
                        // Facade breaks run farther along bed joints. Impact
                        // on the colonnade can also shear a shaft below it.
                        float stretch=Abs(d.Y)*.13f-Abs(d.X-d.Z)*.09f;
                        radius+=stretch+1.14f*Sin(1.79f*Floor(p.Y/(frame.Design?.Course??1.72f))+p.X*.24f+p.Z*.18f);
                        if(frame.Customs&&hit.Z>30&&p.Z>33&&p.Y<hit.Y&&p.Y>4)
                            radius-=3.45f*Max(0,1-Abs(d.X)/6);
                    }
                    dist=Min(dist,radius);
                }
                if(dist>frame.Radius+25)return Min(cutoff-p.Y,dist-frame.Radius+strength);
                // World-locked, multiscale irregularity keeps both sides of
                // a shared edge coincident and gives concrete a chipped lip.
                float rough=2.86f*Sin(.273f*p.X+.23f*p.Y+.21f*p.Z)
                    +1.76f*Cos(.31f*p.X-.51f*p.Y+.19f*p.Z)
                    +1.16f*Sin(1.48f*p.X+.62f*p.Y-1.15f*p.Z)
                    +.78f*Cos(2.44f*p.Z-.85f*p.X+1.78f*p.Y);
                return Min(cutoff-p.Y,dist-frame.Radius+strength+rough*(frame.Masonry?.72f:1));
            }
            void Triangle(Point a,Point b,Point c,Vector3 normal,Color tint,bool outer){
                if(losses.Length>0)Separate(a,b,c,normal,tint,outer);
                else Emit(a,b,c,normal,tint,outer);
            }
            void Emit(Point a,Point b,Point c,Vector3 normal,Color tint,bool outer){
                float area=(a.P-b.P).Cross(c.P-b.P).Length();
                if(area<.0001f)return;
                if(outer)remaining+=area;
                else result.InteriorFaces++;
                if(batch==null||batch.Count>=11040){
                    batch=new(11040);result.Batches.Enqueue(batch);
                }
                void Vertex(Point v){
                    var p=frame.World(v.P);
                    if(!replay)result.Surface.Add(p);
                    batch.Add(p,normal,v.UV,tint,1-Ease(0,17,v.Distance));
                }
                Vertex(a);Vertex(b);Vertex(c);
            }
            void Raw(Vector3 a,Vector3 b,Vector3 c,Color col){
                var n=frame.Axes*(b-a).Cross(c-a).Normalized();
                Triangle(new(a,default,6),new(b,default,6),new(c,default,6),n,col,false);
            }
            void Bar(Vector3 a,Vector3 b,float w,Color color){
                var axis=(b-a).Normalized();
                var d=axis.Cross(Abs(axis.Y)<.8f?Vector3.Up:Vector3.Right).Normalized()*w;
                var e=d.Cross(axis);
                for(int j=0;j<4;j++){
                    Raw(a+d,a+e,b+e,color);Raw(b+e,b+d,a+d,color);
                    (d,e)=(e,-d);
                }
            }
            // Split long, thin frame members along their length. A triangle
            // fan would otherwise produce thousands of slivers per mullion.
            void Panel(Point a,Point b,Point c,Point d,Vector3 n,Color col,float strength,bool outer){
                float across=a.P.DistanceSquaredTo(b.P),along=a.P.DistanceSquaredTo(d.P);
                float span=Sqrt(Max(across,along));
                float lo=Min(Min(a.Distance,b.Distance),Min(c.Distance,d.Distance));
                float hi=Max(Max(a.Distance,b.Distance),Max(c.Distance,d.Distance));
                if(hi< -span-6)return;
                if(lo>span+11){
                    Triangle(a,b,c,n,col,outer);Triangle(a,c,d,n,col,outer);return;
                }
                if(span>(strength>=2?5.4f:4.1f)+Max(0,lo-2)*.69f){
                    if(along>across)(a,b,c,d)=(b,c,d,a);
                    Point Half(Point u,Point v){
                        var p=(u.P+v.P)*.5f;
                        return new(p,(u.UV+v.UV)*.5f,Sdf(p,strength));
                    }
                    var x=Half(a,b);var y=Half(d,c);
                    Panel(a,x,y,d,n,col,strength,outer);
                    Panel(x,b,c,y,n,col,strength,outer);
                    return;
                }
                Clip(a,b,c,n,col,strength,outer);Clip(a,c,d,n,col,strength,outer);
            }
            void Section(Point a,Point b,Point c,Vector3 normal,Color col,float strength,bool outer){
                var ab=(a.P-b.P).LengthSquared();var bc=(c.P-b.P).LengthSquared();var ac=(a.P-c.P).LengthSquared();
                float length=Sqrt(Max(ab,Max(bc,ac)));
                float lo=Min(a.Distance,Min(b.Distance,c.Distance));
                float hi=Max(a.Distance,Max(b.Distance,c.Distance));
                if(lo>length*1.31f+13){Triangle(a,b,c,normal,col,outer);return;}
                if(hi< -length*1.31f-9)return;
                if(length>4.4f+Max(0,lo-3)*.66f){
                    if(bc>ab&&bc>=ac)(a,b,c)=(b,c,a);
                    else if(ac>ab)(a,b,c)=(c,a,b);
                    var p=(a.P+b.P)*.5f;
                    var mid=new Point(p,(a.UV+b.UV)*.5f,Sdf(p,strength));
                    Section(a,mid,c,normal,col,strength,outer);
                    Section(mid,b,c,normal,col,strength,outer);
                    return;
                }
                Clip(a,b,c,normal,col,strength,outer);
            }
            void Clip(Point a,Point b,Point c,Vector3 normal,Color col,float strength,bool outer){
                if(a.Distance<=0&&b.Distance<=0&&c.Distance<=0)return;
                if(a.Distance>=0&&b.Distance>=0&&c.Distance>=0){Triangle(a,b,c,normal,col,outer);return;}
                // Put the unique vertex on one side of the cut at index A.
                if((b.Distance>0)==(a.Distance>0))(a,c,b)=(c,b,a);
                else if((c.Distance>0)==(a.Distance>0))(a,b,c)=(b,c,a);
                var u=a.EdgeTo(b);var v=a.EdgeTo(c);
                if(frame.Masonry&&(outer||strikes.Length>1))SampleChip(u.P,v.P,col);
                if(a.Distance>0)Triangle(a,u,v,normal,col,outer);
                else{Triangle(u,b,c,normal,col,outer);Triangle(c,v,u,normal,col,outer);}
                // Return the broken edges into the wall, with exposed aggregate
                // and occasional crooked lengths of reinforcing rod.
                float thickness=strength<0?.22f:.44f+.67f*Rand();
                var inset=frame.Axes.Transposed()*normal*thickness;
                var x=u.P;var y=v.P;
                var tint=strength<0?Tone("486366",Edge):mineral;
                if(frame.Masonry&&strength>=0){
                    int k=(int)Round(col.A*255);
                    tint=k switch{2 or 20 or Metal=>frame.Design==null?copper:steel,4 or Timber=>oak,
                        5 or 6 or Brick=>brick,9=>slab,_=>limestone};
                }
                var tipA=x-inset;var tipB=y-inset*(.23f+1.23f*Rand());
                Raw(x,y,tipB,tint);Raw(x,tipB,tipA,tint);
                if((!frame.Masonry||frame.Design?.Frame=="concrete"&&strength>=2)&&strength>=0&&Rand()<.048f&&x.DistanceTo(y)>.58f){
                    var q=x-inset*.45f;
                    var tip=q+new Vector3(3*Rand()-1.5f,-2-Rand()*6,3*Rand()-1.5f);
                    Bar(q,tip,.17f,rust);
                    Bar(tip,tip+new Vector3(.6f,-1.2f,.4f),.14f,steel);
                }
            }
            void Cut(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color col,float strength,Vector2 x=default,Vector2 y=default,Vector2 z=default,bool outer=false){
                Section(new(a,x,Sdf(a,strength)),new(b,y,Sdf(b,strength)),new(c,z,Sdf(c,strength)),n,col,strength,outer);
            }
            void Block(Vector3 p,Vector3 size,Color tint,float strength){
                var x=Vector3.Right*(size.X/2);var y=Vector3.Up*(size.Y/2);var z=Vector3.Back*(size.Z/2);
                void Face(Vector3 n,Vector3 u,Vector3 v){
                    var a=p+n-u-v;var b=a+2*u;var c=b+2*v;var d=c-2*u;
                    var norm=frame.Axes*n.Normalized();
                    Point Sample(Vector3 v)=>new(v,default,Sdf(v,strength));
                    Panel(Sample(a),Sample(b),Sample(c),Sample(d),norm,tint,strength,false);
                }
                Face(x,y,z);Face(-x,z,y);Face(y,z,x);Face(-y,x,z);Face(z,x,y);Face(-z,y,x);
            }
            void Structure(){
                float w=frame.X-1.3f,d=frame.Z-1.3f;
                float h=frame.Roof;
                // Service core, floor plates, spandrels, piers, partitions
                // and occasional cabinets, all behind the original glazing.
                Block(new(0,h*.5f,0),new(w*.67f,h,d*.67f),dark,14);
                for(int i=0;i<=frame.Floors;i++){
                    float y=frame.Lobby+i*frame.Pitch;
                    Block(new(0,y-.93f,0),new(w*2,1.78f,d*2),slab,6);
                    if(i==frame.Floors)break;
                    for(int side=-1;side<=1;side+=2){
                        Block(new(0,y-2,side*(d-4)),new(2*w,1.45f,1.9f),beam,9);
                        Block(new(side*(w-4),y-2,0),new(1.9f,1.45f,2*d),beam,9);
                        for(int k=1;k<frame.Bays;k+=2){
                            float t=2f*k/frame.Bays-1;
                            Block(new(t*w,y+4.8f,side*(d-16)),new(.8f,10.8f,16),wall,2);
                            Block(new(side*(w-16),y+4.8f,t*d),new(16,10.8f,.8f),wall,2);
                            if(k==3)continue;
                            Block(new(t*w+4,y+2.8f,side*(d-13)),new(5.6f,5.6f,3.7f),dark,0);
                        }
                    }
                }
                for(int i=0;i<=frame.Bays;i++){
                    float t=2f*i/frame.Bays-1;
                    for(int j=-1;j<=1;j+=2){
                        Block(new(t*(w-4),h/2,j*(d-4)),new(2.2f,h,2.5f),beam,12);
                        if(i>0&&i<frame.Bays)Block(new(j*(w-4),h/2,t*(d-4)),new(2.5f,h,2.2f),beam,12);
                    }
                }
            }
            void TornFrames(){
                // Anchor each torn frame to the first sound section above a
                // window. A second strike can remove a previously hanging end.
                for(int face=0;face<4;face++){
                    var facing=new[]{Vector3.Back,Vector3.Right,Vector3.Forward,Vector3.Left}[face];
                    var across=Vector3.Up.Cross(facing);
                    float half=face%2==0?frame.X:frame.Z;
                    float plane=face%2==0?frame.Z:frame.X;
                    for(int i=1;i<frame.Bays;i++){
                        var foot=facing*(plane+1.3f)+across*((2f*i/frame.Bays-1)*half);
                        for(float h=frame.Lobby+12;h<frame.Roof;h+=1.5f){
                            var p=foot+Vector3.Up*h;
                            if(Sdf(p,1)<=0||Sdf(p-Vector3.Up*1.5f,1)>0||Sdf(p-Vector3.Up*8,1)>-2||Sdf(p+Vector3.Up*4,1)<0)continue;
                            float a=Hash01(i+face*37);
                            var elbow=p+facing*(2+4*a)-Vector3.Up*(5+4*a);
                            var end=elbow+across*(5-10*a)-Vector3.Up*(3+8*a)-facing*1.3f;
                            var metal=Tone("936a3b",Edge);
                            float r=i%2==0?.87f:.48f;
                            Bar(p,elbow,r,metal);Bar(elbow,end,r,metal);
                            Bar(elbow+across*.8f,end+across*.76f,.18f,steel);
                            h+=10;
                        }
                    }
                }
            }
            void CutSection(Site s,FramePlan plan,Vector3[] p){
                frame=plan;strikes=worldHits.Select(frame.LocalPoint).ToArray();
                int end=frame.End==0?p.Length/4:frame.End;
                for(int i=frame.Start*4;i<end*4;i++)p[i]=frame.LocalPoint(s.Points[i]);
                cutoff=float.MaxValue;
                TraceSupports();
                if(frame.Customs)CheckSupports();
                if(frame.Design!=null)CheckAttachments(p);
                for(int i=0;i<s.Indices.Length;i+=3){
                    int a=s.Indices[i],b=s.Indices[i+1],c=s.Indices[i+2];
                    if(a<frame.Start*4||a>=end*4)continue;
                    var material=s.Paint[a/4];
                    int k=(int)MathF.Round(material.A*255);
                    if(frame.Customs)cutoff=HeightLimit(p[a],p[b],p[c]);
                    if(frame.Design!=null)cutoff=AttachmentLimit(a/4);
                    float resistance=frame.Design!=null?BuildingStrength(k,p[a],p[b],p[c]):
                        frame.Customs?CustomsStrength(k,p[a],p[b],p[c]):k==1?-4:k==10?1:0;
                    original+=(p[b]-p[a]).Cross(p[c]-p[a]).Length();
                    if(i+5<s.Indices.Length&&a==s.Indices[i+3]&&c==s.Indices[i+4]){
                        int d=s.Indices[i+5];
                        if((p[a]+p[c]-p[b]-p[d]).LengthSquared()<.001f){
                            original+=(p[c]-p[a]).Cross(p[d]-p[a]).Length();
                            Point Sample(int k)=>new(p[k],s.Uv[k],Sdf(p[k],resistance));
                            Panel(Sample(a),Sample(b),Sample(c),Sample(d),s.Normals[a/4],material,resistance,true);
                            i+=3;
                            continue;
                        }
                    }
                    Cut(p[a],p[b],p[c],s.Normals[a/4],material,resistance,s.Uv[a],s.Uv[b],s.Uv[c],true);
                }
                cutoff=float.MaxValue;
                if(frame.Design!=null)BuildInterior(frame.Design);
                else if(frame.Masonry)MasonryStructure();
                else{Structure();TornFrames();}
            }
            bool replay;
            void MakeSections(Site s){
                var p=new Vector3[s.Points.Length];
                CutSection(s,root,p);
                if(root.Wings!=null)foreach(var wing in root.Wings)CutSection(s,wing,p);
            }
            public Queue<WallBatch> Replay(Site s){
                replay=true;
                MakeSections(s);
                return result.Batches;
            }
            public Remnant Build(Site s,bool stream=false){
                MakeSections(s);
                if(stream)result.ReplayHits=worldHits;
                result.DetailFaces=result.Surface.Count/3;
                result.Falling.RemoveAll(piece=>piece.Count<4);
                result.IndexFaces();
                Reduce(result);
                result.Sun=SunTile.Bake(result.Surface,null);
                result.Surface.Compact();
                result.Intact=Math.Clamp(remaining/Max(1,original),0,1);
                return result;
            }
        }
    }
}
