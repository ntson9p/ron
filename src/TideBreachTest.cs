using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace Farwater;
internal partial class Battle
{
    internal partial class Tide
    {
        Vector2 StrikeMark(int i)=>Chart(TowerPlan.World(i switch{
            0=>new(-9,77,41),1=>new(-38.5f,46,19),2=>new(3,147,6),
            3=>new(-37,95,40),_=>new(26,35,41)
        }));
        void TowerShot(int i){
            var p=StrikeMark(i);
            PointClick(p,true);
            var shot=port.Rounds.Last();
            if(shot.Id!=TowerId)throw new InvalidOperationException("Trial missed tower");
            impact=shot.Born+shot.Duration;
            if(!args.Contains("--benchmark"))GD.Print($"Aim {i} {TowerPlan.LocalPoint(shot.Hit)}   impact {impact}");
        }
        void BreachView(bool film){
            void Still(string name){if(!film)Capture(name);}
            if(frame==1){
                Switch(2);Hotkey(Key.Z);mouse=ToScreen(StrikeMark(0));
                if(film)hidden=true;
            }
            if(frame==4)Still("aim");
            if(frame==5){
                hidden=true;
                zoom=goal=FleetAction?4.4f:3.81f;
            }
            if(frame==8){Still("before");TowerShot(0);}
            if(film){
                if(frame==251)TowerShot(1);
                if(frame==499)TowerShot(2);
                if(frame>815)app.FinishGame();
                return;
            }
            void Step(float t){
                while(port.Clock<t)Tick(1/30f);
            }
            switch(frame){
                case 13:Step(impact+.17f);break;
                case 16:Still("strike");Step(impact+.61f);break;
                case 19:Still("fall");Step(impact+2.8f);break;
                case 22:Still("fire");Step(impact+12.8f);break;
                case 25:Still("after");TowerShot(1);break;
                case 31:Step(impact+3.25f);break;
                case 34:Still("second");Step(impact+13);break;
                case 38:Still("pair");TowerShot(2);break;
                case 42:Step(impact+2.86f);break;
                case 45:Still("roof");Step(impact+13);break;
                case 48:Still("three");Hotkey(Key.L);TowerShot(3);break;
                case 53:Step(impact+13);break;
                case 56:Still("corner");app.FinishGame();break;
            }
        }
        int checks;
        Vector3 firstPoint,roofPoint,otherFace,through;
        float firstAmount;
        void BreachChecks(){
            void Expect(bool ok,string about){
                if(!ok)throw new InvalidOperationException($"Breach test failed at {frame}: {about}");
                checks++;GD.Print("PASS "+about);
            }
            Vector3 Probe(int index){
                var picked=Aim(StrikeMark(index),out var p);
                Expect(picked?.Id==TowerId,"picked tower at mark "+index);
                return p;
            }
            void Resolve(){
                port.Clock=impact+.07f;AdvanceRounds();
                port.Clock+=14;AdvanceRounds();
            }
            if(frame==1){
                Switch(2,true);Hotkey(Key.Z);
                Expect(Armed&&zoom>3,"frame tower with an armed ship");
                firstPoint=Probe(0);roofPoint=Probe(2);otherFace=Probe(1);
                TowerShot(0);
                Expect(port.Breaches.Count==0&&port.Tower==null,"intact before impact");
                Hotkey(Key.Space);savedClock=port.Clock;
            }
            if(frame==4){
                Expect(port.Clock==savedClock&&port.Rounds.Count==1,"paused order");
                Hotkey(Key.Space);
            }
            if(frame==125){
                var s=sites[TowerId];
                Expect(port.Breaches.Count==1&&s.Model.Visible&&s.Debris==null&&s.Split==null,"one local cut, no collapse");
                Expect(port.Damage.Count==0&&Rate(3)>0&&Rate(3)<.63f,"reduced output");
                Expect(port.Breaches[0].Hit.DistanceTo(firstPoint)<.01f,"shot hit requested point");
                Expect(port.Tower.InteriorFaces>100&&port.Tower.Batches.Count==0,"exposed structure committed");
                firstAmount=port.Tower.Intact;
                Expect(firstAmount>.65f&&firstAmount<1,"most of the shell remains");
                through=Probe(0);GD.Print($"Pick depth increased by {through.DistanceTo(firstPoint):0.00}");
                Expect(through.DistanceTo(firstPoint)>2&&through.Z<firstPoint.Z,"new picking surface behind original facade");
                Expect(Probe(1).DistanceTo(otherFace)<.08f&&Probe(2).DistanceTo(roofPoint)<.08f,"untouched wall and roof");
                port.Clock+=24;AdvanceRounds();
                Expect(s.Model.Mesh==port.Tower.Mesh&&port.Tower.Intact==firstAmount,"stable after effects fade");
                Switch(0);
                Expect(port.Breaches.Count==0&&port.Tower==null,"separate medieval state");
            }
            if(frame==127){
                Switch(2);Hotkey(Key.Z);
                Expect(Probe(0).DistanceTo(through)<.02f,"same hole after switching port");
                TowerShot(0);
                Expect(port.Rounds[0].Hit.DistanceTo(through)<.01f,"second missile targets interior");
                Resolve();
                Expect(port.Tower.Intact<firstAmount&&port.Breaches.Count==2,"repeat strike widens damage");
                Expect(Probe(2).DistanceTo(roofPoint)<.08f,"roof retained after second hit");
                TowerShot(1);Resolve();
                Expect(port.Breaches.Count==3&&Probe(1).DistanceTo(otherFace)>1,"separate breach across corner");
                TowerShot(2);Resolve();
                Expect(port.Breaches.Count==4&&Probe(2).DistanceTo(roofPoint)>1,"roof can be opened independently");
                Expect(sites.Values.All(x=>x.Model.Visible)&&port.Damage.Count==0,"neighbors and tower still standing");
                Hotkey(Key.L);
                Expect(Probe(0).DistanceTo(firstPoint)<.02f&&port.Tower==null&&Rate(3)==.63f,"reset restores original mesh and production");
                TowerShot(3);Hotkey(Key.L);AdvanceRounds();
                Expect(port.Rounds.Count==0&&port.Tower==null&&sites[3].Rebuild==null,"cancel queued cut");
                TowerShot(3);Switch(1);Switch(2);Resolve();
                Expect(port.Breaches.Count==1&&port.Tower.Intact>.7f,"corner hit survives switching midflight");
                Hotkey(Key.R);
                Expect(port.Tower==null&&port.Breaches.Count==0,"port reset");
            }
            if(frame>=129){GD.Print($"ALL {checks} BREACH CHECKS PASSED");app.FinishGame();}
        }
    }
}
