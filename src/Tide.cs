using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        readonly Battle app;
        internal Tide(Battle owner)=>app=owner;
        static readonly string[] places=["Saffron Bay","Bellhaven","Port Azure"];
        static readonly string[] ages=["Medieval","Enlightenment","Modern"];
        static readonly float S=Sin(Tilt);
        static readonly Vector2 center=new(672,378);
        static readonly Vector2[] berth=[new(1072,594),new(831,637),new(1206,375)];
        static readonly float[] keel=[-.37f,.39f,-.65f];
        static readonly Vector2[] anchors=[new(0,0),new(-174,151),new(-184,-3),new(193,1),new(-21,-179),new(-369,-186),new(187,149),new(16,308),new(336,271),new(-240,244),new(184,-178),new(3,148),new(104,-325)];
        static readonly string[] professions=["Civic administration","Merchant stalls","Scholars and scribes","Public services","Tools and machinery","Local industry","Harbor duties","Ship construction","Coastal navigation","Food production","Technical research","Public square","Trade route"];
        static readonly int[] yieldType=[0,0,2,0,1,1,0,1,2,1,2,0,0];
        static readonly string[] goods=["Crowns","Supplies","Knowledge"];
        static Vector3 P(Vector2 a,float h=0)=>new(a.X,h,a.Y/S);
        static Vector2 Chart(Vector3 p)=>new(p.X,p.Z*S-p.Y*Cos(Tilt));
        static Vector3 District(Vector2 q,float y=0){
            var p=q.Rotated(-.71f);
            return new(504+p.X,y,380/S+p.Y);
        }
        static Vector2 Local(Vector3 p)=>new Vector2(p.X-504,p.Z-380/S).Rotated(.71f);
        static float Shore(float x)=>270+21*Sin(x*.013f+.26f)+9*Sin(x*.033f)+Max(0,Abs(x)-280)*.26f;
        static Transform3D Around(Vector3 pivot,Basis basis,Vector3 target)=>new(basis,target-basis*pivot);
        record Piece(string Name,MeshInstance3D Node);
        class Ship{
            public int Type;
            public float Course;
            public float NextWave;
            public Vector2 Pos,Target;
            public MeshInstance3D Model,Tail;
            public bool Manual,Hold;
            public float Reload;
        }
        class City{
            public readonly Navigation Bridge=new();
            public float Clock;
            public readonly int[] Tier=Enumerable.Repeat(1,13).ToArray();
            public readonly float[] Bank=[540,380,160];
            public readonly List<Ship> Fleet=new();
            public readonly Dictionary<int,Scar> Damage=new();
            public readonly List<Scar> Breaches=new();
            public readonly Dictionary<int,Remnant> Walls=new();
            public readonly List<Round> Rounds=new();
        }
        readonly City[] cities=[new(),new(),new()];
        readonly Dictionary<int,Piece> parts=new();
        City port=>cities[age];
        int age=-1,selected=-1,triangles;
        Camera3D eye;
        ShaderMaterial sea,stone,running,foam,stillWater,stage;
        Texture2D atlas,grain;
        MeshInstance3D sample,shade,studyRotor;
        Node3D district;
        TideHud hud;
        Vector2 focus=center;
        Vector2 mouse;
        float zoom=1,goal=1,yaw,pitch,span;
        bool paused,hidden,help,inspect,pan,stats,economy;
        float noteTime,realTime;
        string note="";
        Vector2 screen=>app.screen;
        bool FleetAction=>age==2&&On(Option.Sorties);
        bool capital;
        string PortFile(int era)=>capital&&era==1?"capital":era.ToString();
        Vector2 MapCenter=>FleetAction?new(780,438.75f):center;
        float Scale=>Max(screen.X/(MapCenter.X*2),screen.Y/(MapCenter.Y*2))*zoom;
        Vector2 ToScreen(Vector2 p)=>screen*.5f+(p-focus)*Scale;
        Vector2 ToMap(Vector2 p)=>focus+(p-screen*.5f)/Scale;
        Ship SelectedShip=>selected>=100?port.Fleet[selected-100]:null;
        int Id=>selected>=100?100+SelectedShip.Type:selected;
        string SelectedName=>parts[Id].Name;
        Vector3 Location=>selected>=100?District(SelectedShip.Pos):District(selected==12&&age==2?new Vector2(0,-325):anchors[selected]);
        public void Start(){
            var args=OS.GetCmdlineUserArgs();
            InitRun(args);
            capital=args.Contains("--capital");
            atlas=GD.Load<Texture2D>("res://assets/tide/palette.png");
            var pixels=new byte[256*256];
            new Random(11).NextBytes(pixels);
            using var map=Image.CreateFromData(256,256,false,Image.Format.R8,pixels);
            map.GenerateMipmaps();
            grain=ImageTexture.CreateFromImage(map);
            eye=new Camera3D{Current=true,Near=.3f,Far=4900,Projection=Camera3D.ProjectionType.Orthogonal,CullMask=1};
            app.AddChild(eye);
            sea=Mat("tide/sea");stone=Mat("tide/masonry");running=Mat("tide/masonry");
            running.SetShaderParameter("moving",true);
            foreach(var m in new[]{sea,stone,running}){
                m.SetShaderParameter("atlas",atlas);m.SetShaderParameter("noise_tex",grain);
            }
            var plane=Card(sea,true);plane.Size=new(14400,14400);
            app.Put(plane,"Coastline",Transform3D.Identity);
            foam=Mat("tide/wake");foam.SetShaderParameter("noise_tex",grain);
            stillWater=Mat("tide/wake");stillWater.SetShaderParameter("noise_tex",grain);stillWater.SetShaderParameter("anchored",true);
            stage=Mat("tide/floor");
            var floor=Card(stage,true);floor.Size=new(8000,8000);
            app.Put(floor,"DryDock",new(Basis.Identity,new(0,-.41f,0))).Layers=2;
            sample=new MeshInstance3D{Layers=2};
            shade=new MeshInstance3D{Layers=2,MaterialOverride=Mat("tide/projection"),ExtraCullMargin=184};
            studyRotor=new MeshInstance3D{Layers=2};
            app.AddChild(sample);app.AddChild(shade);app.AddChild(studyRotor);
            InitLife();
            InitOrdnance();
            SetupLens();
            Switch(args.Contains("--check")?0:capital?1:args.Contains("--modern")?2:args.Contains("--bellhaven")?1:automated||args.Contains("--medieval")?0:2);
            var layer=new CanvasLayer{Layer=2};
            app.AddChild(layer);
            hud=new TideHud{Game=this,MouseFilter=Control.MouseFilterEnum.Ignore};
            layer.AddChild(hud);hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            Lens();
        }
        MeshInstance3D Put(Mesh mesh,string name){
            var node=new MeshInstance3D{Name=name,Mesh=mesh,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            district.AddChild(node);return node;
        }
        void Switch(int i,bool reset=false){
            if(i==age&&!reset)return;
            if(age>=0){
                foreach(var wall in port.Walls.Values)ReleaseDetail(wall);
                foreach(var ship in port.Fleet)ship.Model=ship.Tail=null;
                ripples.Clear();
                air=null;
                sites.Clear();
                parts.Clear();district.QueueFree();
                sample.Mesh=shade.Mesh=studyRotor.Mesh=null;
            }
            age=i;
            if(reset)cities[i]=new();
            app.GetWindow().Title="Farwater    /    "+places[age];
            district=new Node3D{Name="District"};app.AddChild(district);
            sea.SetShaderParameter("era",i);
            // Stream compressed city data out of the export pack. Neither
            // the compressed file nor an expanded copy needs to stay in RAM.
            using var input=new CityStream($"res://assets/tide/{PortFile(i)}.dat");
            using var stream=new System.IO.Compression.BrotliStream(input,System.IO.Compression.CompressionMode.Decompress);
            using var reader=new System.IO.BinaryReader(new System.IO.BufferedStream(stream,65536));
            if(reader.ReadInt32()!=0x51555932)throw new InvalidOperationException("Invalid port geometry");
            ImageTexture Layer(){
                int w=reader.ReadInt32(),h=reader.ReadInt32();
                using var img=Image.CreateFromData(w,h,false,Image.Format.Rg8,reader.ReadBytes(w*h*2));
                return ImageTexture.CreateFromImage(img);
            }
            var light=Layer();
            stone.SetShaderParameter("lightmap",light);running.SetShaderParameter("lightmap",light);
            sea.SetShaderParameter("irradiance",Layer());
            triangles=0;
            var parcels=LoadParcels(i);
            int count=reader.ReadInt32();
            for(int j=0;j<count;j++){
                string name=System.Text.Encoding.ASCII.GetString(reader.ReadBytes(40)).TrimEnd('\0');
                int id=reader.ReadInt32();
                int faces=reader.ReadInt32();
                if(id is 14 or 16){
                    DivideBlock(reader,id,faces,parcels);
                    continue;
                }
                var mesh=ReadShell(reader,faces,id<100?stone:running,ref triangles,
                    i==2&&id==CustomsId?CustomsPaint:null);
                if(id==100&&age==2){name="Missile battleship";Refit(mesh);}
                var node=Put(mesh,name);
                if(id is 6 or 7 or 8 or 9 or 12 or 14 or 16 or 0 or 11)node.Layers=5;
                if(id is >=100 and <103)node.Visible=false;
                parts.Add(id,new(name,node));
                if(id is >=0 and <13)Register(id,name,node);
            }
            PlantTrees(reader);
            LoadPlans(reader);
            LoadSun(reader);
            if(port.Fleet.Count==0){
                for(int j=0;j<3;j++){
                    var origin=Local(P(berth[j]));
                    if(j==2)origin+=new Vector2(-34,34);
                    port.Fleet.Add(new(){Type=j,Pos=origin,Course=keel[j],Target=j==2?new Vector2(588,512):origin+new Vector2(125,43)});
                }
                port.Fleet.Add(new(){Type=2,Pos=new(-262,506),Course=-.65f,Target=new(-86,512)});
                port.Fleet.Add(new(){Type=age==2?0:1,Pos=new(304,844),Course=2.68f,Target=new(189,798)});
                port.Fleet.Add(new(){Type=2,Pos=new(365,480),Course=-2.63f,Target=new(213,508)});
            }
            foreach(var ship in port.Fleet)Launch(ship);
            if(age==2)InitAir();
            RestoreDamage();
            ResetView();DrawScene();
            GD.Print($"{places[age]}  {parts.Count} groups  {triangles} triangles  {port.Fleet.Count} ships");
        }
        void ResetView(){
            inspect=help=pan=helm=false;noteTime=0;focus=MapCenter;zoom=goal=1;selected=-1;tracking=0;
            eye.CullMask=1;
        }
        void Launch(Ship ship){
            ship.Model=Put(parts[100+ship.Type].Node.Mesh,"Vessel");
            ship.Model.Layers=5;
            var wake=Card(foam,true);
            float length=ship.Type switch{0=>162,1=>126,_=>84};
            wake.Size=new(length*2.61f,length*.88f);
            ship.Tail=Put(wake,"Wake");
        }
        void Notice(string msg){note=msg;noteTime=2.25f;}
        float Rate(int i)=>port.Damage.ContainsKey(i)?0:port.Tier[i]*(i==0?1.5f:.63f)*
            (port.Walls.TryGetValue(i,out var wall)?wall.Intact:1);
        void Improve(){
            if(selected<0||selected>=13)return;
            if(port.Damage.ContainsKey(selected)){Notice("Building destroyed    /    L to restore city");return;}
            int tier=port.Tier[selected];
            if(tier>=3){Notice("Fully developed");return;}
            if(port.Bank[0]<110*tier||port.Bank[2]<35*tier){Notice("Need more crowns or knowledge");return;}
            port.Bank[0]-=110*tier;port.Bank[2]-=35*tier;port.Tier[selected]++;
            Notice($"{SelectedName}    /    Level {tier+1}");
        }
        void Commission(){
            if(port.Damage.ContainsKey(7)){Notice("Shipyard destroyed    /    L to restore city");return;}
            if(port.Fleet.Count>=10){Notice("Harbor at capacity");return;}
            if(port.Bank[1]<140||port.Bank[0]<130){Notice("Need 140 supplies and 130 crowns");return;}
            Vector2 start=new(24,482);
            if(port.Fleet.Any(x=>x.Pos.DistanceTo(start)<78)){Notice("Slipway occupied");return;}
            port.Bank[1]-=140;port.Bank[0]-=130;
            var ship=new Ship{Type=port.Fleet.Count%3,Course=.92f,Pos=start,Target=new(46,679)};
            port.Fleet.Add(ship);Launch(ship);selected=99+port.Fleet.Count;helm=false;tracking=0;
            Notice(SelectedName+" launched");
        }
        bool Navigable(Vector2 dest){
            var p=Chart(District(dest));
            if(FleetAction&&CarrierGap(dest)<91)return false;
            return dest.Y>Max(456,Shore(dest.X)+104)&&p.X>59&&p.Y>40&&p.X<1285&&p.Y<732;
        }
        float CarrierGap(Vector2 local){
            var p=deckBasis.Inverse()*(District(local)-deckOrigin);
            return new Vector2(Max(0,Abs(p.X)-203),p.Z).Length()-67;
        }
        void Sail(Vector2 destination){
            if(SelectedShip==null)return;
            if(!Navigable(destination)){Notice("Choose open water clear of the piers");return;}
            SelectedShip.Target=destination;SelectedShip.Manual=true;SelectedShip.Hold=false;
        }
        static readonly Vector2[] lanes=[new(561,504),new(474,620),new(310,779),new(53,758),new(-185,582),new(-52,491),new(199,482),new(380,488)];
        static readonly int[] firstLeg=[2,7,1,6,3,5,2,4,6,3];
        // Sample along the keel so ships can pass broadside without overlapping at the bow.
        static Vector2 Stations(Ship s)=>Vector2.FromAngle(s.Course+.71f)*(s.Type switch{0=>34,1=>25,_=>16});
        static float Radius(Ship s)=>s.Type switch{0=>23,1=>20,_=>15};
        static float Separation(Ship a,Ship b,out Vector2 push){
            var dx=Stations(a);var dy=Stations(b);
            var d=a.Pos-b.Pos;
            float best=float.MaxValue;
            push=d;
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++){
                var p=d+dx*i-dy*j;
                float gap=p.LengthSquared();
                if(gap<best){best=gap;push=p;}
            }
            push=best<1e-5f?Vector2.Up:push.Normalized();
            return Sqrt(best)-Radius(a)-Radius(b);
        }
        void SpaceFleet(){
            var ships=port.Fleet;
            for(int pass=0;pass<4;pass++){
                bool corrected=false;
                for(int i=0;i<ships.Count;i++){
                    var a=ships[i];
                    for(int j=0;j<i;j++){
                        var b=ships[j];
                        if((a.Hold&&b.Hold)||a.Pos.DistanceSquaredTo(b.Pos)>40000)continue;
                        float gap=Separation(a,b,out var push);
                        if(gap>0)continue;
                        float weight=a.Hold?0:b.Hold?1:.5f;
                        a.Pos-=push*gap*weight;
                        b.Pos+=push*gap*(1-weight);
                        corrected=true;
                    }
                }
                foreach(var ship in ships){
                    var front=Stations(ship)*2;
                    float minV=Max(452,Shore(ship.Pos.X)+83);
                    if(Abs(ship.Pos.X)<113)minV=Max(minV,442+Abs(front.Y)+Radius(ship));
                    if(ship.Pos.Y<minV)ship.Pos.Y=minV;
                    if(FleetAction){
                        // Reserve space for the nearest end of the hull while turning off the bow.
                        float free=Min(CarrierGap(ship.Pos),Min(CarrierGap(ship.Pos-front),CarrierGap(ship.Pos+front)))-Radius(ship);
                        if(free<0){
                            var near=Local(deckOrigin)-ship.Pos;
                            ship.Pos+=near.Normalized()*free*1.04f;
                            corrected=true;
                        }
                    }
                }
                if(!corrected)break;
            }
        }
        void Tick(float dt){
            port.Clock+=dt;
            if(FleetAction)Steam(dt);
            AdvanceRounds();
            for(int i=0;i<13;i++)port.Bank[yieldType[i]]+=Rate(i)*dt;
            for(int index=0;index<port.Fleet.Count;index++){
                var s=port.Fleet[index];
                if(s.Hold)continue;
                var d=s.Target-s.Pos;
                if(d.Length()<(s.Manual?4:24)){
                    if(s.Manual){s.Hold=true;continue;}
                    if(!port.Damage.ContainsKey(6))port.Bank[0]+=8*port.Tier[6];
                    int n=Array.FindIndex(lanes,p=>p.DistanceTo(s.Target)<1);
                    s.Target=lanes[n<0?firstLeg[index]:(n+1)%lanes.Length];
                    d=s.Target-s.Pos;
                }
                var v=d.Normalized();
                foreach(var other in port.Fleet){
                    if(other==s)continue;
                    var delta=s.Pos-other.Pos;
                    float length=delta.Length();
                    float spacing=185-(s.Type+other.Type)*16;
                    if(length<spacing&&d.Length()>17){
                        var away=delta.Normalized();
                        float weight=(spacing-length)/spacing;
                        v+=(away+away.Orthogonal()*.91f)*weight*(s.Manual?.56f:1.47f);
                    }
                }
                var next=s.Pos+v.Normalized()*(dt*(14+.81f*s.Type));
                if(!Navigable(next))next=s.Pos+d.Normalized()*(dt*14);
                s.Course=Mathf.LerpAngle(s.Course,(next-s.Pos).Angle()-.71f,1-Exp(-dt*2.12f));
                s.Pos=next;
            }
            SpaceFleet();
            foreach(var s in port.Fleet)Spread(s);
            if(FleetAction)AdvanceAir(dt);
        }
        void DrawScene(){
            UpdateSun();
            DrawRuins();
            var t=port.Clock;
            sea.SetShaderParameter("clock",t);stone.SetShaderParameter("clock",t);
            running.SetShaderParameter("clock",t);foam.SetShaderParameter("clock",t);
            if(age!=2){
                var hub=District(new(-240,274),55);
                parts[103].Node.Transform=Around(hub,new Basis(Yaw(-.71f).Z,t*.77f),hub);
            }
            foreach(var s in port.Fleet){
                var rotation=Yaw(s.Course);
                var pos=District(s.Pos);
                float roll=t*1.14f+s.Pos.X*.01f;
                s.Model.Transform=Around(P(berth[s.Type]),rotation*new Basis(Vector3.Right,Sin(roll)*.038f)*Yaw(-keel[s.Type]),pos+Vector3.Up*(.52f*Cos(roll)));
                s.Tail.Transform=new(rotation,pos+Vector3.Up*.24f);
                s.Tail.MaterialOverride=s.Hold||!On(Option.Ripples)?stillWater:foam;
            }
            DrawWaves();
            if(age==2)DrawAir();
            DrawStrikes();
            Camera();Animate();Weather();
        }
        void Camera(){
            if(inspect){
                var b=Yaw(-yaw)*new Basis(Vector3.Right,-pitch);
                var box=sample.GetAabb();
                var aim=Id==12&&age!=2?District(anchors[12],42):box.GetCenter();
                eye.Transform=new(b,aim+b.Z*1900);
                eye.Size=span;
                return;
            }
            var half=screen/(Scale*2);
            if(tracking==0)focus=focus.Clamp(half,MapSize-half);
            eye.Size=half.Y*2;
            eye.Transform=new(ScreenPlane,P(focus)+ScreenPlane.Z*1950);
        }
        void Inspect(){
            inspect=!inspect;pan=false;help=false;
            if(!inspect&&selected is >=20 and <100)selected=-1;
            eye.CullMask=inspect?2u:1u;
            if(inspect){
                if(selected<0)selected=0;
                shade.Mesh=sample.Mesh=selected<100&&port.Walls.TryGetValue(Id,out var hit)?hit.Mesh:parts[Id].Node.Mesh;
                studyRotor.Visible=Id==9&&age!=2;
                if(studyRotor.Visible)studyRotor.Mesh=parts[103].Node.Mesh;
                var box=sample.GetAabb();var c=box.GetCenter();
                if(Id==12&&age!=2)c=District(anchors[12],42);
                span=Id==12&&age!=2?180:Id is >=20 and <=25?Max(box.Size.X*.78f,box.Size.Z)*1.15f:Max(104,box.Size.Y+box.Size.Z*.55f)*1.11f;
                stage.SetShaderParameter("center",new Vector2(c.X,c.Z));
                stage.SetShaderParameter("radius",span);
                yaw=0;pitch=.51f;
            }
            Camera();
        }
    }
}
