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
        string[] args;
        bool automated,verifySun;
        int frame;
        string output;
        ulong previous;
        readonly List<double> timings=new();
        void InitRun(string[] options){
            args=options;
            fullRuins=args.Contains("--full-ruins");
            pinDetails=args.Contains("--pin-details");
            verifySun=args.Contains("--verify-sun");
            bool breach=args.Any(x=>x is "--breach-view" or "--breach-film" or "--breach-check");
            automated=args.Any(x=>x is "--catalog" or "--check" or "--tour" or "--benchmark" or "--sortie" or "--flight-film" or "--flight-check" or "--bridge-check" or "--passage" or "--sea-film" or "--strike-view" or "--strike-film" or "--strike-check");
            automated|=breach||args.Any(x=>x is "--patterns-view" or "--patterns-film" or "--patterns-check");
            automated|=args.Any(x=>x is "--support-check" or "--support-view" or "--support-film" or "--cache-check");
            if(!automated)return;
            output=args.FirstOrDefault(x=>x.StartsWith("--out="))?[6..]??ProjectSettings.GlobalizePath("user://cities");
            System.IO.Directory.CreateDirectory(output);
            if(args.Contains("--fullhd")){app.GetWindow().Borderless=true;app.GetWindow().Size=new(1920,1080);}
            Engine.MaxFps=0;
            GD.Print(RenderingServer.GetVideoAdapterName());
        }
        void Capture(string name){
            using var img=app.GetViewport().GetTexture().GetImage();
            if(img.SavePng(System.IO.Path.Combine(output,name+".png"))!=Error.Ok)throw new InvalidOperationException(name);
            GD.Print(name+" "+img.GetSize());
        }
        void Run(ref float dt){
            frame++;
            dt=1/30f;
            if(args.Contains("--cache-check")){CacheChecks();return;}
            if(args.Any(x=>x is "--support-check" or "--support-view" or "--support-film")){SupportTrial();return;}
            if(args.Contains("--patterns-check")){CheckPatterns();return;}
            if(args.Contains("--patterns-view")||args.Contains("--patterns-film")){ShowPatterns(args.Contains("--patterns-film"));return;}
            if(args.Contains("--breach-view")||args.Contains("--breach-film")){BreachView(args.Contains("--breach-film"));return;}
            if(args.Contains("--breach-check")){
                if(args.Contains("--customs"))CustomsChecks();else BreachChecks();
                return;
            }
            if(args.Contains("--strike-view")||args.Contains("--strike-film")){SalvoFilm(args.Contains("--strike-film"));return;}
            if(args.Contains("--strike-check")){SalvoTest();return;}
            if(args.Contains("--bridge-check")){BridgeTest();return;}
            if(args.Contains("--passage")||args.Contains("--sea-film")){Passage(args.Contains("--sea-film"));return;}
            if(args.Contains("--sortie")){AirGallery();return;}
            if(args.Contains("--flight-film")){AirFilm();return;}
            if(args.Contains("--flight-check")){AirTest();return;}
            if(args.Contains("--benchmark")){
                bool street=args.Contains("--street");
                bool harbor=street||args.Contains("--bombard")||args.Contains("--peace");
                if(street)StreetBenchmark();
                bool paired=args.Contains("--paired");
                bool house=paired||args.Contains("--customs");
                if(house||args.Contains("--tower")){
                    harbor=true;
                    if(frame==1){
                        Switch(2);Hotkey(house?Key.Q:Key.Z);
                        if(paired)PairView();
                        mouse=ToScreen(house?CustomsMark(0):StrikeMark(0));
                    }
                    if(frame is 65 or 202 or 338){
                        int mark=frame==65?0:frame==202?1:2;
                        mouse=ToScreen(house?CustomsMark(mark):StrikeMark(mark));
                        if(!args.Contains("--peace")){
                            if(house)CustomsShot(mark);else TowerShot(mark);
                            if(paired){
                                selected=104;TowerShot(mark);selected=100;
                            }
                        }
                    }
                    if(frame==508&&!args.Contains("--peace")&&port.Breaches.Count!=(paired?6:3))
                        throw new InvalidOperationException("Incomplete breach benchmark");
                }
                if(harbor&&!street&&frame==1&&!house&&!args.Contains("--tower")){Switch(2);hidden=true;selected=100;}
                if(args.Contains("--bombard")&&frame is 65 or 169 or 272 or 374){
                    int id=frame switch{65=>3,169=>4,272=>0,_=>6};
                    TryFire(Sight(id));
                }
                if(args.Contains("--sailing")&&frame==1){Switch(2);air.Time=34.35f;OrderCarrier(new(2474,1198));}
                var now=Time.GetTicksUsec();
                if(frame>Warmup)timings.Add((now-previous)/1000d);
                previous=now;
                if(frame==230&&!harbor){if(args.Contains("--sailing"))FlightKey(Key.B);else FocusOn(0);}
                if(frame==360&&!harbor)ResetView();
                if(frame==Warmup+450){
                    var frames=timings.Order().ToArray();
                    using var img=app.GetViewport().GetTexture().GetImage();
                    GD.Print(FormattableString.Invariant($"Output {img.GetSize()}   economy {economy}   {frames.Length} frames   {1000/frames.Average():F1} fps   p50 {frames[225]:F2} ms   p95 {frames[427]:F2} ms   p99 {frames[445]:F2} ms"));
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(output,"timings.csv"),timings.Select(x=>FormattableString.Invariant($"{x:F4}")));app.FinishGame();
                }
                return;
            }
            if(args.Contains("--tour")){
                int k=(frame-1)%260;
                if(frame==781){app.FinishGame();return;}
                if(k==0){Switch((frame-1)/260);hidden=false;}
                if(k==44)hidden=true;
                if(k<143){
                    float alpha=Mathf.SmoothStep(42,142,k);
                    zoom=goal=1+.86f*alpha;
                    focus=center.Lerp(new Vector2(495,335),alpha);
                }
                if(k==144){selected=100;Inspect();}
                if(k>=144)yaw=-.9f+.0141f*(k-144);
                return;
            }
            if(args.Contains("--check")){Checks();return;}
            int n=(frame-1)%35;
            if(frame==106){app.FinishGame();return;}
            if(n==0){Switch((frame-1)/35);hidden=false;}
            string s=new[]{"saffron","bellhaven","azure"}[age];
            if(n==4)Capture(s);
            if(n==5)hidden=true;
            if(n==8)Capture(s+"-field");
            if(n==9)FocusOn(0);
            if(n==12)Capture(s+"-core");
            if(n==13)FocusOn(100);
            if(n==16)Capture(s+"-fleet");
            if(n==17){selected=0;Inspect();}
            if(n==20)Capture(s+"-hall");
            if(n==21){Inspect();selected=100;Inspect();yaw=-.23f;pitch=.381f;}
            if(n==24)Capture(s+"-ship");
            if(n==25){Inspect();ResetView();hidden=false;selected=1;Improve();noteTime=0;}
            if(n==28)Capture(s+"-trade");
            if(n==29){selected=101;Inspect();}
            if(n==32)Capture(s+"-second");
            if(n==33){Inspect();ResetView();}
        }
        int assertions;
        void AirGallery(){
            string[] names=["battle","deck","launch","dogfight","salvo","flares","impact","final","touchdown","sunset","settings","raptor","flanker","carrier","sentinel","water","flat","saffron","bellhaven"];
            int index=(frame-1)/6;
            if(index==names.Length){app.FinishGame();return;}
            if(frame%6==0)Capture(names[index]);
            if(frame%6!=1)return;
            if(inspect)Inspect();
            if(index>16)Switch(index-17);else Switch(2);
            ResetView();hidden=index!=0;paused=false;panel=false;
            if(index<=16){
                air.Time=index switch{0=>7.14f,1=>.8f,2=>3.29f,3=>7.47f,4=>10.84f,5=>11.74f,6=>12.97f,7=>34.71f,8=>35.68f,_=>20.64f};
                if(index is 1 or 2 or 7 or 8)FlightKey(Key.B);
                if(index==2){tracking=2;zoom=goal=4;air.Lead=0;}
                if(index==3){zoom=goal=2.65f;focus=new(1205,274);}
                if(index==4||index==5){zoom=goal=1.97f;focus=new(432,256);}
                if(index==6){zoom=goal=2.28f;focus=new(260,187);}
                if(index==9||index==10)Change(7);
                if(index==10){hidden=false;Hotkey(Key.G);}
                if(index>=11&&index<=14){selected=index switch{11=>21,12=>22,13=>20,_=>25};Inspect();yaw=-.59f;pitch=.61f;}
                if(index==15||index==16){FocusOn(100);zoom=goal=2.27f;}
                if(index==16)Change(EcoPreset);
            }else Change(FullPreset);
        }
        void AirFilm(){
            if(frame>1200){app.FinishGame();return;}
            if(frame==1){Switch(2);FlightKey(Key.K);hidden=true;}
            if(frame==59||frame==272||frame==706){
                tracking=2;air.Lead=0;zoom=goal=frame==59?4.7f:3.77f;
            }
            if(frame==185||frame==346||frame==498||frame==597||frame==840||frame==985){
                tracking=0;
                (focus,zoom)=frame switch{
                    185=>(new Vector2(1160,264),1.96f),
                    346=>(new Vector2(363,201),2.06f),
                    498=>(MapCenter,1),
                    597=>(new Vector2(1042,233),1.94f),
                    840=>(new Vector2(896,546),1.49f),
                    _=>(new Vector2(1140,735),2.37f)};
                goal=zoom;
            }
            if(frame==416||frame==919){tracking=2;air.Lead=0;zoom=goal=3.74f;}
            if(frame==1042)FlightKey(Key.B);
        }
        void AirTest(){
            void Verify(bool valid,string name){
                if(!valid)throw new InvalidOperationException($"Flight test {frame}: {name}");
                GD.Print("PASS "+name);assertions++;
            }
            void Click(float x,float y){
                using var press=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=new Vector2(x,y)*hud.U,Pressed=true};
                InputCommand(press);
            }
            var w=hud.Size.X/hud.U;var h=hud.Size.Y/hud.U;
            if(frame==1){Switch(2);return;}
            if(frame==3){
                Verify(FleetAction&&air.Jets.Length==4&&air.Pads.Length==2,"aircraft and launchers");
                foreach(int id in new[]{20,21,22,23,24,25})Verify(parts[id].Node.GetAabb().Size.Length()>3,parts[id].Name+" mesh");
                var r=parts[21].Node.GetAabb().Size;
                var f=parts[22].Node.GetAabb().Size;
                Verify(Abs(r.X-18.9f)<.1f&&Abs(r.Z-13.6f)<.2f,"Raptor footprint");
                Verify(Abs(f.X-21.9f)<.1f&&Abs(f.Z-14.7f)<.2f,"Flanker footprint");
                Verify(!Navigable(Local(deckOrigin)),"blocked carrier berth");
                Verify(ripples.Count>=6,"ship disturbances");
                Click(w-358,h-32);Verify(panel,"graphics button");
                for(int i=0;i<settings.Length;i++){
                    bool initial=settings[i];
                    Click(w/2,h/2-244+i*41);Verify(settings[i]!=initial,labels[i]+" toggle");
                    Click(w/2,h/2-244+i*41);Verify(settings[i]==initial,labels[i]+" restore");
                }
                Click(w/2-124,h/2+298);Verify(economy&&!colorPass.Visible&&!depthPass.Visible,"economy preset");
            }
            if(frame==6){
                Verify(mirror.RenderTargetUpdateMode==SubViewport.UpdateMode.Disabled,"mirror render suspended");
                Click(w/2+124,h/2+298);Hotkey(Key.G);
                Verify(!panel&&!economy&&colorPass.Visible&&depthPass.Visible,"full preset and close");
                Click(53,h-28);Verify(tracking==1,"carrier button");
                Click(202,h-28);Verify(tracking==2,"follow button");
                Hotkey(Key.J);Verify(air.Lead==1,"change wingman");
                Click(323,h-28);Verify(tracking==1&&air.Time==0,"restart launch");
            }
            if(frame==9){
                Verify(mirror.RenderTargetUpdateMode==SubViewport.UpdateMode.Always,"mirror resumed");
                AirClick(Chart(Deck(-85,0)),true);Verify(inspect&&Id==20,"inspect carrier");
                Hotkey(Key.Right);Verify(Id==21,"inspect F-22");
                Hotkey(Key.Right);Verify(Id==22,"inspect Su-30");
                Hotkey(Key.Right);Verify(Id==25,"inspect SAM");
                Hotkey(Key.Escape);Verify(!inspect&&selected==-1,"exit flight viewer");
                Hotkey(Key.Home);Verify(tracking==0&&zoom==1,"return to city");
                Hotkey(Key.Space);savedClock=air.Time;
            }
            if(frame==12){
                Verify(air.Time==savedClock,"paused flight");
                Hotkey(Key.Space);
                float vmax=0,alt=0,closest=9999;
                var prev=Flight(0,false);
                for(int i=1;i<=2400;i++){
                    float t=i/60f;
                    var j=Flight(t,false);
                    if(!j.IsFinite())throw new InvalidOperationException("Invalid aircraft transform");
                    vmax=Max(vmax,j.Origin.DistanceTo(prev.Origin)*60);
                    alt=Max(alt,j.Origin.Y);
                    closest=Min(closest,j.Origin.DistanceTo(Route(t+20)));
                    prev=j;
                }
                GD.Print($"Peak velocity {vmax}    wing separation {closest}    altitude {alt}");
                Verify(vmax<310&&alt>170&&closest>63,"continuous patrol and altitude");
                Verify(Route(0).IsEqualApprox(Route(40))&&Route(0).DistanceTo(Deck(66,-5,43.6f))<.01f,"catapult return");
                Verify(Route(3.45f).DistanceTo(Deck(220,-5,44))<.03f,"bow rotation");
                Verify(Route(Touchdown).DistanceTo(Deck(-139,2,43.6f))<.05f,"touchdown on cable");
                air.Time=2;
            }
            if(frame==14){
                Verify(air.Jets[0].Heat>.8f&&air.Jets[0].GearDown==1,"afterburner and extended gear");
                air.Time=7;
            }
            if(frame==16){
                Verify(air.Jets[0].GearDown==0&&air.Projectiles.Node.Multimesh.VisibleInstanceCount>0,"air intercept and gear retraction");
                air.Time=11.84f;
            }
            if(frame==18){
                Verify(air.Projectiles.Node.Multimesh.VisibleInstanceCount>=2&&air.Light.Node.Multimesh.VisibleInstanceCount>25,"SAM, flares and ground attack");
                air.Time=13.03f;
            }
            if(frame==20){
                Verify(air.Cloud.Node.Multimesh.VisibleInstanceCount>=10&&air.Pads[0].Basis.Y.Length()<1,"ground impact");
                air.Time=35.62f;
            }
            if(frame==22){
                Verify(air.Jets[0].GearDown==1&&air.Jets[0].Heat==0,"arrested landing");
                Switch(1);Verify(!FleetAction&&air==null&&ripples.Count==0,"remove flight scene and wakes");
                Switch(2);Verify(FleetAction&&air.Time==0,"rebuild air wing");
                GD.Print($"ALL {assertions} FLIGHT CHECKS PASSED");app.FinishGame();
            }
        }
        float savedClock;
        void Checks(){
            void Test(bool pass,string description){
                if(!pass)throw new InvalidOperationException($"Check {frame} failed at {places[age]}   {description}");
                GD.Print($"PASS {places[age]}    {description}");assertions++;
            }
            void Click(Vector2 p,MouseButton button=MouseButton.Left){
                using var mouseEvent=new InputEventMouseButton{ButtonIndex=button,Position=p,Pressed=true};
                InputCommand(mouseEvent);
            }
            int step=(frame-1)%22;
            if(frame==67){
                Switch(0);
                Test(port.Tier[1]==2&&port.Fleet.Count==7,"return to active port");
                Hotkey(Key.R);
                Test(port.Tier.All(v=>v==1)&&port.Fleet.Count==6&&port.Clock==0,"reset selected city");
                Test(cities[1].Tier[1]==2&&cities[2].Tier[1]==2,"other cities preserved");
                GD.Print($"ALL {assertions} CHECKS PASSED");app.FinishGame();return;
            }
            if(step==0){
                int choice=(frame-1)/22;
                if(choice!=0)Click(new Vector2(screen.X/2+(choice-1)*148*hud.U,32*hud.U));
                Test(age==choice&&triangles>120000&&treeCount>130&&treeCount<=640,"geometry and planting");
                Test(port.Fleet.Count==6&&port.Fleet.Select(x=>x.Type).Distinct().Count()==3,"three ship classes");
                Test(Enumerable.Range(0,13).All(parts.ContainsKey),"thirteen civic sites");
                Test(Enumerable.Range(0,12).All(i=>parts[i].Node.GetAabb().Size.Y<192),"moderate building heights");
                Test(anchors.All(p=>ToScreen(Chart(District(p))).DistanceTo(eye.UnprojectPosition(District(p)))<1),"ground projection");
                Test(anchors.All(p=>Local(District(p)).DistanceTo(p)<.01f),"street coordinates");
                Hotkey(Key.Space);savedClock=port.Clock;
            }
            if(step==3){
                Test(paused&&port.Clock==savedClock,"pause");
                Click(ToScreen(Chart(District(anchors[1],17))));
                Test(selected==1,"market selection");
                float coins=port.Bank[0],lore=port.Bank[2],outputBefore=Rate(1);
                Hotkey(Key.U);
                Test(port.Tier[1]==2&&port.Bank[0]==coins-110&&port.Bank[2]==lore-35&&Rate(1)>outputBefore,"production upgrade and cost");
                Click(ToScreen(Chart(District(port.Fleet[0].Pos))));
                Test(selected==100,"select flagship");
                Click(ToScreen(Chart(District(anchors[0]))),MouseButton.Right);
                Test(!SelectedShip.Manual,"reject sailing inland");
                Click(ToScreen(Chart(District(new(199,619)))),MouseButton.Right);
                Test(SelectedShip.Manual,"open water order");
                for(int i=0;i<200;i++)Tick(1/30f);
                Test(SelectedShip.Hold&&SelectedShip.Pos.DistanceTo(new Vector2(199,619))<5,"ship anchors at destination");
                Hotkey(Key.T);Test(!SelectedShip.Hold&&!SelectedShip.Manual,"resume trade");
                Hotkey(Key.I);
                Test(inspect&&sample.Mesh==SelectedShip.Model.Mesh,"inspect same ship mesh");
                using var e=new InputEventMouseMotion{ButtonMask=MouseButtonMask.Left,Relative=new Vector2(60,18)};
                InputCommand(e);float original=span;
                Click(mouse,MouseButton.WheelUp);
                Test(yaw<-.2f&&pitch>.55f&&span<original,"orbit and magnify");
                Hotkey(Key.Left);
                Test(inspect&&selected==12,"cycle from ship to civic site");
                Hotkey(Key.Escape);Hotkey(Key.Home);
                Test(!inspect&&eye.CullMask==1&&zoom==1,"map restored");
            }
            if(step==8){
                var supplies=port.Bank[1];
                Click(new Vector2(screen.X-209*hud.U,screen.Y-32*hud.U));
                Test(port.Fleet.Count==7&&supplies-port.Bank[1]==140&&selected==106,"launch from shipyard");
                Hotkey(Key.N);
                Test(port.Fleet.Count==7,"occupied slipway");
                Test(port.Bank.All(x=>x>0),"treasury solvent");
                Hotkey(Key.Space);Hotkey(Key.C);
            }
            if(step==10){
                Test(zoom>1.5f&&selected==0,"focus City Center");
                Hotkey(Key.I);Test(inspect&&sample.Mesh==parts[0].Node.Mesh,"inspect City Center");
            }
            if(step==13){
                Hotkey(Key.Escape);Hotkey(Key.Home);
                float balance=port.Bank[0];
                    float closest=float.MaxValue;
                    for(int i=0;i<3600;i++){
                    Tick(1/30f);
                        for(int j=0;j<port.Fleet.Count;j++)for(int k=0;k<j;k++)
                            closest=Min(closest,Separation(port.Fleet[j],port.Fleet[k],out _));
                    if(port.Fleet.Any(s=>!s.Pos.IsFinite()||s.Pos.Y<Shore(s.Pos.X)+52))throw new InvalidOperationException("Offshore course");
                }
                    Test(closest>-2.5f,$"keel clearance at closest approach {closest:F2}");
                    Test(port.Bank[0]>balance+120*Enumerable.Range(0,13).Where(i=>yieldType[i]==0).Sum(Rate)+20,"two minutes of production and trade");
                Hotkey(Key.H);
            }
            if(step==16){
                Test(help,"field manual");
                if(age==0)Capture("controls");
                Hotkey(Key.H);Hotkey(Key.E);Test(economy,"economy mode");Hotkey(Key.E);
            }
            if(step==20)Capture("traffic"+age);
        }
    }
}
