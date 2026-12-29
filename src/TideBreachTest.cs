using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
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
        Vector2 CustomsMark(int i)=>Chart(Plans[CustomsId].World(i switch{
            0=>new(9,22,33),1=>new(-44,25,-7),2=>new(24,47,15),
            3=>new(-43,27,29),4=>new(0,60,14),5=>new(35,16,42),_=>new(7,10,36)
        }));
        void TowerShot(int i)=>SendShot(TowerId,StrikeMark(i),i);
        void CustomsShot(int i)=>SendShot(CustomsId,CustomsMark(i),i);
        void PairView(){
            focus=Chart(Plans[CustomsId].World(new(0,58,-68)));
            zoom=goal=FleetAction?3.15f:2.71f;
        }
        void SendShot(int id,Vector2 p,int i){
            PointClick(p,true);
            var shot=port.Rounds.Last();
            if(shot.Id!=id)throw new InvalidOperationException($"Shot {i} missed site {id}");
            impact=shot.Born+shot.Duration;
            if(!args.Contains("--benchmark"))GD.Print($"Aim {i} {Plans[id].LocalPoint(shot.Hit)}   impact {impact}");
        }
        void BreachView(bool film){
            bool house=args.Contains("--customs");
            void Send(int index){if(house)CustomsShot(index);else TowerShot(index);}
            void Still(string name){if(!film)Capture(name);}
            if(frame==1){
                Switch(2);Hotkey(house?Key.Q:Key.Z);mouse=ToScreen(house?CustomsMark(0):StrikeMark(0));
                if(film)hidden=true;
            }
            if(frame==4)Still("aim");
            if(frame==5){
                hidden=true;
                zoom=goal=house?(FleetAction?6.64f:5.72f):(FleetAction?4.4f:3.81f);
            }
            if(frame==8){Still("before");Send(0);}
            if(film){
                if(frame==251)Send(1);
                if(frame==499)Send(2);
                if(frame>(house?993:815))app.FinishGame();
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
                case 25:Still("after");Send(1);break;
                case 31:Step(impact+3.25f);break;
                case 34:Still("second");Step(impact+13);break;
                case 38:Still("pair");Send(2);break;
                case 42:Step(impact+2.86f);break;
                case 45:Still("roof");Step(impact+13);break;
                case 48:Still("three");Hotkey(Key.L);Send(3);break;
                case 53:Step(impact+13);break;
                case 56:
                    Still("corner");
                    if(!house){app.FinishGame();break;}
                    Hotkey(Key.L);Send(4);break;
                case 61:Step(impact+13);break;
                case 64:Still("cupola");Hotkey(Key.L);Send(0);break;
                case 68:Step(impact+13);Send(0);break;
                case 73:Step(impact+13);break;
                case 76:
                    Still("repeat");Hotkey(Key.Z);TowerShot(0);
                    PairView();
                    break;
                case 81:Step(impact+13);break;
                case 85:Still("both");app.FinishGame();break;
            }
        }
        int checks;
        Remnant TestTower=>port.Walls.GetValueOrDefault(TowerId);
        Vector3 firstPoint,roofPoint,otherFace,through;
        float firstAmount;
        void CustomsChecks(){
            void Expect(bool ok,string about){
                if(!ok)throw new InvalidOperationException($"Customs test failed at {frame}: {about}");
                checks++;GD.Print("PASS "+about);
            }
            Vector3 Probe(int i){
                var picked=Aim(CustomsMark(i),out var p);
                Expect(picked?.Id==CustomsId,"picked Customs at "+i);
                return p;
            }
            void Settle(){
                port.Clock=port.Rounds.Max(r=>r.Born+r.Duration)+.05f;AdvanceRounds();
                port.Clock+=14;AdvanceRounds();
            }
            void Button(int x){
                using var click=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,
                    Position=new(x*hud.U,screen.Y-34*hud.U)};
                InputCommand(click);
            }
            if(frame==1){
                Switch(2,true);Button(734);
                Expect(Armed&&zoom>4&&ToScreen(CustomsMark(0)).DistanceTo(screen/2)<screen.Y*.3f,"Customs shortcut button");
                firstPoint=Probe(0);otherFace=Probe(1);roofPoint=Probe(2);
                CustomsShot(0);
                Expect(sites[CustomsId].Model.Mesh==sites[CustomsId].Undamaged&&port.Walls.Count==0,"original wall until contact");
                Hotkey(Key.V);Button(810);
                Expect(selected==104&&ToScreen(StrikeMark(0)).DistanceTo(screen/2)<screen.Y*.3f,"tower button keeps second warship");
                TowerShot(0);
                Expect(port.Rounds.Count==2,"two simultaneous missiles for distinct structures");
            }
            if(frame==104){
                Expect(port.Rounds.Count==0&&port.Walls.Count==2&&port.Damage.Count==0,"both struck without collapse");
                var wall=port.Walls[CustomsId];
                firstAmount=wall.Intact;
                Expect(wall.HitCount==1&&TestTower.HitCount==1&&wall.Mesh!=TestTower.Mesh,"independent meshes and hits");
                Expect(sites[CustomsId].Model.Mesh==wall.Mesh&&sites[TowerId].Model.Mesh==TestTower.Mesh,"both replacement meshes visible");
                Expect(wall.InteriorFaces>1000&&wall.Batches.Count==0&&wall.Surface.All(p=>p.IsFinite()),"finite and complete cut");
                var scar=port.Breaches.Single(s=>s.Shot.Id==CustomsId);
                Expect(scar.Hit.DistanceTo(firstPoint)<.01f&&scar.Chips.Count is >12 and <=128,"contact and sampled masonry fragments");
                Expect(firstAmount is >.80f and <1&&Rate(CustomsId)==firstAmount*.63f,"localized loss of production");
                through=Probe(0);
                GD.Print($"Customs pick depth increased by {through.DistanceTo(firstPoint):0.00}");
                Expect(through.Z<firstPoint.Z&&firstPoint.DistanceTo(through)>3,"first shot opened portico");
                Expect(Probe(1).DistanceTo(otherFace)<.08f&&Probe(2).DistanceTo(roofPoint)<.08f,"side wall and roof untouched");
                port.Clock+=15;DrawScene();
                var pile=blocks.Node.Multimesh;
                Expect(pile.VisibleInstanceCount>12,"settled masonry still visible");
                Expect(Enumerable.Range(0,pile.VisibleInstanceCount).All(i=>pile.GetInstanceTransform(i).Origin.Y>0),"settled blocks above pavement");
                Switch(0);Expect(port.Walls.Count==0&&sites[CustomsId].Model.Visible,"isolated medieval Customs house");
            }
            if(frame==107){
                Switch(2);Hotkey(Key.Q);
                var tower=TestTower;
                Expect(port.Walls.Count==2&&Probe(0).DistanceTo(through)<.04f,"holes persist after returning");
                CustomsShot(0);
                Expect(port.Rounds.Single().Hit.DistanceTo(through)<.04f,"repeat shot targets exposed interior");
                Settle();
                Expect(port.Walls[CustomsId].Intact<firstAmount&&port.Walls[CustomsId].HitCount==2,"repeat damage accumulates");
                CustomsShot(1);Settle();
                Expect(Probe(1).DistanceTo(otherFace)>2&&Probe(2).DistanceTo(roofPoint)<.08f,"independent side opening");
                CustomsShot(2);Settle();
                Expect(Probe(2).DistanceTo(roofPoint)>1&&port.Breaches[^1].Chips.Any(c=>c.Material==20),"copper cut and debris");
                Expect(TestTower==tower&&TestTower.HitCount==1&&sites.Values.All(s=>s.Model.Visible),"tower and neighbors unchanged");
                Button(865);
                Expect(port.Walls.Count==0&&port.Breaches.Count==0&&Rate(CustomsId)==.63f&&Rate(TowerId)==.63f,"restore button repairs both");
                Expect(Probe(0).DistanceTo(firstPoint)<.02f,"original surface restored");
                CustomsShot(3);Hotkey(Key.V);Hotkey(Key.Z);TowerShot(1);
                Switch(1);Switch(2);Settle();
                Expect(port.Walls.Count==2&&port.Walls.Values.All(w=>w.HitCount==1),"two in-flight orders survive switching cities");
                Hotkey(Key.L);Hotkey(Key.Q);CustomsShot(4);Settle();
                float tallest=port.Walls[CustomsId].Surface.Max(v=>v.Y);
                GD.Print($"Highest remaining point after cupola hit {tallest:0.0}");
                Expect(tallest<70&&tallest>54,"cupola loses its unsupported top");
                Expect(Probe(0).DistanceTo(firstPoint)<.04f,"cupola damage leaves portico");
                Hotkey(Key.L);CustomsShot(5);Settle();
                Expect(!port.Walls[CustomsId].Surface.Select(Plans[CustomsId].LocalPoint).Any(p=>p.Z>41.1f&&p.X>33&&p.Y>28),"no floating flag after pole breaks");
                Hotkey(Key.L);Hotkey(Key.Q);CustomsShot(0);Hotkey(Key.L);
                Expect(port.Walls.Count==0&&port.Rounds.Count==0&&sites[CustomsId].Rebuild==null,"cancel pending cut");
            }
            if(frame==110){
                Expect(port.Walls.Count==0&&blocks.Node.Multimesh.VisibleInstanceCount==0,"cancelled shot leaves no rubble");
                GD.Print($"ALL {checks} CUSTOMS CHECKS PASSED");app.FinishGame();
            }
        }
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
                Expect(port.Breaches.Count==0&&TestTower==null,"intact before impact");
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
                Expect(TestTower.InteriorFaces>100&&TestTower.Batches.Count==0,"exposed structure committed");
                firstAmount=TestTower.Intact;
                Expect(firstAmount>.65f&&firstAmount<1,"most of the shell remains");
                through=Probe(0);GD.Print($"Pick depth increased by {through.DistanceTo(firstPoint):0.00}");
                Expect(through.DistanceTo(firstPoint)>2&&through.Z<firstPoint.Z,"new picking surface behind original facade");
                Expect(Probe(1).DistanceTo(otherFace)<.08f&&Probe(2).DistanceTo(roofPoint)<.08f,"untouched wall and roof");
                port.Clock+=24;AdvanceRounds();
                Expect(s.Model.Mesh==TestTower.Mesh&&TestTower.Intact==firstAmount,"stable after effects fade");
                Switch(0);
                Expect(port.Breaches.Count==0&&TestTower==null,"separate medieval state");
            }
            if(frame==127){
                Switch(2);Hotkey(Key.Z);
                Expect(Probe(0).DistanceTo(through)<.02f,"same hole after switching port");
                TowerShot(0);
                Expect(port.Rounds[0].Hit.DistanceTo(through)<.01f,"second missile targets interior");
                Resolve();
                Expect(TestTower.Intact<firstAmount&&port.Breaches.Count==2,"repeat strike widens damage");
                Expect(Probe(2).DistanceTo(roofPoint)<.08f,"roof retained after second hit");
                TowerShot(1);Resolve();
                Expect(port.Breaches.Count==3&&Probe(1).DistanceTo(otherFace)>1,"separate breach across corner");
                TowerShot(2);Resolve();
                Expect(port.Breaches.Count==4&&Probe(2).DistanceTo(roofPoint)>1,"roof can be opened independently");
                Expect(sites.Values.All(x=>x.Model.Visible)&&port.Damage.Count==0,"neighbors and tower still standing");
                Hotkey(Key.L);
                Expect(Probe(0).DistanceTo(firstPoint)<.02f&&TestTower==null&&Rate(3)==.63f,"reset restores original mesh and production");
                TowerShot(3);Hotkey(Key.L);AdvanceRounds();
                Expect(port.Rounds.Count==0&&TestTower==null&&sites[3].Rebuild==null,"cancel queued cut");
                TowerShot(3);Switch(1);Switch(2);Resolve();
                Expect(port.Breaches.Count==1&&TestTower.Intact>.7f,"corner hit survives switching midflight");
                Hotkey(Key.R);
                Expect(TestTower==null&&port.Breaches.Count==0,"port reset");
            }
            if(frame>=129){GD.Print($"ALL {checks} BREACH CHECKS PASSED");app.FinishGame();}
        }
    }
}
