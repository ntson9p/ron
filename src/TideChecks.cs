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
        bool automated;
        int frame;
        string output;
        ulong previous;
        readonly List<double> timings=new();
        void InitRun(string[] options){
            args=options;
            automated=args.Any(x=>x is "--catalog" or "--check" or "--tour" or "--benchmark");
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
            if(args.Contains("--benchmark")){
                var now=Time.GetTicksUsec();
                if(frame>60)timings.Add((now-previous)/1000d);
                previous=now;
                if(frame==230)FocusOn(0);
                if(frame==360)ResetView();
                if(frame==510){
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
