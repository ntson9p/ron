using Godot;
using System;
using System.Collections.Generic;
using System.IO.Compression;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        const float DeckHeight=38.6f, CycleTime=40, Touchdown=35.6f, DeckAngle=-.605f;
        static readonly Vector3 HomePort=P(new(1175,759));
        static readonly Basis HomeAxes=Yaw(DeckAngle);
        static Vector3 OriginalDeck(float x,float z,float y=DeckHeight)=>HomePort+HomeAxes*new Vector3(x,y,z);
        static readonly Vector3[] posts=[P(new(171,109)),P(new(1156,277))];
        int tracking;
        partial class Jet
        {
            public MeshInstance3D Node,Gear,Shadow;
            public int Type;
            public bool Enemy;
            public Transform3D Pose;
            public float Heat,Time,GearDown;
        }
        class AirWing
        {
            public Node3D Root;
            public Node3D Hull;
            public MeshInstance3D Wash;
            public ShaderMaterial Froth;
            public Jet[] Jets=new Jet[4];
            public MeshInstance3D[] Pads=new MeshInstance3D[2];
            public Batch Light,Cloud,Streak,Projectiles;
            public ShaderMaterial SeaShade,DeckShade;
            public float Time;
            public int Lead;
            public float[] DamageAge=[99,99];
        }
        AirWing air;
        void InitAir(){
            air=new AirWing{Root=new Node3D{Name="Flight operations"}};
            district.AddChild(air.Root);
            air.Hull=new Node3D{Name="Meridian"};air.Root.AddChild(air.Hull);
            var paint=Mat("tide/aero");
            var jetFinish=Mat("tide/aero");jetFinish.SetShaderParameter("fighter",true);
            var opponent=Mat("tide/aero");opponent.SetShaderParameter("adversary",true);
            opponent.SetShaderParameter("fighter",true);
            using var input=new System.IO.MemoryStream(Godot.FileAccess.GetFileAsBytes("res://assets/tide/air.dat"));
            using var stream=new GZipStream(input,CompressionMode.Decompress);
            using var reader=new System.IO.BinaryReader(stream);
            int count=reader.ReadInt32();
            for(int i=0;i<count;i++){
                var name=System.Text.Encoding.ASCII.GetString(reader.ReadBytes(40)).TrimEnd('\0');
                int id=reader.ReadInt32();
                var mesh=ReadShell(reader,reader.ReadInt32(),id is 21 or 22?jetFinish:paint,ref triangles);
                var node=Put(mesh,name);node.Visible=false;
                parts[id]=new(name,node);
            }
            MeshInstance3D Model(int id,Transform3D pose,string title=null,bool aboard=false){
                var m=new MeshInstance3D{Name=title??parts[id].Name,Mesh=parts[id].Node.Mesh,Layers=5,Transform=pose,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                (aboard?air.Hull:air.Root).AddChild(m);
                return m;
            }
            air.SeaShade=Mat("tide/flyshadow");air.DeckShade=Mat("tide/flyshadow");
            air.DeckShade.SetShaderParameter("floor_y",DeckHeight);
            void Shadow(int id,Transform3D pose,ShaderMaterial material){
                var m=Model(id,pose,"Shadow",material==air.DeckShade);m.Layers=1;m.MaterialOverride=material;m.ExtraCullMargin=85;
            }
            Model(20,Transform3D.Identity,aboard:true);
            var hull=Card(Mat("tide/hull"),true);
            hull.Size=new(534,157);
            var contact=new MeshInstance3D{Name="Hull occlusion",Mesh=hull,Position=new(-13,.31f,0)};
            air.Hull.AddChild(contact);
            air.Froth=Mat("tide/wash");air.Froth.SetShaderParameter("noise_tex",grain);
            var wake=Card(air.Froth,true);wake.Size=new(1070,540);
            air.Wash=new MeshInstance3D{Name="Propeller wash",Mesh=wake,Position=new(0,.45f,0)};
            air.Hull.AddChild(air.Wash);
            for(int i=0;i<2;i++){
                var m=At(posts[i],i==0?.83f:2.56f);
                air.Pads[i]=Model(25,m);Shadow(25,m,air.SeaShade);
            }
            for(int i=0;i<4;i++){
                int type=i%2;
                var m=Model(21+type,Transform3D.Identity);
                if(i>1)m.MaterialOverride=opponent;
                var sh=Model(21+type,Transform3D.Identity,"Aircraft shadow");
                sh.Layers=1;sh.ExtraCullMargin=300;
                air.Jets[i]=new Jet{Node=m,Type=type,Enemy=i>1,Gear=Model(23+type,Transform3D.Identity),Shadow=sh};
            }
            for(int i=0;i<3;i++){
                var pose=At(new(-151+i*41,DeckHeight+3.95f,43),-1.41f,1.56f);
                Model(21+i%2,pose,aboard:true);Model(23+i%2,pose,aboard:true);Shadow(21+i%2,pose,air.DeckShade);
            }
            var sparks=Mat("tide/embers");sparks.RenderPriority=5;
            air.Light=new(air.Root,Card(sparks),380,"Jet wash and ignition");
            air.Streak=new(air.Root,Card(Mat("tide/vapor")),640,"Condensation and smoke ribbons");
            var cloud=Mat("strait/flash");
            cloud.SetShaderParameter("plumes",GD.Load<Texture2D>("res://assets/strait/plumes.png"));
            air.Cloud=new(air.Root,Card(cloud),480,"Fire and debris");
            var missile=new Shape();
            missile.Tube(new(-6,0,0),new(4,0,0),.91f,.78f,C("dddccd"),8);
            missile.Tube(new(4,0,0),new(7,0,0),.78f,.012f,C("3c444b"),8);
            missile.Box(-4,0,0,2,.27f,4,C("727475"));
            missile.Box(-4,0,0,2,4,.27f,C("727475"));
            air.Projectiles=new(air.Root,missile.Mesh(Mat("tide/street")),16,"Missile bodies");
            RestartAir();
        }
        void RestartAir(){
            air.Time=0;air.Lead=0;air.Root.Visible=FleetAction;
            Array.Fill(air.DamageAge,99);
            ResetFlights();
        }
        void FlightKey(Key key){
            if(inspect)Inspect();
            selected=-1;help=false;pan=false;helm=helm||key!=Key.J;
            if(key==Key.K){RestartAir();paused=false;tracking=1;}
            if(key==Key.J){
                air.Lead=tracking==2?1-air.Lead:LeadJet();
                tracking=2;
            }
            if(key==Key.B){
                if(tracking==1){ResetView();return;}
                tracking=1;
            }
            zoom=goal=tracking==1?2.72f:3.5f;
        }
        bool AirClick(Vector2 map,bool inspectHull=false){
            int item=-1;
            foreach(var j in air.Jets)if(j.Node.Visible&&map.DistanceTo(Chart(j.Pose.Origin))<32)item=21+j.Type;
            foreach(var p in posts)if(map.DistanceTo(Chart(p)-new Vector2(0,13))<32)item=25;
            var local=deckBasis.Inverse()*(P(map,0)+Vector3.Back*(DeckHeight*Cos(Tilt)/S)-deckOrigin);
            if(item<0&&Abs(local.X)<237&&Abs(local.Z)<66){
                if(!inspectHull){
                    helm=true;selected=-1;if(tracking==2)tracking=0;
                    app.Chime(.83f);return true;
                }
                item=20;
            }
            if(item<0)return false;
            selected=item;Inspect();return true;
        }
        string FlightStatus{
            get{
                if(tracking==1)return "CV 72    /    Meridian     ·     Click a model to inspect";
                var j=air.Jets[air.Lead];float t=j.Time;
                if(j.Special)return parts[21+j.Type].Name+"   /   "+PhaseName(j)+"   ·   J  Switch jet";
                string phase=t switch{<1=>"On the catapult",<3.5f=>"Launch",<6=>"Climb",<30=>"Patrol",<35.6f=>"Final approach",<37.5f=>"Arrested landing",_=>"Taxi"};
                return parts[21+j.Type].Name+"    /    "+phase+"     ·     J  Switch jet";
            }
        }

        // Maps are compressed for the RTS camera. Tangents are expressed in world units per second.
        readonly record struct Keyframe(float T,Vector3 P,Vector3 V);
        static Keyframe Way(float t,float x,float ground,float alt,float vx,float vz,float vy)
            =>new(t,P(new(x,ground),alt),new(vx,vy,vz));
        static readonly Keyframe[] patrol=[
            new(3.45f,OriginalDeck(220,-5,44),HomeAxes*new Vector3(126,8,0)),
            Way(4.92f,1540,574,105,54,-182,54),
            Way(6.83f,1395,427,174,-180,-73,12),
            Way(9.74f,837,447,196,-195,65,-16),
            Way(12.64f,356,439,115,-155,-112,-28),
            Way(14.87f,91,273,94,-49,-160,28),
            Way(16.8f,214,161,134,173,-19,3),
            Way(19.94f,772,248,138,204,79,-6),
            Way(22.68f,1299,374,164,157,108,32),
            Way(24.73f,1473,564,185,-39,185,-23),
            Way(27.8f,1034,733,111,-198,34,-11),
            Way(30.35f,521,765,129,-141,81,6),
            Way(31.94f,460,901,105,73,167,-24),
            Way(33.35f,688,982,76,180,-65,-15),
            new(Touchdown,OriginalDeck(-139,2,43.6f),HomeAxes*new Vector3(151,-9,-20.8f))
        ];
        static readonly Keyframe[] intercept=[
            Way(0,-280,560,196,165,-36,0),
            Way(5,551,421,171,161,-70,-10),
            Way(8.44f,1170,328,128,192,17,-11),
            Way(11,1670,249,95,208,-64,11),
            Way(15,1900,240,190,-182,44,0),
            Way(18,1273,275,147,-233,34,0),
            Way(20.1f,897,260,190,-122,-88,17),
            Way(21.35f,826,199,181,62,59,-27),
            Way(23.4f,1160,357,179,154,101,4),
            Way(27,1603,405,165,211,-153,24),
            Way(31,1900,-117,198,-161,-242,0),
            Way(36,-476,56,148,-144,96,6),
            Way(40,-280,560,196,165,-36,0)
        ];
        static Vector3 PathAt(Keyframe[] keys,float t){
            for(int i=1;i<keys.Length;i++){
                var b=keys[i];if(t>b.T)continue;
                var a=keys[i-1];float h=b.T-a.T,u=Math.Clamp((t-a.T)/h,0,1);
                return a.P.Lerp(b.P,u*u*(3-2*u))+h*u*(1-u)*((1-u)*a.V-u*b.V);
            }
            return keys[^1].P;
        }
        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(a,b,t);
        static float AirScale(float t)=>2+1.53f*Ease(3.41f,5.82f,t)*(1-Ease(32,35.52f,t));
        static Vector3 Route(float t,bool enemy=false){
            t=Mathf.PosMod(t,CycleTime);
            if(enemy)return PathAt(intercept,t);
            if(t<1)return OriginalDeck(66,-5,43.6f);
            if(t<3.45f){
                float u=(t-1)/2.45f;
                return OriginalDeck(66+154*u*u,-5,43.6f+.4f*Ease(.9f,1,u));
            }
            if(t<Touchdown)return PathAt(patrol,t);
            float v=Math.Clamp((t-Touchdown)/1.94f,0,1);
            float s=v*(2-v);
            return OriginalDeck(-139+146.47f*s+58.53f*Ease(37.3f,40,t),
                2-20.176f*s+13.176f*Ease(36.6f,40,t),43.6f-.53f*Sin(PI*Min(1,v*4)));
        }
        static Basis Align(Vector3 forward,float pitch=0,float roll=0){
            float a=Atan2(forward.Z,forward.X);
            float b=Atan2(forward.Y,Max(.01f,new Vector2(forward.X,forward.Z).Length()));
            return Yaw(a)*new Basis(Vector3.Back,b+pitch)*new Basis(Vector3.Right,roll);
        }
        static Transform3D Flight(float t,bool enemy){
            float scale=enemy?3.55f:AirScale(t);
            var p=Route(t,enemy);
            var v=Route(t+.05f,enemy)-Route(t-.05f,enemy);
            var d=Route(t+.34f,enemy)+Route(t-.34f,enemy)-2*p;
            float curvature=(v.X*d.Z-v.Z*d.X)/Max(1,v.Length());
            float roll=Math.Clamp(Atan(curvature*.114f),-1.07f,1.07f);
            float pitch=.037f;
            if(!enemy){
                pitch=.139f*Ease(3.01f,3.57f,t)*(1-Ease(3.57f,5,t))+.162f*Ease(33.28f,35.39f,t)*(1-Ease(35.58f,36.12f,t));
                roll*=Ease(3.66f,4.74f,t)*(1-Ease(33.04f,35.31f,t));
                if(t<3.45f||t>35.59f){
                    float yaw=t<3.45f?0:-.137f*(1-Ease(36.7f,37.69f,t))+.32f*Ease(36.7f,37.99f,t)*(1-Ease(38.63f,39.98f,t));
                    v=HomeAxes*Vector3.Right.Rotated(Vector3.Up,-yaw);
                    if(t>35.59f)pitch-=.058f*(1-Ease(35.59f,36.12f,t));
                }
            }
            if(!enemy)p.Y+=Abs(Sin(pitch))*2.65f;
            return new(Align(v,pitch,roll).Scaled(Vector3.One*scale),p);
        }
        static readonly Color orange=C("ff9639"),ice=C("849bff"),pearl=C("fff6bd");
        static Transform3D ScreenStrip(Vector3 a,Vector3 b,float width){
            var x=b-a;
            return new(new Basis(x,ScreenPlane.Z.Cross(x).Normalized()*width,ScreenPlane.Z),(a+b)*.5f);
        }
        void Halo(Vector3 pos,float size,Color tint,float alpha=1){
            tint.A=alpha;
            air.Light.Add(new(ScreenPlane*Basis.FromScale(new(size,size,1)),pos),tint);
        }
        void Fire(Vector3 a,Vector3 b,float width,Color tint,float alpha=1,float pulse=0){
            tint.A=alpha;
            air.Light.Add(ScreenStrip(a,b,width),tint,new Color(1,pulse,0,0));
        }
        void Vapor(Vector3 a,Vector3 b,float width,float alpha,bool dark=false){
            if(alpha<.006f)return;
            var tint=dark?new Color(.27f,.235f,.22f,alpha):new Color(.91f,.936f,.953f,alpha);
            air.Streak.Add(ScreenStrip(a,b+(b-a)*.16f,width),tint);
        }
        void Cloud(Vector3 p,float size,float phase,Color tint){
            air.Cloud.Add(new(ScreenPlane*Basis.FromScale(new(size,size,1)),p),tint,new Color(phase,0,0,0));
        }
        void DrawAircraft(Jet j,float t){
            j.Time=t;
            bool foe=j.Enemy;
            bool visible=!foe||t<8.16f||t>14&&t<30;
            j.Node.Visible=j.Shadow.Visible=visible;
            j.Gear.Visible=false;if(!visible)return;
            var m=j.Pose=JetPose(j,t,0);
            j.Node.Transform=m;
            float gear=GearAmount(j,t);
            j.GearDown=gear;
            if(gear>.031f){
                j.Gear.Visible=true;
                j.Gear.Transform=m*new Transform3D(Basis.FromScale(new(1,gear,1)),new Vector3(0,-.54f*(1-gear),0));
            }
            j.Shadow.Transform=m;
            var deckPos=deckBasis.Inverse()*(m.Origin-deckOrigin);
            j.Shadow.MaterialOverride=Abs(deckPos.X)<235&&Abs(deckPos.Z)<52?air.DeckShade:air.SeaShade;
            float heat=foe?.45f:Ease(.27f,1,t)*(1-Ease(4.57f,6.37f,t))+.87f*Ease(11,13,t)*(1-Ease(16,18,t))
                +.92f*Ease(21,22,t)*(1-Ease(25.6f,28,t));
            if(j.Special)heat=Power(j);
            j.Heat=heat;
            bool su=j.Type==1;
            float x=su?-3.6f:-2;
            float tip=su?7.35f:6.8f;
            float strength=foe?.53f:Ease(2.83f,4,t)*(1-Ease(35,35.85f,t));
            if(j.Special)strength=Ease(.0f,.55f,j.Age)*(j.Phase==Leg.Final?1-Ease(j.End-1,j.End,j.Age):.82f);
            float size=m.Basis.X.Length();
            var axis=m.Basis.X.Normalized();
            for(int s=-1;s<=1;s+=2){
                var tail=m*new Vector3(su?-9.14f:-8.5f,-.14f,s*(su?1.32f:1.06f));
                float flutter=.94f+.06f*Cos(t*95+s);
                float burn=(1.2f+9.8f*heat)*size*flutter;
                if(heat>.02f){
                    Fire(tail,tail-axis*burn,3.38f*size,ice,.9f,t*33);
                    Fire(tail,tail-axis*(burn*.72f),2.19f*size,orange,.79f,t*23);
                    Fire(tail,tail-axis*(burn*.46f),1.2f*size,pearl,.71f);
                    Halo(tail,6*size,orange,heat*.64f);
                }
                var prev=m*new Vector3(x,.16f,tip*s);
                Halo(prev,5.6f,s<0?C("ff3323"):C("6af9d4"),.7f);
                if(strength<.02f)continue;
                for(int k=1;k<=14;k++){
                    if(j.Special&&k*.042f>=j.Age)break;
                    var back=JetPose(j,t,-k*.042f)*new Vector3(x,.16f,tip*s);
                    float u=k/15f;
                    Vapor(prev,back,1.4f+3.7f*u,strength*(1-u)*.8f);
                    prev=back;
                }
            }
            if(!foe&&!j.Special&&t>1&&t<4){
                float p=t-1;
                for(int i=0;i<18;i++){
                    float u=p-i*.106f;
                    if(u<0||u>1.03)continue;
                    var at=Relocate(Route(1+i*.106f))+new Vector3(-13*u,11*u-3,6*Sin(13*i)*u);
                    Cloud(at,19+25*u,.58f+.37f*u,new Color(1.6f,1.6f,1.7f,.58f*(1-u)));
                }
            }
            if(!foe&&!j.Special&&t>Touchdown&&t<37.37f){
                float u=(t-Touchdown)/1.77f;
                Cloud(Deck(-139-20*u,3,40+12*u),15+50*u,.64f+.34f*u,new Color(1.67f,1.62f,1.58f,.7f*(1-u)));
                var hook=m*new Vector3(-8.2f,-2.38f,0);
                for(int s=-1;s<=1;s+=2)Vapor(Deck(-139,2+s*20,39),hook,1.15f,1,true);
            }
        }
        void Blast(Vector3 p,float t,float k){
            if(t<0||t>3.46f)return;
            var root=p+Vector3.Up*3;
            if(t<.78f){
                float flash=Exp(-5.3f*t);
                Halo(root,252*k,orange,flash);
                Halo(root,119*k,pearl,flash);
                Halo(root,63*k,Colors.White,1-t/.78f);
                for(int i=0;i<20;i++){
                    var d=new Vector3(Sin(11.7f*i),Cos(i*4.37f)+.24f,Sin(i*7.71f));
                    var at=root+k*(d*((29+i*4)*t)+Vector3.Down*(74*t*t));
                    Fire(at,at-d*12,2.9f,orange,1-t/.78f);
                }
            }
            for(int i=0;i<10;i++){
                float u=(t-.04f*i)/(1.22f+.13f*i);
                if(u<0||u>1)continue;
                var dir=new Vector3(Sin(i*7.5f),.35f+Abs(Cos(i*1.1f)),Cos(i*2.5f));
                var pos=root+k*(dir*(10+27*u)+new Vector3(-25,42,3)*u);
                Cloud(pos,k*(42+u*57),u,new Color(.89f,.77f,.68f,(1-u*u)*.89f));
                if(u<.35f)Halo(pos,41*k,orange,.89f-2*u);
            }
        }
        static Vector3 Decoy(float start,float delta,int i){
            var m=Flight(start,false);
            var v=m.Basis.X.Normalized()*(67-i*3)+m.Basis.Z.Normalized()*(i%2==0?1:-1)*(31+i*5);
            return m.Origin+delta*v+Vector3.Down*(24*delta*delta+delta*i*4);
        }
        void Flares(float start,float t){
            if(t<start||t>start+2.63f)return;
            for(int i=0;i<10;i++){
                float at=start+i*.067f;
                float u=t-at;
                if(u<0||u>1.91f)continue;
                var point=Decoy(at,u,i);
                float a=1-Ease(.68f,1.91f,u);
                Halo(point,35,orange,.91f*a);Halo(point,13,pearl,a);
                Halo(point,7,Colors.White,a);
                for(int k=0;k<9;k++){
                    float s=u-k*.086f;
                    if(s<0)break;
                    Vapor(Decoy(at,s,i),Decoy(at,Max(0,s-.086f),i),2+.42f*k,(1-k/9f)*.79f*a);
                }
            }
        }
        enum Attack {Air,Ground,Sam,Enemy}
        void Missile(Attack type,float t,float start,float stop,int site=0){
            if(t<start||t>stop+3.5f)return;
            bool decoy=type is Attack.Sam or Attack.Enemy;
            float flare=stop-.77f;
            var a=type==Attack.Sam?posts[site]+Vector3.Up*29:Route(start,type==Attack.Enemy)+Vector3.Down*4;
            var target=type switch{
                Attack.Ground=>posts[site]+Vector3.Up*13,
                Attack.Air=>Route(stop,true),
                _=>Decoy(flare,.77f,0)};
            Vector3 Trail(float elapsed){
                float u=Math.Clamp(elapsed/(stop-start),0,1);
                var lift=Vector3.Up*(type==Attack.Sam?63:type==Attack.Ground?27:45);
                var arc=lift*Sin(u*PI);
                if(decoy)arc+=(Route(stop)-target)*u*(1-Ease(flare-.14f,stop,start+elapsed));
                return a.Lerp(target,u)+arc;
            }
            if(decoy)Flares(flare,t);
            float time=t-start;
            if(t<stop){
                var p=Trail(time);
                var d=(Trail(time+.014f)-Trail(time-.014f)).Normalized();
                air.Projectiles.Add(new(Align(d),p),Colors.White,new Color(0,1,1,1));
                var flame=p-d*5;
                Fire(flame,flame-d*(34+4*Sin(54*t)),9,orange,1,t*34);
                Fire(flame,flame-d*21,4,Colors.White);
                Halo(flame,43,orange,.9f);
                Halo(flame,15,pearl);
            }
            for(int i=0;i<52;i++){
                float s=time-i*.033f;
                if(s<0)break;
                if(start+s>stop)continue;
                float u=i/52f;
                var p=Trail(s)+new Vector3(-7*u,16*u,0);
                var q=Trail(Max(0,s-.034f))+new Vector3(-7*u,16*u,0);
                Vapor(p,q,3.6f+11*u,(1-u)*.76f);
                if(i%2==0)Cloud(p,8+24*u,.43f+.42f*u,new Color(1.55f,1.55f,1.61f,.37f*(1-u)));
            }
            Blast(target,t-stop,decoy?.52f:1.05f);
        }
        void Cannon(float t,float start,bool enemy){
            float u=t-start;
            if(u<0||u>1.42f)return;
            for(int i=0;i<14;i++){
                float fired=start+i*.068f;
                float dt=t-fired;
                if(dt<0||dt>.48f)continue;
                var m=Flight(fired,enemy);
                var a=m*new Vector3(3,.12f,1.47f);
                var b=Route(fired+.39f,!enemy)+new Vector3(13*Sin(i),11*Cos(i*5),17*Sin(i*7));
                var v=(b-a)/.39f;
                var p=a+dt*v+Vector3.Down*(dt*dt*26);
                if(dt<.05f)Halo(a,28,orange,.9f);
                Fire(p,p-v.Normalized()*16,3.1f,orange);
                Fire(p,p-v.Normalized()*10,1.61f,pearl);
                if(i%4==0&&dt>.37f)Halo(b,24,orange,.8f);
            }
        }
        void AdvanceAir(float dt){
            air.Time+=dt;
            AdvanceFlights(dt);
            for(int i=0;i<2;i++)air.DamageAge[i]+=dt;
            for(int i=0;i<2;i++)if(!air.Jets[i].Special)FlightAudio(PhaseTime(air.Jets[i]),dt);
        }
        void FlightAudio(float phase,float dt){
            void Sound(float t,int sound,int volume,float pitch){
                if(phase>=t&&phase-dt<t)app.PlaySound(sound,volume,pitch);
            }
            if(phase>=12.91f&&phase-dt<12.91f)air.DamageAge[0]=0;
            if(phase>=22.15f&&phase-dt<22.15f)air.DamageAge[1]=0;
            Sound(.44f,4,-9,.76f);Sound(2.12f,4,-8,1.07f);
            Sound(6.22f,4,-13,1.62f);Sound(8.16f,3,-9,.94f);
            Sound(10.21f,4,-15,1.55f);Sound(12.91f,3,-10,1.07f);
            Sound(Touchdown,2,-12,.72f);Sound(21.48f,2,-16,1.26f);Sound(22.15f,3,-10,.93f);
            for(int i=0;i<7;i++){
                Sound(6.46f+.119f*i,1,-17,1.18f);
                Sound(18.54f+.114f*i,1,-19,.89f);
            }
        }
        void DrawAir(){
            air.Root.Visible=FleetAction;
            if(!FleetAction)return;
            PositionHull();
            for(int i=0;i<2;i++){
                var jet=air.Jets[i];
                float t=PhaseTime(jet);
                if(jet.Special){
                    DrawAircraft(jet,t);
                    DrawAircraft(air.Jets[3-i],jet.Phase==Leg.Climb?Mathf.PosMod(Rejoin+jet.Age-jet.End,40):32);
                    continue;
                }
                DrawAircraft(air.Jets[i],t);DrawAircraft(air.Jets[3-i],t);
                Missile(Attack.Air,t,6.22f,8.16f);
                Missile(Attack.Sam,t,9.92f,12.03f,0);
                Missile(Attack.Ground,t,11.26f,12.91f,0);
                Missile(Attack.Enemy,t,17.13f,19.31f);
                Missile(Attack.Sam,t,19.53f,21.48f,1);
                Missile(Attack.Ground,t,20.42f,22.15f,1);
                Cannon(t,6.46f,false);
                Cannon(t,18.54f,true);
                Cannon(t,18.62f,false);
            }
            for(int i=0;i<2;i++){
                float elapsed=air.DamageAge[i];
                for(int k=0;k<2;k++){
                    var pilot=air.Jets[k];
                    if(pilot.Special)continue;
                    float since=PhaseTime(pilot)-(i==0?12.91f:22.15f);
                    if(since>0)elapsed=Min(elapsed,since);
                }
                // Burnt launchers sink into the plinth and reset ahead of the next pass.
                var pad=air.Pads[i];
                var pose=At(posts[i],i==0?.83f:2.56f);
                float collapse=Ease(0,.68f,elapsed)*(1-Ease(10,13,elapsed));
                pad.Transform=pose*new Transform3D(new Basis(Vector3.Back,-collapse*.52f)*Basis.FromScale(new(1,1-.72f*collapse,1)),Vector3.Zero);
                if(elapsed<7){
                    for(int k=0;k<9;k++){
                        float v=(elapsed*.45f+k/9f)%1;
                        if(elapsed>v*2.22f)Cloud(posts[i]+new Vector3(-31*v,21+v*69,0),30+37*v,.49f+.5f*v,
                            new Color(.76f,.68f,.63f,(1-v)*(1-Ease(4.41f,7,elapsed))));
                    }
                }
            }
            air.Streak.Flush();air.Light.Flush();air.Projectiles.Flush();air.Cloud.Flush();
            if(tracking==1)focus=Chart(Deck(0,0))+new Vector2(0,-8);
            if(tracking==2){
                var j=air.Jets[air.Lead];
                focus=Chart(j.Pose.Origin+j.Pose.Basis.X.Normalized()*40);
            }
        }
    }
}
