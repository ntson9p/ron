using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;
internal partial class Battle
{
    internal partial class Tide
    {
        // Each load path starts at a foundation and is tested up to each
        // successive deck. A short span can bridge to a surviving neighbor.
        readonly record struct Loss(float X,float Z,float Bottom,float Width,float Depth){
            public float Distance(Vector3 p)=>Max(Bottom-p.Y,Max(Abs(p.X-X)-Width,Abs(p.Z-Z)-Depth));
        }
        sealed class Fall
        {
            public WallBatch Batch=new();
            public ArrayMesh Mesh;
            public Vector3 Hub,Direction;
            public float Delay,Flight,Spin;
            public int Count;
            public void Prepare(FramePlan frame,Vector3 p,int key){
                Hub=frame.World(p);
                var outward=frame.Out(new Vector3(p.X,0,p.Z));
                Direction=frame.Axes*(outward.LengthSquared()>0?outward:Vector3.Back);
                Delay=.32f+.0064f*p.Y+.14f*Hash01(key);
                Flight=Sqrt(Max(1,p.Y-2.2f)/85);
                Spin=.55f+Hash01(key+2)*1.8f;
            }
            public Transform3D Pose(float elapsed){
                float t=Math.Clamp(elapsed-Delay,0,Flight);
                float f=t/Flight;
                var axis=Vector3.Up.Cross(Direction);
                var rot=new Basis(axis,Spin*f*f)*Yaw(.24f*f);
                var dest=Hub+Direction*(4*t+9*t*t)+Vector3.Down*(85*t*t);
                return Around(Hub,rot,dest);
            }
        }
        sealed partial class WallCut
        {
            readonly Dictionary<int,Loss[]> previous;
            Loss[] losses,oldLosses;
            readonly Dictionary<Vector3I,Fall> groups=new();

            void TraceSupports(){
                var design=frame.Design;
                float bridge=design?.Frame switch{"oak"=>9f,"steel"=>13.5f,"concrete"=>12f,_=>frame.Customs?14:22};
                float strength=design?.Frame switch{"oak"=>1.25f,"steel"=>5.5f,"concrete"=>4,_=>frame.Customs?3:9};
                int nx=(int)Ceiling(frame.X*2/6),nz=(int)Ceiling(frame.Z*2/6);
                float dx=frame.X*2/nx,dz=frame.Z*2/nz;
                var nodes=new List<Vector3>();
                for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){
                    // Facade piers plus an interior grid that represents the
                    // bearing lines of the partitions and floor beams.
                    if(x!=0&&z!=0&&x!=nx&&z!=nz&&(x%2!=0||z%2!=0))continue;
                    nodes.Add(new(-frame.X+x*dx,0,-frame.Z+z*dz));
                }
                var grounded=Enumerable.Repeat(true,nodes.Count).ToArray();
                var cut=new float[nodes.Count];
                var stable=new List<Vector3>();
                var damage=new List<Loss>();
                float bottom=2;
                var heights=design?.Heights??Enumerable.Repeat(frame.Pitch,frame.Floors).Prepend(frame.Lobby-2).ToArray();
                foreach(float pitch in heights){
                    float top=bottom+pitch;
                    stable.Clear();
                    for(int i=0;i<nodes.Count;i++){
                        if(!grounded[i])continue;
                        var v=nodes[i];cut[i]=float.PositiveInfinity;
                        for(float y=bottom+1.5f;y<top-2;y+=2.8f){
                            if(Sdf(new(v.X*.961f,y,v.Z*.961f),strength)>0)continue;
                            cut[i]=y;break;
                        }
                        if(float.IsPositiveInfinity(cut[i]))stable.Add(v);
                    }
                    for(int i=0;i<nodes.Count;i++){
                        if(!grounded[i]||float.IsPositiveInfinity(cut[i]))continue;
                        var v=nodes[i];bool tied=false;
                        foreach(var near in stable){
                            if(near.DistanceSquaredTo(v)>bridge*bridge)continue;
                            var joint=v.Lerp(near,.55f)+Vector3.Up*(top-.95f);
                            if(Sdf(joint,strength+1.5f)<=0)continue;
                            tied=true;break;
                        }
                        // A continuous header can span further between two
                        // opposed bearings than it can project from one. Check
                        // both principal directions. A corner has no such tie.
                        if(!tied){
                            bool left=false,right=false,front=false,back=false;
                            foreach(var near in stable){
                                var delta=near-v;
                                if(Abs(delta.Z)<1&&Abs(delta.X)<=2.24f*bridge){
                                    left|=delta.X<0;right|=delta.X>0;
                                }
                                if(Abs(delta.X)<1&&Abs(delta.Z)<=2.24f*bridge){
                                    front|=delta.Z<0;back|=delta.Z>0;
                                }
                            }
                            tied=left&&right||front&&back;
                        }
                        if(tied)continue;
                        grounded[i]=false;
                        float spread=Min(bridge*.7f,6.8f);
                        damage.Add(new(v.X,v.Z,Max(2.2f,cut[i]-.6f),dx*.55f+spread,dz*.55f+spread));
                    }
                    bottom=top;
                }
                oldLosses=previous?.GetValueOrDefault(frame.Start)??Array.Empty<Loss>();
                losses=damage.ToArray();
                result.Failures[frame.Start]=losses;
                groups.Clear();
            }

