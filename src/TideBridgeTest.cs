using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        void BridgeTest(){
            void Verify(bool valid,string name){
                if(!valid)throw new InvalidOperationException($"Bridge test {frame} failed at {air.Time:0.00}   {name}");
                GD.Print("PASS "+name);assertions++;
            }
            void Click(Vector2 p,bool right=false){
                using var ev=new InputEventMouseButton{ButtonIndex=right?MouseButton.Right:MouseButton.Left,Pressed=true,Position=p};
                InputCommand(ev);
            }
            if(frame==1){Switch(2);return;}
            var f=air.Jets[0];var su=air.Jets[1];
            var target=new Vector2(2110,1042);
            if(frame==4){
                Verify(sky.Count==6+14&&sky.Any(x=>x.Body.Visible)&&sky.Any(x=>x.Shade.Visible),"cloud and shadow layers");
                Verify(BankLocation(weather[0],0).DistanceTo(BankLocation(weather[0],3))>30,"wind drift");
                Click(ToScreen(Chart(Deck(-83,-6))));
                Verify(helm&&!inspect&&selected==-1,"select the flight deck");
                Click(ToScreen(new(380,375)),true);Verify(!nav.Sailing,"reject inland order");
                Hotkey(Key.O);
                Verify(helm&&zoom<.55f&&ToMap(screen).DistanceTo(SeaSize)<4,"wide overview");
                air.Time=34.61f;
            }
            if(frame==6){
                Verify(f.GearDown>.95f&&f.Pose.Origin.Y<85,"gear down on short final");
                Click(ToScreen(target),true);
                Verify(nav.Sailing&&nav.Target.DistanceTo(P(target))<.02f,"right-click course in deep water");
            }
            if(frame==9){
                Verify(f.Phase==Leg.GoAround&&f.Aborts==1,"wave-off on movement");
                savedClock=air.Time;Hotkey(Key.Space);
            }
            if(frame==12){
                Verify(air.Time==savedClock&&nav.Sailing,"paused course and pilot");
                Hotkey(Key.Space);
                void Step(float n,float hz=30){
                    for(int i=0;i<(int)(n*hz);i++){
                        float dt=1f/hz;
                        Steam(dt);air.Time+=dt;AdvanceFlights(dt);
                        if(!OpenSea(Chart(deckOrigin)))throw new InvalidOperationException("Carrier left deep water");
                    }
                }
                Step(3.6f);
                Verify(f.Phase==Leg.Hold&&JetPose(f,0,0).Origin.Y>230&&GearAmount(f,0)==0,"climb, retract and hold");
                PositionHull();
                Verify(air.Hull.GlobalPosition.DistanceTo(deckOrigin)<.01f&&air.Wash.Visible,"hull and wake follow new heading");
                Verify(air.Hull.GetChild<MeshInstance3D>(3).GlobalPosition.DistanceTo(Deck(-151,43,DeckHeight+3.95f))<.1f,"parked jet stays on deck");
                Hotkey(Key.X);Step(4);
                Verify(!nav.Sailing&&f.Phase==Leg.Final,"braking then retry");
                var mark=JetPose(f,0,0).Origin;
                OrderCarrier(target);Step(.07f);
                Verify(f.Aborts==2&&f.Phase==Leg.GoAround&&JetPose(f,0,0).Origin.DistanceTo(mark)<16,"abort again without a teleport");
                Step(3.7f);
                OrderCarrier(new(537,1354));Step(11);
                Verify(nav.Sailing&&f.Phase==Leg.Hold&&su.Phase==Leg.Hold,"both aircraft wait above moving ship");
                Step(31);
                Verify(!nav.Sailing&&deckOrigin.DistanceTo(nav.Target)<.02f,"long passage ends at requested point");
                int guard=0;
                while((f.Landings<1||su.Landings<1)&&guard++<2100){
                    Step(.05f,20);
                    if(f.Phase==Leg.Final&&su.Phase==Leg.Final)throw new InvalidOperationException("Double clearance");
                }
                Verify(guard<2100,"both recover in sequence");
                GD.Print($"Recovery counts {f.Landings}, {su.Landings}");
                RestartAir();
                air.Time=1.28f;
                OrderCarrier(new(2194,831));Step(1.5f);
                var at=JetPose(f,PhaseTime(f),0);
                var local=deckBasis.Inverse()*(at.Origin-deckOrigin);
                Verify(!f.Special&&Abs(local.Z+5)<.1f&&local.X>130,"catapult remains locked to moving deck");
                Step(1);
                Verify(f.Phase==Leg.Climb&&f.Aborts==0&&f.Departures==1,"takeoff continues under way");
                Step(2);
                Verify(JetPose(f,0,0).Origin.Y>165&&GearAmount(f,0)==0,"clean climb after moving launch");
                Step(17);
                Verify(su.Departures==0&&su.Aborts==1,"airborne wingman waits for recovery");
                Step(17);
                Verify(!nav.Sailing&&deckOrigin.DistanceTo(nav.Target)<2,"second berth reached");
                RestartAir();air.Time=21.12f;
                OrderCarrier(new(923,1279));Step(3,60);
                Verify(su.Departures==1&&su.Aborts==0&&su.Phase==Leg.Climb,"Su-30 launches from moving deck");
                Step(1.4f);
                Verify(JetPose(su,0,0).Origin.Y>160,"Su-30 climbs clear");
                Hotkey(Key.B);
                var point=new Vector2(1385,1238);
                Vector2 onChart=hud.ChartPixel(point);
                Click(onChart,true);
                Verify(nav.Sailing&&nav.Target.DistanceTo(P(point))<.1f,"long-range minimap order");
                Step(4);Hotkey(Key.X);Step(4);
                Verify(!nav.Sailing,"manual stop at sea");
                var saved=deckOrigin;Switch(0);Switch(2);
                Verify(saved.DistanceTo(deckOrigin)<.01f,"carrier position preserved between ports");
                Hotkey(Key.R);Verify(deckOrigin.DistanceTo(HomePort)<.01f,"reset restores anchorage");
            }
            if(frame==14){
                GD.Print($"ALL {assertions} BRIDGE CHECKS PASSED");app.FinishGame();
            }
        }
        internal partial class TideHud{
            internal Vector2 ChartPixel(Vector2 coord)=>Plot(coord)*U;
        }
        void Passage(bool film){
            if(frame==1){
                Switch(2);air.Time=33.05f;hidden=film;
                if(film)FlightKey(Key.B);
            }
            if(film){
                if(frame==43){helm=true;OrderCarrier(new(1830,938));}
                if(frame==71){tracking=2;air.Lead=0;zoom=goal=3.2f;}
                if(frame==161){tracking=1;zoom=goal=1.97f;}
                if(frame==243)ChartView();
                if(frame==307){tracking=1;zoom=goal=2.27f;}
                if(frame>340&&air.Jets[0].Phase==Leg.Final){
                    var j=air.Jets[0];
                    tracking=j.End-j.Age<1.3f?1:2;zoom=goal=tracking==1?2.67f:2.94f;
                }
                if(air.Jets[0].Landings>0&&air.Jets[0].Departures>0&&air.Jets[0].Age>1.28f||frame>=1450)app.FinishGame();
                return;
            }
            switch(frame){
                case 6:Capture("azure");ChartView();break;
                case 11:Capture("chart");FlightKey(Key.B);break;
                case 15:Capture("deck");air.Time=34.88f;OrderCarrier(new(2193,1058));break;
                case 22:tracking=2;air.Lead=0;zoom=goal=3.7f;break;
                case 31:Capture("waveoff");tracking=1;zoom=goal=1.82f;break;
                case 33:for(int i=0;i<190;i++)Tick(1/30f);break;
                case 39:Capture("underway");ChartView();break;
                case 44:Capture("course");hidden=true;tracking=1;zoom=goal=2.14f;break;
                case 49:Capture("wake");Hotkey(Key.G);break;
                case 54:Capture("graphics");Hotkey(Key.G);ResetView();hidden=true;break;
                case 58:for(int i=0;i<384;i++)Tick(1/30f);break;
                case 64:Capture("clouds");Switch(0);break;
                case 69:Capture("saffron");Switch(1);break;
                case 74:Capture("bellhaven");app.FinishGame();break;
            }
        }
    }
}
