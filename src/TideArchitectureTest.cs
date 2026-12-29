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
        int trialId,trialPhase,trialIndex,trialCount;
        Vector2 mark;
        readonly List<(int Era,string Key)> samples=new();
        readonly HashSet<string> checkedPatterns=new();
        Vector2 WingMark(int id,FramePlan wing){
            foreach(float z in new[]{.1f,.55f,-.55f})
            foreach(float x in new[]{0f,-.55f,.55f}){
                var at=Chart(wing.World(new(wing.X*x,wing.Roof+wing.Design.Rise*.6f,wing.Z*z)));
                if(Aim(at,out var p)?.Id==id&&Plans[id].SectionAt(p).Origin==wing.Origin)return at;
            }
            throw new InvalidOperationException("Wing out of sight on "+sites[id].Name);
        }
        Vector2 PlotMark(int id,bool roof=false){
            var f=Plans[id];
            float h=roof?f.Roof+.44f*f.Design.Rise:f.Roof*.53f;
            foreach(float x in new[]{-.18f,.32f,-.49f,.02f,.62f}){
                var p=Chart(f.World(new Vector3(f.X*x,h,roof?f.Z*.32f:f.Z+.4f)));
                if(Aim(p,out _)==sites[id])return p;
            }
            return Sight(id);
        }
        void FinishShot(float seconds){
            var shot=port.Rounds.Single();
            port.Clock=shot.Born+shot.Duration+seconds;
            AdvanceRounds();
        }
        void StreetBenchmark(){
            if(frame==1){
                Switch(1,true);hidden=true;selected=100;
            }
            if(frame<=plots.Length){
                if(!args.Contains("--peace")){
                    int id=plots[frame-1];
                    TryFire(PlotMark(id));
                    if(port.Rounds.Single().Id!=id)throw new InvalidOperationException("Street miss");
                }
                port.Clock+=18;AdvanceRounds();
            }
            if(frame==59){
                if(port.Walls.Count!=(args.Contains("--peace")?0:plots.Length))
                    throw new InvalidOperationException("Incomplete street test");
                int drawn=port.Walls.Values.Sum(w=>w.Distant?w.CoarseFaces:w.Surface.Count/3);
                GD.Print($"Visible city, {port.Walls.Count} hits, drawing {drawn} of {port.Walls.Values.Sum(w=>w.Surface.Count/3)} triangles on damaged buildings.");
                if(args.Contains("--snapshot"))Capture("street");
            }
        }
        void CheckPatterns(){
            void Require(bool ok,string info){
                if(!ok)throw new InvalidOperationException($"Pattern check {frame} {age}/{trialId} {info}");
            }
            if(frame==1)Switch(0,true);
            if(trialIndex==plots.Length){
                Require(plots.Length>0&&port.Walls.Count==plots.Length&&port.Damage.Count==0,"unique surviving meshes");
                Require(port.Walls.Values.Select(x=>x.Mesh).Distinct().Count()==plots.Length,"mesh sharing");
                int portId=age;
                var keys=port.Walls.ToDictionary(x=>x.Key,x=>x.Value.Mesh);
                Switch((age+1)%3);Switch(portId);
                Require(keys.All(p=>port.Walls[p.Key].Mesh==p.Value&&sites[p.Key].Model.Mesh==port.Walls[p.Key].Display),"restore after switching ports");
                if(!fullRuins){
                    Require(port.Walls.Values.All(w=>w.Distant&&w.CoarseFaces>0&&w.CoarseFaces<w.Surface.Count/3),"overview geometry");
                    int compact=port.Walls.Values.Sum(w=>w.CoarseFaces),total=port.Walls.Values.Sum(w=>w.Surface.Count/3);
                    Require(compact<total*.6f,"overview reduction");
                    GD.Print($"Overview {compact} / {total} faces");
                    zoom=goal=5;DrawRuins();
                    Require(keys.All(p=>sites[p.Key].Model.Mesh==p.Value),"close-up geometry");
                }
                Hotkey(Key.L);
                Require(port.Breaches.Count==0&&plots.All(id=>sites[id].Undamaged==sites[id].Model.Mesh),"restore city");
                GD.Print($"PASS {places[age]} retained and restored {plots.Length} different meshes");
                if(portId==2){
                    GD.Print($"ALL {trialCount} PLACEMENTS AND {checkedPatterns.Count} PATTERNS PASSED");app.FinishGame();return;
                }
                Switch(portId+1,true);trialIndex=0;
            }
            Hotkey(Key.Y);trialId=plots[trialIndex++];
            var plan=Plans[trialId];var site=sites[trialId];
            Require(Armed&&plots[plotIndex]==trialId,"tour");
            var locals=site.Points.Select(plan.LocalPoint).ToArray();
            Require(locals.All(p=>p.IsFinite())&&locals.Min(v=>v.X)<=-plan.X&&locals.Max(v=>v.Z)>=plan.Z,"transform");
            mark=plan.Wings==null?PlotMark(trialId):WingMark(trialId,plan);
            var aim=Aim(mark,out var old);
            Require(aim==site&&ToScreen(mark).DistanceTo(screen/2)<screen.Y*.5f,"target");
            PointClick(mark,true);
            Require(port.Rounds.Single().Id==trialId&&port.Walls.Count==trialIndex-1,"ownership before contact");
            FinishShot(14);
            var rem=port.Walls[trialId];
            Require(site.Model.Visible&&site.Model.Mesh==rem.Mesh&&rem.Mesh!=site.Undamaged&&rem.InteriorFaces>0,"model swap");
            Require(rem.Surface.All(x=>x.IsFinite())&&rem.Intact is >.42f and <1&&rem.HitCount==1,"local geometry");
            var after=Aim(mark,out var now);
            Require(after!=site||old.Z-now.Z>.25f,"hole has depth");
            Require(port.Breaches[^1].Chips?.Count is >0 and <=128,"material fragments");
            if(checkedPatterns.Add(plan.Design.Key)){
                var other=plan.Wings==null?PlotMark(trialId,true):WingMark(trialId,plan.Wings[0]);
                PointClick(other,true);FinishShot(14);
                Require(port.Walls[trialId].HitCount==2&&port.Walls[trialId].Intact<rem.Intact,"second cut");
                if(plan.Wings!=null){
                    foreach(var wing in plan.Wings.Skip(1)){
                        float prev=port.Walls[trialId].Intact;
                        PointClick(WingMark(trialId,wing),true);FinishShot(14);
                        Require(port.Walls[trialId].Intact<prev,"new wing damage");
                    }
                    Require(port.Walls[trialId].HitCount==plan.Wings.Length+1,"wings share a site");
                }
            }
            trialCount++;
            GD.Print($"PASS {places[age]} plot {trialId} {plan.Design.Key} {rem.Intact:P1} retained");
        }

        void ShowPatterns(bool film){
            if(frame==1){
                if(film)samples.AddRange([(0,"caravan"),(1,"guild"),(2,"bond")]);
                else{
                    var seen=new HashSet<string>();
                    for(int e=0;e<3;e++){
                        Switch(e);
                        foreach(int id in plots){
                            if(args.Contains("--assemblies")&&Plans[id].Wings==null)continue;
                            var key=Plans[id].Design.Key;
                            if(seen.Add(key))samples.Add((e,key));
                        }
                    }
                }
            }
            if(trialIndex==samples.Count){app.FinishGame();return;}
            var shot=samples[trialIndex];
            string name=shot.Key;
            if(trialPhase==0){
                Switch(shot.Era);Hotkey(Key.L);
                var target=Array.FindIndex(plots,i=>Plans[i].Design.Key==name);
                if(target<0)throw new InvalidOperationException(name);
                plotIndex=target-1;Hotkey(Key.Y);
                trialId=plots[target];mark=PlotMark(trialId);mouse=ToScreen(mark);
                hidden=film||trialIndex>0;
            }
            if(film){
                if(trialPhase==22)PointClick(mark,true);
                if(trialPhase==223)PointClick(PlotMark(trialId,true),true);
                if(++trialPhase==479){trialPhase=0;trialIndex++;}
                return;
            }
            switch(trialPhase++){
                case 3:if(trialIndex==0)Capture("tour");hidden=true;break;
                case 6:Capture(name+"-before");PointClick(mark,true);break;
                case 10:FinishShot(.37f);break;
                case 13:if(args.Contains("--effects"))Capture(name+"-impact");port.Clock+=14;break;
                case 16:
                    Capture(name+"-wall");
                    PointClick(Plans[trialId].Wings is { } w?WingMark(trialId,w[0]):PlotMark(trialId,true),true);break;
                case 20:FinishShot(14);break;
                case 23:Capture(name+"-roof");trialPhase=0;trialIndex++;break;
            }
        }
    }
}
