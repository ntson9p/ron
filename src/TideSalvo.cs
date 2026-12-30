using Godot;
using System;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        readonly record struct Round(int Id,Vector3 Start,Vector3 Hit,float Born,float Duration);
        Batch firelight,gas,motors,splinters,mist,slabs,fallenShadow,blocks,sheets;
        ShaderMaterial rubblePaint;
        const float ReloadTime=2.6f;
        string Ammunition=>age switch{0=>"Fire pot",1=>"Cannon",_=>"Cruise missile"};
        bool Armed=>SelectedShip?.Type==0;
        bool Pending(int id){
            foreach(var r in port.Rounds)if(r.Id==id)return true;
            return false;
        }
        // Fit the original escort hull with armoured gun houses, a raised
        // radar array, side belts and a forward missile bank.
        void Refit(ArrayMesh hull){
            var m=new Shape();
            var navy=C("404952");var steel=C("878f92");var cap=C("b1b3ab");var joint=C("222e35");
            foreach(int side in new[]{-1,1}){
                int x=side==1?52:-58;
                m.Frustum(x,14,0,10,9.6f,4,12,navy);
                m.Frustum(x,18,0,10.7f,8.1f,6.5f,8,steel,1,.3927f);
                m.Frustum(x,24.5f,0,8.2f,7.9f,.74f,8,cap,1,.3927f);
                m.Box(x-2*side,25.7f,0,3.4f,1.4f,10.1f,navy);
                m.Box(x-2*side,26.48f,0,3.63f,.32f,10.46f,cap);
                for(int k=-1;k<=1;k++){
                    var a=new Vector3(x+4*side,21,k*3);
                    var b=a+new Vector3(19*side,4.9f,0);
                    m.Tube(a,b,1.43f,.76f,navy,8);
                    m.Tube(a,a.Lerp(b,.32f),1.64f,1.33f,steel,8);
                    m.Tube(b,a.Lerp(b,1.08f),.86f,.86f,joint,8);
                }
                for(int i=0;i<12;i++){
                    float u=(i-5.5f)*7.27f;
                    float z=side*(16.5f-Abs(u*u*.00138f));
                    m.Box(u-4,9.51f,z,7.16f,4.95f,.73f,steel.Darkened(.14f+.026f*(i%3)));
                    m.Box(u-4,11.86f,z,7.2f,.41f,1,cap);
                }
            }
            m.Box(29,18,0,15,7.4f,17,navy);
            for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                float x=23.6f+i*3.62f,z=-6+j*4;
                m.Box(x,22.13f,z,3.44f,1,3.77f,steel);
                m.Box(x,22.72f,z,2.85f,.34f,3.16f,joint);
                m.Box(x,22.96f,z,2.38f,.32f,2.7f,cap);
            }
            for(int i=0;i<4;i++){
                float x=-10+i%2*5,z=i<2?-3:3;
                m.Beam(new(x,36,z),new(-7,54,0),.72f,steel);
            }
            m.Box(-7,49,0,7,.86f,10,navy);
            m.Box(-7,53,0,1.1f,4.6f,13.7f,steel);
            m.Box(-6.4f,53,0,.14f,3.36f,12.79f,joint);
            m.Beam(new(-7,54,0),new(-7,62,0),.48f,navy);
            using var detail=m.Mesh(rubblePaint);
            using var data=detail.SurfaceGetArrays(0);
            var points=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normals=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var pose=new Transform3D(Yaw(keel[0]),P(berth[0]));
            for(int i=0;i<points.Length;i++){
                points[i]=pose*points[i];normals[i]=pose.Basis*normals[i];
            }
            data[(int)Mesh.ArrayType.Vertex]=points;
            data[(int)Mesh.ArrayType.Normal]=normals;
            triangles+=data[(int)Mesh.ArrayType.Index].AsInt32Array().Length/3;
            hull.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
            hull.SurfaceSetMaterial(1,rubblePaint);
        }

        internal partial class TideHud
        {
            void Gunnery(){
                var g=Game;
                void Crosshair(Vector2 pt,float r,Color col){
                    for(int i=0;i<4;i++){
                        float a=i*PI*.5f;
                        var d=Vector2.FromAngle(a);
                        DrawArc(pt,r,a+.15f,a+1.42f,14,C("2f1f1bb8"),3,true);
                        DrawArc(pt,r,a+.15f,a+1.42f,14,col,1.45f,true);
                        DrawLine(pt+d*(r-4),pt+d*(r+5),col,1.7f,true);
                    }
                    DrawCircle(pt,1.5f,paper);
                }
                if(g.selected<0&&!g.helm&&g.tracking==0){
                    foreach(var ship in g.port.Fleet){
                        if(ship.Type!=0)continue;
                        var p=g.ToScreen(Chart(District(ship.Pos,g.age==2?66:93)))/U;
                        for(int i=0;i<2;i++){
                            var q=p+Vector2.Down*i*4;
                            var a=q+new Vector2(-7,-4);var b=q+new Vector2(7,-4);
                            DrawLine(q,a,ink,4,true);DrawLine(q,b,ink,4,true);
                            DrawLine(q,a,brass,2,true);DrawLine(q,b,brass,2,true);
                        }
                    }
                }
                foreach(var r in g.port.Rounds){
                    var p=g.ToScreen(Chart(r.Hit))/U;
                    float phase=(g.port.Clock-r.Born)/r.Duration;
                    Crosshair(p,14+13*(1-phase),C("ffbd80"));
                }
                if(g.Armed){
                    var p=g.mouse/U;
                    if(p.Y>55&&p.Y<H-86&&g.Aim(g.ToMap(g.mouse),out _) is Site s&&!g.Pending(s.Id)){
                        Crosshair(p,18,C("ffaf72"));
                        float x=Math.Clamp(p.X-80,6,W-166);
                        FrameBox(x,p.Y-53,160,25);
                        Text(s.Name,x,p.Y-36,13,paper,false,160);
                    }
                }
                foreach(var item in NavalButtons){
                    if(!ShowNaval(item.Key))continue;
                    FrameBox(item.X,H-55,item.Width,41,item.Key==Key.V&&g.Armed);
                    Text(item.Title,item.X,H-29,13,
                        item.Key==Key.V?paper:item.Key==Key.L?brass:jade,false,item.Width);
                }
            }
            static readonly (Key Key,int X,int Width,string Title)[] NavalButtons=[
                (Key.V,532,80,"V  Ship"),(Key.Y,616,75,"Y  Tour"),(Key.Q,695,86,"Q  Customs"),
                (Key.Z,785,65,"Z  Tower"),(Key.L,854,66,"L  Repair")];
            bool ShowNaval(Key key)=>key switch{
                Key.Q or Key.Z=>Game.age==2,
                Key.L=>Game.port.Damage.Count!=0||Game.port.Breaches.Count!=0,
                _=>true
            };
        }

        void InitOrdnance(){
            using var input=new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://assets/tide/billows.dat"));
            using var stream=new GZipStream(input,CompressionMode.Decompress);
            byte[] volume=new byte[192*192*6*4];
            stream.ReadExactly(volume);
            using var im=Image.CreateFromData(192,192*6,false,Image.Format.Rgba8,volume);
            im.GenerateMipmaps();
            var cloud=Mat("tide/billows");
            cloud.SetShaderParameter("fields",ImageTexture.CreateFromImage(im));
            cloud.SetShaderParameter("noise_tex",grain);
            cloud.RenderPriority=2;
            gas=new(app,Card(cloud),486,"Combustion and dust");
            var glow=Mat("tide/embers");glow.RenderPriority=4;
            firelight=new(app,Card(glow),440,"Incandescent metal");
            mist=new(app,Card(Mat("tide/vapor")),300,"Exhaust ribbons");
            rubblePaint=Mat("tide/cinders");
            var missile=new Shape();
            var paint=C("e3e2d6");var seam=C("484c49");
            missile.Tube(new(-8,0,0),new(6,0,0),1.13f,1.16f,paint,10);
            missile.Tube(new(6,0,0),new(9.7f,0,0),1.19f,.17f,seam,10);
            missile.Tube(new(-9,0,0),new(-7,0,0),1.02f,1.14f,seam,10);
            missile.Tube(new(4,0,0),new(4.8f,0,0),1.18f,1.18f,C("c99444"),10);
            missile.Box(0,0,0,2.6f,.27f,11,paint);
            missile.Box(-6,0,0,2.3f,.27f,5.4f,seam);
            missile.Box(-6,0,0,2.3f,5.4f,.27f,seam);
            motors=new(app,missile.Mesh(rubblePaint),14,"Naval missiles");
            var chip=new Shape();
            chip.Rock(Vector3.Zero,Vector3.One,Colors.White,5);
            splinters=new(app,chip.Mesh(rubblePaint),480,"Fragments");
            var block=new Shape();
            block.Box(0,0,0,2,1,1.5f,Colors.White);
            block.Box(-.36f,.49f,.25f,1.1f,.23f,.46f,C("7b7065"),-.12f);
            slabs=new(app,block.Mesh(rubblePaint),336,"Spalled concrete and bent trim");
            fallenShadow=new(app,Card(Mat("tide/contact"),true),480,"Debris contact");
            var brick=new Shape();
            brick.Box(0,0,0,2.4f,.96f,1.39f,Colors.White);
            brick.Box(-.16f,.51f,0,1.97f,.12f,1.23f,C("e6d2b4"));
            blocks=new(app,brick.Mesh(rubblePaint),540,"Brick and stone");
            var roof=new Shape();
            for(int side=-1;side<=1;side+=2)
                roof.Box(1.11f*side,.32f,0,2.37f,.16f,2.62f,Colors.White,.28f*side);
            sheets=new(app,roof.Mesh(rubblePaint),160,"Folded copper");
        }
        bool TryFire(Vector2 map){
            if(SelectedShip==null)return false;
            var s=Aim(map,out var hit);
            if(s==null)return false;
            if(!Armed){Notice("V    Select a warship to attack");return true;}
            var vessel=SelectedShip;
            if(Pending(s.Id)){Notice("Already under fire");return true;}
            if(vessel.Reload>port.Clock){Notice($"Reloading    /    {vessel.Reload-port.Clock:0.0} s");return true;}
            PlanDamage(s,hit);
            var launch=District(vessel.Pos)+Yaw(vessel.Course)*new Vector3(29,age==2?22:17,4);
            var duration=age==2?1.32f+launch.DistanceTo(hit)/447:1.06f+launch.DistanceTo(hit)/582;
            port.Rounds.Add(new(s.Id,launch,hit,port.Clock,duration));
            vessel.Reload=port.Clock+ReloadTime;
            Notice(Ammunition+"    /    "+s.Name);
            app.PlaySound(age==2?4:2,-7,age==2?1.46f:.9f);
            return true;
        }
        // A lofted departure transitions smoothly into a shallow cruise and
        // a descending final segment. The endpoint is the clicked triangle.
        Vector3 RoundAt(Round r,float u){
            u=Math.Clamp(u,0,1);
            if(age!=2)return r.Start.Lerp(r.Hit,u)+Vector3.Up*(392*u*(1-u));
            float flat=u<.24f?u*u/.48f:u-.12f;
            float up=Ease(0,.29f,u);
            float height=Mathf.Lerp(r.Start.Y,Max(171,r.Hit.Y+89),up);
            height+=24*Sin(PI*u);
            float dive=Max(0,(u-.68f)/.32f);
            height=Mathf.Lerp(height,r.Hit.Y,dive*dive*(1.57f-.57f*dive));
            var pos=r.Start.Lerp(r.Hit,flat/.88f);
            pos.Y=height;
            return pos;
        }
        void AdvanceRounds(){
            bool uploaded=false;
            for(int i=port.Rounds.Count-1;i>=0;i--){
                var r=port.Rounds[i];
                var s=sites[r.Id];
                if(Localized(s)){
                    bool impactDue=port.Clock>=r.Born+r.Duration;
                    if(impactDue||!uploaded&&(s.Rebuild?.IsCompleted==true||s.PendingWall?.Batches.Count>0)){
                        UploadWall(s,impactDue);uploaded=true;
                    }
                    if(!impactDue)continue;
                    port.Rounds.RemoveAt(i);
                    var wall=port.Walls[s.Id]=s.PendingWall;s.PendingWall=null;
                    ClearFalling(s);
                    wall.StruckAt=r.Born+r.Duration;
                    sunDirty=true;
                    var debris=wall.Falling.OrderByDescending(p=>p.Count).Take(12).ToArray();
                    port.Breaches.Add(new(r.Hit,wall.StruckAt,r,wall.Chips,debris));
                    wall.Chips=null;
                    int stale=port.Breaches.Count-8;
                    if(stale>=0)port.Breaches[stale]=port.Breaches[stale] with{Chips=null,Settled=null};
                    s.Model.Mesh=wall.Display;
                    app.PlaySound(3,-5,.92f);app.PlaySound(2,-10,1.63f);
                    Notice($"{s.Name}    /    {wall.HitCount} hit{(wall.HitCount==1?"":"s")}    /    "+(debris.Length>0?"Support failure":"Still standing"));
                    continue;
                }
                if(!uploaded&&(s.Upload!=null||s.Cutting?.IsCompleted==true)){
                    Prepare(s,false);uploaded=true;
                }else if(!uploaded&&s.Settling?.IsCompleted==true&&port.Clock-r.Born>.52f){
                    RaiseRubble(s);s.Pile.Visible=false;uploaded=true;
                }
                if(port.Clock<r.Born+r.Duration)continue;
                port.Rounds.RemoveAt(i);
                var scar=new Scar(r.Hit,r.Born+r.Duration,r);
                port.Damage.Add(s.Id,scar);Break(s,scar);
                app.PlaySound(3,-4,.79f+.15f*s.Size);
                app.PlaySound(2,-8,1.29f);
                Notice(s.Name+"    /    Destroyed");
            }
            foreach(var pair in port.Damage){
                var s=sites[pair.Key];
                if(s.Split==null)continue;
                float t=port.Clock-pair.Value.When;
                if(t>=1.52f&&!s.Cleared){
                    ReleaseShade(s);s.Cleared=true;RaiseRubble(s);s.Pile.Visible=true;
                    app.PlaySound(3,-11,.58f);
                    app.PlaySound(5,-17,.67f);
                }
                if(s.Pile!=null)s.Pile.Position=Vector3.Down*(29*(1-Ease(1.52f,2.3f,t)));
                if(t>=3.38f){
                    s.Debris.QueueFree();s.Debris=s.Pile;s.Pile=null;
                    s.Failure=null;s.Split=null;
                }
            }
        }
        void Puff(Vector3 p,float size,float roll,int seed,float heat,float phase,Color tint){
            if(size<.25f||tint.A<.012f)return;
            var rot=ScreenPlane*new Basis(Vector3.Back,roll)*Basis.FromScale(new(size,size,1));
            gas.Add(new(rot,p),tint,new Color(seed%6,heat,phase,0));
        }
        void Radiance(Vector3 p,float size,Color c,float k){
            c.A=k;
            firelight.Add(new(ScreenPlane*Basis.FromScale(new(size,size,1)),p),c);
        }
        void Spark(Vector3 a,Vector3 b,float size,Color c,float k){
            c.A=k;
            firelight.Add(ScreenStrip(a,b,size),c,new Color(1,0,0,0));
        }
        void DrawRound(Round r){
            float t=port.Clock-r.Born;
            float u=t/r.Duration;
            var p=RoundAt(r,u);
            var dir=(RoundAt(r,u+.004f)-RoundAt(r,u-.004f)).Normalized();
            var axis=Align(dir);
            var tail=p-dir*12;
            if(age==2){
                motors.Add(new(axis.Scaled(Vector3.One*1.48f),p));
                Spark(tail,tail-dir*(34+6*Sin(61*t)),9,orange,.96f);
                Spark(tail,tail-dir*17,5,pearl,1);
                Radiance(tail,47,orange,.77f);Radiance(tail,17,Colors.White,1);
            }else{
                splinters.Add(new(axis.Scaled(Vector3.One*2.8f),p),C("25201e"));
                tail=p-dir*3;Radiance(p,23,orange,.86f);
            }
            if(t<1.29f){
                Radiance(r.Start,93,orange,Exp(-6*t));
                for(int i=0;i<9;i++){
                    float a=i*2.4f;
                    var pos=r.Start+new Vector3(Cos(a)*19-11,15+4*i,Sin(a)*15)*t;
                    Puff(pos,13+33*t,a+t,i,1.08f*Exp(-8*t),t,new(.78f,.75f,.71f,.78f*(1-Ease(.17f,1.29f,t))));
                }
            }
            Exhaust(r,tail,t,0);
        }
        void Exhaust(Round r,Vector3 prev,float t,float fade){
            for(int i=1;i<=43;i++){
                float back=i*.033f;
                if(t<=back)break;
                var a=RoundAt(r,(t-back)/r.Duration);
                a+=new Vector3(-14,12+3*Sin(8*(t-back)),0)*(back+fade);
                if(i==1&&a.DistanceTo(prev)<3)continue;
                float v=i/44f+fade;
                if(v>=1)break;
                mist.Add(ScreenStrip(prev,a+(a-prev)*.24f,3+12*v),new Color(.96f,.93f,.88f,.86f*(1-v)));
                if(age==2)Puff(a,7+28*v,i*2.17f+back,i,.0f,back,new(.9f,.89f,.85f,.39f*(1-v)));
                prev=a;
            }
        }
        void Eruption(Site s,Scar scar,float t){
            float k=.73f+.31f*s.Size;
            var root=scar.Hit+ScreenPlane.Z*8;
            if(t<1.35f){
                float pulse=Exp(-8*t);
                Radiance(root,357*k,orange,pulse);
                Radiance(root,132*k,pearl,pulse);
                Radiance(root,69*k,C("ff912e"),.52f*(1-Ease(.08f,.72f,t)));
                for(int i=0;i<68;i++){
                    float a=2.4f*i;
                    var ray=new Vector3(Cos(a),.38f+Sin(i*19.3f),Sin(a))*(71+147*Abs(Sin(i*29.4f)));
                    var p=root+ray*(t*k)+Vector3.Down*(123*t*t);
                    if(p.Y<1)continue;
                    float sz=.52f+Abs(Sin(1.33f*i))*2;
                    var b=Yaw(a+t*9)*new Basis(Vector3.Right,a-t*6);
                    splinters.Add(new(b*Basis.FromScale(new(sz*1.62f,sz*.62f,sz)),p),i%5==0?C("86acb1"):C("3b3228"));
                    if(i%3!=0&&t<.79f)Spark(p,p-ray*.102f,2.82f,pearl,1-t/.79f);
                    if(i%6==0&&t<.9f)for(int j=0;j<6;j++){
                        float u=t*(1-j*.092f);
                        var tr=root+ray*(u*k)+Vector3.Down*(123*u*u);
                        Puff(tr,5+10*t+j*1.7f,a,i+j,1.04f*Exp(-4*t),t,new(.45f,.39f,.35f,(.85f-t)*.81f));
                    }
                }
            }
            // Each lobe blooms, cools and rises at its own speed.
            for(int i=0;i<16;i++){
                float a=2.398f*i;
                float d=t-i*.016f;
                if(d<0)continue;
                float life=3.4f+.5f*(i%6);
                if(d>=life)continue;
                float heat=(1.44f-.063f*(i%7))*(1-Ease(.06f,.48f+(i%4)*.14f,d));
                float r=Sqrt(i/15f)*32*k*(1-Exp(-8*d));
                var p=root+new Vector3(r*Cos(a)-d*(22+i%5),r*.57f*Sin(a)+d*(48+i%4*12),r*.79f*Sin(a));
                var size=k*(10+(42+i%5*6)*(1-Exp(-8*d))+d*16);
                Puff(p,size,a*.42f+.41f*d,i,heat,d,new(.29f,.265f,.249f,.99f*(1-Ease(.38f,life,d))*(1-.46f*Ease(.54f,1.25f,d))));
            }
            float baseTime=t-1.17f;
            if(baseTime<0)return;
            var foot=new Vector3(s.Center.X,4,s.Center.Z);
            for(int i=0;i<22;i++){
                float d=baseTime-i*.028f;
                if(d<=0||d>4.3f)continue;
                float a=i*2.39996f;
                float r=(14+59*(1-Exp(-2*d)))*k;
                var p=foot+new Vector3(Cos(a)*r-11*d,6+12*d,Sin(a)*r);
                Puff(p,(19+53*Sqrt(d))*k,a-.28f*d,i,0,d,new(.71f,.635f,.54f,.92f*(1-Ease(.23f,4.3f,d))));
            }
            // Multiple small hot spots survive the dust curtain.
            for(int i=0;i<7;i++){
                float a=i*2.4f;
                var point=foot+new Vector3(Cos(a)*(13+22*Sin(i*17.3f))*k,6,Sin(a)*(18+12*Cos(i*3.76f))*k);
                float fade=1-Ease(4+i*.5f,10+i*.4f,t);
                if(fade<=0)continue;
                for(int j=0;j<5;j++){
                    float u=Mathf.PosMod(baseTime*(1.34f+.18f*i)+j*.2f+i*.066f,1);
                    var p=point+new Vector3(-7*u+2*Sin(2*t+i+j),(18+i*2)*u,0);
                    Puff(p,(10+i*1.8f)*(1-u*.59f),u+a,i+j,1.47f-u*.92f,u,new(.34f,.26f,.23f,fade*Sin(u*PI)));
                }
                Radiance(point,27,orange,fade*(.21f+.09f*Sin(t*17+i)));
                for(int j=0;j<8;j++){
                    float u=Mathf.PosMod(baseTime*.29f+j*.125f+i*.166f,1);
                    var plume=point+new Vector3(-42*u,14+103*u,7*Sin(3*u+i));
                    Puff(plume,13+67*u,a+u,i+j,0,u,new(.32f,.29f,.26f,fade*(1-u)*.79f));
                }
            }
        }
        void DrawStrikes(){
            var flash=Vector4.Zero;
            foreach(var r in port.Rounds)DrawRound(r);
            foreach(var pair in port.Damage){
                var s=sites[pair.Key];var hit=pair.Value;
                float t=port.Clock-hit.When;
                if(t>=13)continue;
                if(t<.94f)Exhaust(hit.Shot,hit.Hit+Vector3.Up*12*t,hit.Shot.Duration,t);
                if(t<.86f){
                    float intensity=1.88f*Exp(-5.58f*t)+.41f*(1-Ease(.15f,.86f,t));
                    if(intensity>flash.W)flash=new(hit.Hit.X,hit.Hit.Y,hit.Hit.Z,intensity);
                }
                if(s.Failure!=null){
                    s.Failure.SetShaderParameter("clock",port.Clock);
                    s.Failure.SetShaderParameter("blast_light",flash);
                }
                Eruption(s,hit,t);
            }
            DrawFailures();
            for(int i=port.Breaches.Count-1;i>=0;i--){
                var wound=port.Breaches[i];
                if(i>=port.Breaches.Count-7||port.Clock-wound.When<13){
                    DrawBreach(wound,ref flash);FallenBlocks(wound);
                }
            }
            slabs.Flush();fallenShadow.Flush();blocks.Flush();sheets.Flush();
            stone.SetShaderParameter("blast_light",flash);
            sea.SetShaderParameter("blast_light",flash);
            gas.Flush();firelight.Flush();motors.Flush();mist.Flush();splinters.Flush();
        }
    }
}
