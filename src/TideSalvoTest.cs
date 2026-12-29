using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace Farwater;
internal partial class Battle
{
    internal partial class Tide
    {
        Vector2 Sight(int id){
            var s=sites[id];
            var mid=Chart(s.Center);
            if(id==3&&age==2)mid+=new Vector2(20,17);
            if(Aim(mid,out _)==s)return mid;
            for(int i=0;i<s.Indices.Length;i+=9){
                Vector3 Point(int k)=>s.Points[s.Indices[i+k]];
                var at=Chart((Point(0)+Point(1)+Point(2))/3);
                if(Aim(at,out _)==s)return at;
            }
            throw new InvalidOperationException($"Hidden site {id} {s.Name}");
        }
        void PointClick(Vector2 map,bool right=false){
            using var ev=new InputEventMouseButton{ButtonIndex=right?MouseButton.Right:MouseButton.Left,
                Pressed=true,Position=ToScreen(map)};
            InputCommand(ev);
        }
        float impact;
        void SalvoFilm(bool film){
            void Look(Vector2 view,float magnify){
                focus=view;zoom=goal=magnify;tracking=0;
            }
            void Shot(int id){
                selected=100;
                PointClick(Sight(id),true);
                var r=port.Rounds[^1];
                impact=r.Born+r.Duration;
                GD.Print($"Shot {id} {r.Hit}, impact {impact}");
            }
            if(frame==1){
                Switch(2);ResetView();
                PointClick(Chart(District(port.Fleet[0].Pos,14)));
                mouse=ToScreen(Sight(3));
            }
            if(!film&&frame==5)Capture("orders");
            if(frame==6){
                hidden=true;Shot(3);
                Look(Chart(District(port.Fleet[0].Pos))+new Vector2(0,-49),3.78f);
            }
            if(!film&&frame==20)Capture("launch");
            if(frame==29)ResetView();
            if(!film&&frame==48)Capture("cruise");
            float t=port.Clock-impact;
            if(frame>30&&frame<220){
                if(t>-.86f)Look(Chart(sites[3].Center)+new Vector2(0,-21),3.58f);
                if(!film){
                    if(t>=.24f&&t<.2733f)Capture("impact");
                    if(t>=.56f&&t<.5933f)Capture("breach");
                    if(t>=.86f&&t<.8933f)Capture("fracture");
                    if(t>=1.59f&&t<1.6233f)Capture("collapse");
                    if(t>=2.45f&&t<2.4833f)Capture("dust");
                    if(frame==219)Capture("residue");
                }
            }
            if(frame==220){ResetView();Shot(4);}
            if(frame==267)Look(Chart(sites[4].Center)+new Vector2(0,-3),3.24f);
            if(frame==318&&!film)Capture("foundry");
            if(frame==332&&!film)Capture("industrial");
            if(frame==345){ResetView();Shot(0);}
            if(frame==394)Look(Chart(sites[0].Center),2.27f);
            if(frame==450&&!film)Capture("civic");
            if(frame==530){
                if(!film)Capture("aftermath");
                ResetView();
            }
            if(frame==531&&!film){hidden=false;Hotkey(Key.V);}
            if(frame==538&&!film)Capture("port");
            if(frame>=560)app.FinishGame();
        }
        int targetIndex,testPort;
        void SalvoTest(){
            void Test(bool pass,string name){
                if(!pass)throw new InvalidOperationException($"Naval test {frame}: {name}");
                GD.Print("PASS "+name);assertions++;
            }
            void Step(float secs){
                for(int i=0;i<(int)MathF.Ceiling(secs*30);i++)Tick(1/30f);
            }
            if(frame==1){Switch(2,true);return;}
            if(frame==3){
                Test(sites.Count==28+plots.Length,"all modern targets");
                Test(parts[100].Node.Mesh.GetSurfaceCount()==2,"battleship turrets and launcher");
                var start=port.Fleet[0];
                PointClick(Chart(District(start.Pos,17)));
                Test(Armed&&selected==100,"pick battleship");
                PointClick(Chart(District(new(199,619))),true);
                Test(start.Manual&&!start.Hold,"water sets course");
                var original=start.Pos;
                Step(.5f);
                var mark=Sight(3);
                PointClick(mark,true);
                Test(port.Rounds.Count==1&&start.Pos!=original&&!start.Hold,"moving launch");
                var r=port.Rounds[0];
                Test(Chart(r.Hit).DistanceTo(mark)<.01f&&RoundAt(r,1).DistanceTo(r.Hit)<.01f,"exact 3D surface impact");
                Test(RoundAt(r,.5f).Y>150&&RoundAt(r,0)==r.Start,"cruise and launch");
                PointClick(Sight(4),true);
                Test(port.Rounds.Count==1,"per-ship reload");
                Hotkey(Key.V);
                Test(Armed&&selected==104,"second battleship");
                PointClick(mark,true);
                Test(port.Rounds.Count==1,"no duplicate shots");
                PointClick(Sight(4),true);
                Test(port.Rounds.Count==2,"independent launchers");
                Hotkey(Key.X);
                Test(SelectedShip.Hold,"stop selected ship");
                Hotkey(Key.Space);savedClock=port.Clock;
            }
            if(frame==6){
                Test(savedClock==port.Clock,"pause in flight");
                Hotkey(Key.Space);
                Test(port.Damage.Count==0,"no damage before impact");
                Step(4);DrawScene();
                Test(port.Damage.Count==1&&port.Breaches.Count==1&&sites[4].Chunks>90,"hit two structures");
                Test(sites[3].Model.Visible&&sites[4].Debris.Visible&&sites[4].Split!=null,"only foundry collapses");
                Test(port.Walls[TowerId].Batches.Count==0&&port.Walls[TowerId].Mesh.GetSurfaceCount()>1,"staged tower upload complete");
                Test(sites[0].Model.Visible&&Rate(0)>0&&Rate(3)>0&&Rate(3)<.63f&&Rate(4)==0,"economic damage isolated");
                Step(4);
                Test(sites[4].Split==null&&sites[4].Debris.Mesh!=null&&released.Any(x=>x>0),"settled wreck and cleared shade");
                Switch(0);
            }
            if(frame==8){
                Test(port.Damage.Count==0,"city isolation");
                Switch(2);Step(.1f);
                Test(port.Damage.Count==1&&sites[3].Model.Mesh==port.Walls[TowerId].Display&&sites[4].Debris!=null,"breach and wreck persist after switching");
                Hotkey(Key.L);
                Test(sites.Values.All(x=>x.Model.Visible&&x.Debris==null)&&Rate(3)>0,"restore city");
                selected=101;PointClick(Sight(3),true);
                Test(port.Rounds.Count==0,"civilian vessel cannot fire");
                selected=100;
                Aim(Sight(3),out var wall);
                var roof=Chart(sites[3].Center+Vector3.Up*63);
                var aimed=Aim(roof,out var roofHit);
                Test(aimed==sites[3]&&roofHit.Y>wall.Y+15&&roofHit.DistanceTo(wall)>40,"upper and lower hits differ");
                Hotkey(Key.L);TryFire(roof);
                Test(port.Rounds.Count==1,"launch before port change");
                Switch(1);Switch(2);Step(5);
                Test(port.Breaches.Count==1&&port.Breaches[0].Hit.DistanceTo(roofHit)<.05f,"in-flight order resumes");
                Hotkey(Key.R);
                Test(port.Damage.Count==0&&port.Rounds.Count==0,"reset removes damage");
            }
            if(frame<10)return;
            int stage=testPort,index=targetIndex;
            if(stage==3){
                GD.Print($"ALL {assertions} NAVAL CHECKS PASSED");app.FinishGame();return;
            }
            if(index==0){
                Switch(stage,true);
                Test(sites.Count==13+LoadParcels(age).Length,places[age]+" site count");
                selected=100;
                Test(sites.Keys.All(k=>Aim(Sight(k),out _)?.Id==k),"all targets pickable before damage");
            }
            if(index==1){
                Commission();
                Test(port.Fleet.Count==6,"destroyed shipyard cannot launch ships");
            }
            // Clear the shipyard first, then destroy the remaining sites one by one.
            var id=index==0?7:index==7?0:sites.Keys.ElementAt(index);
            var site=sites[id];
            var target=Sight(id);
            if(!TryFire(target))throw new InvalidOperationException("Launch failed "+id);
            if(port.Rounds.Count!=1)throw new InvalidOperationException("Invalid order "+id);
            var r1=port.Rounds[0];
            port.Clock=r1.Born+r1.Duration+.35f;AdvanceRounds();
            bool visible=site.Debris!=null&&!site.Model.Visible&&site.Chunks>0;
            port.Clock+=13;AdvanceRounds();
            bool correct=Localized(site)?site.Model.Visible&&port.Walls[id].Intact<1:visible&&site.Split==null&&site.Debris!=null&&site.Cleared;
            Test(correct&&port.Damage.Count+port.Breaches.Count==index+1,
                $"{places[age]} {id} {site.Name} ({site.Chunks})");
            if(++targetIndex==sites.Count){
                Test(sites.Values.All(x=>x.Model.Visible==Localized(x)),"all sites struck and partial structures retained");
                targetIndex=0;testPort++;
            }
        }
    }
}