            // Refine only triangles close to a failure boundary. Reuse the
            // exact texture coordinates and material of every falling shard.
            float Fracture(Vector3 p){
                float d=float.MaxValue;
                foreach(var loss in losses)d=Min(d,loss.Distance(p));
                if(Abs(d)>5)return d;
                float row=Floor(p.Y/(frame.Design?.Course??1.73f));
                return d+1.37f*Sin(1.73f*row+p.X*.37f+p.Z*.18f)+.76f*Cos(1.37f*p.X+.6f*p.Y+1.17f*p.Z);
            }
            void Separate(Point a,Point b,Point c,Vector3 n,Color tint,bool outer){
                var p=(a.P+b.P+c.P)/3;
                float d=float.MaxValue;
                foreach(var loss in losses)d=Min(d,loss.Distance(p));
                float ab=a.P.DistanceSquaredTo(b.P),bc=b.P.DistanceSquaredTo(c.P),ac=a.P.DistanceSquaredTo(c.P);
                float length=Max(ab,Max(bc,ac));
                if(d>3&&((d-3)*(d-3)>length)){Emit(a,b,c,n,tint,outer);return;}
                if(length>14&&(Abs(d)<3+Sqrt(length)||length>120)){
                    if(bc>ab&&bc>=ac)(a,b,c)=(b,c,a);
                    else if(ac>ab)(a,b,c)=(c,a,b);
                    var m=new Point((a.P+b.P)*.5f,(a.UV+b.UV)*.5f,(a.Distance+b.Distance)*.5f);
                    Separate(a,m,c,n,tint,outer);Separate(m,b,c,n,tint,outer);
                    return;
                }
                float da=Fracture(a.P),db=Fracture(b.P),dc=Fracture(c.P);
                if(Min(da,Min(db,dc))>=0){Emit(a,b,c,n,tint,outer);return;}
                if(Max(da,Max(db,dc))<=0){Drop(a,b,c,n,tint);return;}
                if((da>0)==(db>0)){(a,b,c)=(c,a,b);(da,db,dc)=(dc,da,db);}
                else if((da>0)==(dc>0)){(a,b,c)=(b,c,a);(da,db,dc)=(db,dc,da);}
                Point Split(Point to,float end){
                    float t=da/(da-end);
                    return new(a.P.Lerp(to.P,t),a.UV.Lerp(to.UV,t),1.7f);
                }
                Point u=Split(b,db),v=Split(c,dc);
                if(da>0){
                    Emit(a,u,v,n,tint,outer);Drop(u,b,c,n,tint);Drop(u,c,v,n,tint);
                }else{
                    Drop(a,u,v,n,tint);Emit(u,b,c,n,tint,outer);Emit(u,c,v,n,tint,outer);
                }
                if(!outer)return;
                var shift=frame.Axes.Transposed()*n*(frame.Design?.Thickness??1.65f);
                var l=u with{P=u.P-shift};
                var r=v with{P=v.P-shift};
                var normal=frame.Axes*(v.P-u.P).Cross(shift).Normalized();
                var rim=frame.Design?.Wall switch{"brick"=>brick,"stone"=>limestone,"timber"=>oak,_=>mineral};
                Emit(u,v,r,normal,rim,false);Emit(u,r,l,normal,rim,false);
            }
            void Drop(Point a,Point b,Point c,Vector3 n,Color tint){
                if(replay)return;
                var p=(a.P+b.P+c.P)/3;
                foreach(var loss in oldLosses)if(loss.Distance(p)<=2.2f)return;
                var key=(Vector3I)(p/new Vector3(13,14,13)).Floor();
                if(!groups.TryGetValue(key,out var piece)){
                    groups[key]=piece=new();
                    piece.Prepare(frame,p,groups.Count*37);
                    result.Falling.Add(piece);
                }
                void Push(Point v)=>piece.Batch.Add(frame.World(v.P),n,v.UV,tint,.64f);
                Push(a);Push(b);Push(c);piece.Count++;
            }
        }
        void ClearFalling(Site site){
            foreach(var node in site.Loose)node.QueueFree();
            site.Loose.Clear();
        }
        void DrawFailures(){
            foreach(var (id,wall) in port.Walls){
                if(wall.Falling.Count==0)continue;
                var site=sites[id];
                float elapsed=port.Clock-wall.StruckAt;
                if(elapsed>3.2f){
                    ClearFalling(site);
                    foreach(var piece in wall.Falling)piece.Mesh=null;
                    wall.Falling.Clear();continue;
                }
                for(int i=0;i<wall.Falling.Count;i++){
                    var piece=wall.Falling[i];
                    if(i>=site.Loose.Count){
                        var model=Put(piece.Mesh,"Dislodged section");
                        model.Layers=site.Model.Layers;
                        site.Loose.Add(model);
                    }
                    var node=site.Loose[i];
                    float rest=elapsed-piece.Delay-piece.Flight;
                    node.Visible=rest<.13f;
                    node.Transform=piece.Pose(elapsed);
                    if(rest<0)continue;
                    var land=node.Transform*piece.Hub;
                    if(rest<.8f)Puff(land+Vector3.Up*(rest*11),9+rest*34,i*.73f,i,0,rest,
                        new(.49f,.42f,.35f,.61f*(1-rest/.8f)));
                }
            }
        }
        void FallenBlocks(Scar hit){
            if(hit.Settled==null)return;
            int index=0;
            foreach(var p in hit.Settled){
                float t=port.Clock-hit.When-p.Delay-p.Flight;
                if(t<0)continue;
                var at=p.Pose(4)*p.Hub;
                for(int j=0;j<3;j++){
                    int seed=41*index+13*j;
                    float a=Hash01(seed),b=Hash01(seed+1);
                    var pos=at+new Vector3(8*a-4,0,7*b-3);
                    pos.Y=.87f+1.9f*Hash01(seed+2)+Max(0,1-t*5)*2;
                    var basis=Yaw(a*5.2f)*new Basis(Vector3.Right,b-.53f);
                    var block=j==0?slabs:splinters;
                    var scale=j==0?new Vector3(1.12f+1.37f*b,.85f+a,1.29f):new Vector3(2.7f*a+.84f,1.55f,2.17f);
                    block.Add(new(basis*Basis.FromScale(scale),pos),j==1?C("645447"):C("918473"));
                }
                index++;
            }
        }
    }
}
