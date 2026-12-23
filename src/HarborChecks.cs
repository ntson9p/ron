using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Harbor
    {
        void UseMouse(Vector2 p,MouseButton key=MouseButton.Left,bool pressed=true){
            using var e=new InputEventMouseButton{ButtonIndex=key,Position=p,Pressed=pressed};
            InputCommand(e);
        }
        void Check(){
            void Click(Vector2 p){UseMouse(p);UseMouse(p,MouseButton.Left,false);}
            switch(frame){
                case 2:
                    if(models){
                        Require(buildings.Count==17&&quayTriangles>150000&&faces.Count==0,"3D scene with no painted depth surfaces");
                        var original=eye.Transform;
                        using var key=new InputEventKey{Keycode=Key.F3,Pressed=true};
                        InputCommand(key);
                        using var orbit=new InputEventMouseMotion{Relative=new(87,25),ButtonMask=MouseButtonMask.Left};
                        InputCommand(orbit);StudioCamera();
                        Require(exhibit==0&&samples[0].Visible&&azimuth<-.3f&&eye.CullMask==2,"inspect and orbit HQ");
                        float before=span;
                        UseMouse(screen*.5f,MouseButton.WheelUp);
                        Require(span<before,"model zoom");
                        key.Keycode=Key.Escape;InputCommand(key);
                        Require(exhibit<0&&eye.Transform.IsEqualApprox(original)&&eye.CullMask==1,"return to battle camera");
                    }
                    Require(army.Count==101&&army.Select(v=>v.K).Distinct().Count()==9,"nine unit classes");
                    Require(shots.Count>5&&army.Count(v=>v.Flying)==5,"opening volley and aircraft");
                    Require(sites.Length==4&&hp.All(i=>i>0),"four facilities");
                    Require(paths.IsPointSolid(Tile(new(678,323))),"perimeter wall blocked");
                    Require(!paths.IsPointSolid(Tile(new(446,324)))&&!paths.IsPointSolid(Tile(new(1186,340))),"two gate openings");
                    foreach(var p in new Vector2[]{new(91,571),new(840,714),sites[1],new(512,325)}){
                        Require(AtMap(Screen(p)).DistanceTo(p)<.03f&&eye.UnprojectPosition(Point(p)).DistanceTo(Screen(p))<1,"camera alignment "+p);
                    }
                    foreach(var (a,b,x0,x1,y) in new (Vector2,Vector2,int,int,int)[]{
                        (new(450,403),new(450,239),399,501,323),
                        (new(1114,405),new(1236,266),1138,1240,334)
                    }){
                        var truck=new Unit{P=a,K=Kind.Tank};
                        Require(Route(truck,b),"vehicle has path "+a);
                        bool crossed=false;int steps=0;
                        while(truck.Moving&&steps++<480){
                            Advance(truck,Step);
                            if(truck.P.X>x0&&truck.P.X<x1&&Abs(truck.P.Y-y)<4)crossed=true;
                        }
                        Require(crossed&&truck.P.DistanceTo(b)<9,"vehicle traversed gate "+a);
                    }
                    var ship=new Unit{P=new Vector2(250,636),K=Kind.Patrol};
                    Require(Route(ship,new(328,699))&&!Route(ship,new(600,390)),"boat navigation and land rejection");
                    Require(paths.IsPointSolid(Tile(new(253,674)))&&!paths.IsPointSolid(Tile(new(87,569))),"water and bridge");
                    Hotkey(Key.Space,false);Require(paused,"pause");
                    Click(Icon(army[0]));
                    Require(Selected.Single()==army[0],"click tank");
                    UseMouse(Screen(new(315,501)));UseMouse(Screen(new(419,563)),MouseButton.Left,false);
                    Require(Selected.Count()>=5&&Selected.All(u=>u.Side==0),"drag selection");
                    Click(new Vector2(231*hud.MapBox.Size.X/159,screen.Y-64*hud.MapBox.Size.X/159));
                    Require(Selected.Count()==7&&Selected.All(u=>u.K==Kind.Tank),"armor command card");
                    UseMouse(Screen(new(524,430)),MouseButton.Right);
                    Require(Selected.All(u=>u.Moving),"formation move");
                    Hotkey(Key.X,false);
                    Require(Selected.All(u=>u.Hold&&!u.Moving),"hold");
                    Hotkey(Key.Key5,false);
                    UseMouse(Screen(new(88,101)),MouseButton.Right);
                    Require(Selected.Count()==3&&Selected.All(u=>u.Site==0&&u.Explicit),"relay target");
                    Click(hud.MapBox.GetCenter());
                    Require(zoom>1&&focus.DistanceTo(ChartSize*.5f)<1,"minimap camera");
                    Hotkey(Key.Home,false);
                    Hotkey(Key.E,false);Require(cheap,"economy toggle");Hotkey(Key.E,false);
                    Hotkey(Key.M,false);Require(app.muted,"audio off");Hotkey(Key.M,false);
                    Hotkey(Key.H,false);Require(help,"help");
                    break;
                case 6:
                    Capture("help");
                    Hotkey(Key.H,false);Restart();
                    Hotkey(Key.Q,false);
                    Require(Selected.Count()==5&&army.Count==106&&funds==49302&&supply==87000,"reserve deployment and cost");
                    Hotkey(Key.Q,false);
                    Require(army.Count==106,"reinforcement cooldown");
                    Hotkey(Key.G,false);Click(Screen(new(89,100)));
                    Require(pending==-1&&support>0&&shots.Count>=14&&funds==45102,"targeted missile strike");
                    break;
                case 22:Capture("mission");break;
                case 38:
                    for(int i=0;i<87;i++)Tick(Step);
                    Require(hp[0]<integrity[0],"strike damage");
                    Require(army.Where(u=>u.Flying).All(u=>u.P!=u.Home&&u.Height>10),"aircraft flight");
                    Demolish(2);Demolish(3);
                    for(int i=0;i<28;i++)Tick(Step);
                    Require(Power==0&&damage[2]==1&&damage[3]==1,"radar and motor pool destroyed");
                    int count=army.Count;
                    reinforce=support=0;Button(10);Button(8);
                    Require(army.Count==count&&pending<0,"support disabled");
                    break;
                case 42:
                    if(models)Require(!buildings[6].Node.Visible&&!buildings[7].Node.Visible&&!buildings[8].Node.Visible&&buildings[15].Node.Visible&&buildings[16].Node.Visible,"collapsed geometry and wreckage");
                    Capture("ruins");Demolish(1);
                    for(int i=0;i<60;i++)Tick(Step);
                    Require(victor==1&&paused,"headquarters defeat");
                    break;
                case 46:
                    Restart();
                    if(models)Require(buildings[6].Node.Visible&&buildings[8].Node.Visible&&!buildings[15].Node.Visible,"restore structures");
                    Require(victor<0&&!paused&&army.Count==101&&damage.All(a=>a==0)&&!Selected.Any(),"reset");
                    Select(4);Order(sites[0]);
                    Select(0);Order(sites[0]);
                    Select(7);Order(sites[0]);
                    for(int i=0;i<3600&&victor<0;i++){
                        if(i%690==0){Button(8);Support(sites[0]);}
                        Tick(Step);
                    }
                    GD.Print($"Battle {clock:F1} s   relay {hp[0]:F0}   headquarters {hp[1]:F0}   lost {losses}   kills {kills}");
                    Require(army.All(u=>u.P.IsFinite()&&float.IsFinite(u.Height)),"finite positions");
                    Require(victor==0&&paused,"mission won through combat");
                    break;
                case 50:Capture("victory");Restart();break;
                case 53:
                    for(int i=0;i<2700&&victor<0;i++)Tick(Step);
                    GD.Print($"Autonomous play {clock:F1} s   lost {losses}   kills {kills}   waves {wave}   winner {victor}");
                    Require(wave>0&&kills>0&&losses>0,"reinforcing AI and autonomous combat");
                    GD.Print("ALL CHECKS PASSED");app.FinishGame();break;
            }
        }
        void Profile(){
            if(frame==65){Select(0);Order(new(441,245));}
            if(frame==159){Button(8);Support(new(91,86));}
            if(frame==250){Select(-1);zoom=goalZoom=1.49f;focus=new(490,238);}
            if(frame==440){zoom=goalZoom=1;focus=ChartSize*.5f;Demolish(2);Demolish(3);}
            if(frame==810){
                var data=timings.OrderBy(t=>t).ToArray();
                using var outputImage=app.GetViewport().GetTexture().GetImage();
                GD.Print(FormattableString.Invariant($"Output {outputImage.GetSize()}   economy {cheap}   {data.Length} frames   {1000/data.Average():F1} fps   p50 {data[375]:F2} ms   p95 {data[712]:F2} ms   p99 {data[742]:F2} ms"));
                System.IO.File.WriteAllLines(System.IO.Path.Combine(output,"timings.csv"),timings.Select(t=>FormattableString.Invariant($"{t:F4}")));
                app.FinishGame();
            }
        }
        void Film(){
            float Ramp(int a,int b)=>Mathf.SmoothStep(a,b,frame);
            if(models&&!OS.GetCmdlineUserArgs().Contains("--soak")){
                if(frame==56){hidden=true;Select(0);Order(new(461,230));}
                if(frame==72)Select(-1);
                if(frame>=124&&frame<604){
                    int segment=(frame-124)/120;
                    float t=((frame-124)%120)/120f;
                    int id=segment switch{0=>0,1=>1,2=>3,_=>2};
                    if(exhibit!=id)Inspect(id);
                    azimuth=segment switch{0=>-.58f+1.06f*t,1=>.29f-.67f*t,2=>-.66f+1.35f*t,_=>.48f-1.49f*t};
                    elevation=.38f+Sin(PI*t)*.156f;
                    span=exhibits[id].Height*(1.06f-.11f*t);
                    return;
                }
                if(frame==604){Inspect(-1);hidden=true;}
                if(frame==664)Demolish(2);
                if(frame==791)hidden=false;
                if(frame==841)app.FinishGame();
                float close=Ramp(48,123);
                zoom=goalZoom=1+.87f*close;
                focus=(ChartSize*.5f).Lerp(new(394,312),close);
                if(frame>=604){
                    float back=Ramp(702,793);
                    zoom=goalZoom=1.84f-.84f*back;
                    focus=new Vector2(823,368).Lerp(ChartSize*.5f,back);
                }
                return;
            }
            if(frame==63){Select(0);Order(new(455,231));}
            if(frame==94){hidden=true;Select(-1);}
            if(frame==215){Button(8);Support(sites[0]);}
            if(frame==360)Demolish(2);
            if(frame==492)hidden=false;
            if(OS.GetCmdlineUserArgs().Contains("--soak")){
                if(frame%60==0)TestDepth();
                if(frame is 480 or 540 or 720 or 1020)Capture("late"+frame);
                if(frame==1083)app.FinishGame();
            }else if(frame==541)app.FinishGame();
            float field=Ramp(89,166)-Ramp(411,506);
            zoom=goalZoom=1+.597f*field;
            focus=(ChartSize*.5f).Lerp(new Vector2(402,216).Lerp(new Vector2(758,360),Ramp(272,353)),field);
        }
        void TestDepth(){
            using var shot=app.GetViewport().GetTexture().GetImage();
            int missing=0;
            for(int y=1;y<shot.GetHeight();y+=7)for(int x=1;x<shot.GetWidth();x+=7){
                var c=shot.GetPixel(x,y);
                if(c.R8<63&&c.R8>36&&c.G8>=72&&c.G8<=90&&c.B8>57&&c.B8<78)missing++;
            }
            // Detect holes left in the opaque pass on Intel GL. A small number
            // of pixels in the water can legitimately match the clear color.
            int samples=shot.GetHeight()*shot.GetWidth()/49;
            Require(missing<samples/100,$"terrain and model coverage at frame {frame}, {missing} of {samples} samples in clear-color range");
        }
    }
}
