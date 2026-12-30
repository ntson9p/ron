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
        void SupportTrial(){
            bool view=args.Contains("--support-view"),movie=args.Contains("--support-film");
            var targets=new[]{(0,"caravan"),(1,"guild"),(2,"bond")};
            if(trialIndex>=targets.Length){GD.Print("ALL SUPPORT SCENES PASSED");app.FinishGame();return;}
            var (era,key)=targets[trialIndex];
            if(trialPhase==0){
                Switch(era,true);
                plotIndex=Array.FindIndex(plots,i=>Plans[i].Design.Key==key)-1;
                Hotkey(Key.Y);
                var id=trialId=plots[plotIndex];
                var f=Plans[id];
                hidden=true;
                mark=Chart(f.World(new(-f.X*.84f,7,f.Z+.8f)));
                if(Aim(mark,out var contact)?.Id!=id||contact.Y>14)throw new InvalidOperationException("Low strike obscured on "+key);
                GD.Print($"Low strike {key} at {f.LocalPoint(contact)}");
            }
            if(movie){
                if(trialPhase==21)PointClick(mark,true);
                if(key=="bond"&&trialPhase==123){
                    var f=Plans[trialId];
                    PointClick(Chart(f.World(new(-f.X,7,f.Z-16))),true);
                }
                if(++trialPhase==255){trialPhase=0;trialIndex++;}
                return;
            }
            var site=sites[trialId];
            if(trialPhase==4){
                if(view)Capture(key+"-before");
                PointClick(mark,true);FinishShot(.15f);
                if(key=="bond"){
                    var f=Plans[trialId];
                    if(port.Walls[trialId].Falling.Count!=0)throw new InvalidOperationException("Intact steel span should bridge first hit");
                    foreach(var point in new[]{new Vector3(-f.X,7,f.Z-16),new Vector3(-f.X+22,7,f.Z)}){
                        if(port.Walls[trialId].Falling.Count>0)break;
                        port.Clock+=14;
                        var spot=Chart(f.World(point));
                        if(Aim(spot,out _)?.Id!=trialId)throw new InvalidOperationException("Next support obscured");
                        PointClick(spot,true);FinishShot(.15f);
                    }
                }
                var wall=port.Walls[trialId];
                var failures=wall.Failures.Values.Sum(x=>x.Length);
                GD.Print($"Support {key} {failures} lost paths, {wall.Falling.Count} groups, {wall.Falling.Sum(c=>c.Count)} moving faces, {wall.Intact:P1} retained");
                if(wall.Falling.Count==0||wall.Intact<.45f||wall.Intact>=1||failures==0)
                    throw new InvalidOperationException("Expected a partial local failure on "+key);
            }
            if(trialPhase==8)port.Clock=port.Walls[trialId].StruckAt+.89f;
            if(trialPhase==11){
                var pieces=port.Walls[trialId].Falling;
                if(site.Loose.Count!=pieces.Count||!pieces.Any(p=>(p.Pose(.96f)*p.Hub).Y<p.Hub.Y-1))
                    throw new InvalidOperationException("No downward movement");
                if(view)Capture(key+"-fall");
                port.Clock+=14;
            }
            if(trialPhase==15){
                if(view)Capture(key+"-after");
                if(!On(Option.BreachLight)||sunDirty)throw new InvalidOperationException("Sun map pending");
                int open=0,terrain=0;
                for(int i=0;i<heightsRG.Length;i+=2){
                    if(heightsRG[i]<=heightsRG[i+1]+3)continue;
                    open++;
                    if(heightsRG[i+1]<2)terrain++;
                }
                GD.Print($"Sun {key} {open} deeper rays, {terrain} newly open to ground");
                if(open<12)throw new InvalidOperationException("Shadow unchanged");
                if(view){paused=true;Change((int)Option.BreachLight);}
            }
            if(trialPhase==19){
                if(view){
                    Capture(key+"-baked");
                    Change((int)Option.BreachLight);
                    paused=false;
                }
                if(site.Loose.Count!=0||port.Walls[trialId].Falling.Count!=0)throw new InvalidOperationException("Live motion after settling");
                var remain=port.Walls[trialId];int saved=age;
                if(!view){
                    Switch((age+1)%3);Switch(saved);
                    if(port.Walls[trialId]!=remain||sites[trialId].Loose.Count!=0)throw new InvalidOperationException("Collapse replay");
                }
                Hotkey(Key.L);
                UpdateSun();
                if(stone.GetShaderParameter("live_sun").AsBool())throw new InvalidOperationException("Lighting after repair");
                if(port.Walls.Count!=0||sites[trialId].Model.Mesh!=sites[trialId].Undamaged)throw new InvalidOperationException("Repair");
                trialIndex++;trialPhase=0;return;
            }
            trialPhase++;
        }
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
                Switch(1,!capital);hidden=true;selected=100;
                if(args.Contains("--legacy-street"))plots=plots.Where(id=>Plans[id].Wings==null).ToArray();
                if(args.Contains("--profile-city"))ProfileCity("intact");
            }
            if(frame<=plots.Length){
                if(!args.Contains("--peace")){
                    int id=plots[frame-1];
                    TryFire(PlotMark(id));
                    if(port.Rounds.Single().Id!=id)throw new InvalidOperationException("Street miss");
                }
                port.Clock+=18;AdvanceRounds();
            }
            if(frame==Warmup-1){
                if(port.Walls.Count!=(args.Contains("--peace")?0:plots.Length))
                    throw new InvalidOperationException("Incomplete street test");
                int drawn=port.Walls.Values.Sum(w=>w.Distant?w.CoarseFaces:w.DetailFaces);
                GD.Print($"Close meshes resident {port.Walls.Values.Count(w=>w.Mesh!=null)} / {port.Walls.Count}.");
                GD.Print($"Visible city, {port.Walls.Count} hits, drawing {drawn} of {port.Walls.Values.Sum(w=>w.Surface.Count/3)} triangles on damaged buildings.");
                if(args.Contains("--snapshot"))Capture("street");
            }
            if(frame==Warmup-8&&args.Contains("--profile-city"))ProfileCity("settled");
        }
        int Warmup=>capital&&args.Contains("--street")?Math.Max(60,plots.Length+32):60;
        static long Memory(RenderingServer.RenderingInfo key)=>(long)RenderingServer.GetRenderingInfo(key);
        long startingAllocation;
        void ProfileCity(string label){
            // Diagnostic release builds only. Never force a collection during play
            // or include it in the measured frame intervals.
            long live=GC.GetTotalMemory(true);
            long allocations=GC.GetTotalAllocatedBytes(true);
            if(label=="intact")startingAllocation=allocations;
            using var proc=System.Diagnostics.Process.GetCurrentProcess();
            long buffers=Memory(RenderingServer.RenderingInfo.BufferMemUsed);
            long textures=Memory(RenderingServer.RenderingInfo.TextureMemUsed);
            long draws=Memory(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
            GD.Print($"Profile {label} lots={plots.Length} managed={live} allocated={allocations-startingAllocation} buffers={buffers} textures={textures} draws={draws} private={proc.PrivateMemorySize64} resident={proc.WorkingSet64} peak={proc.PeakWorkingSet64}");
        }
        void CheckPatterns(){
            void Require(bool ok,string info){
                if(!ok)throw new InvalidOperationException($"Pattern check {frame} {age}/{trialId} {info}");
            }
            if(frame==1)Switch(0,true);
            if(trialIndex==plots.Length){
                Require(plots.Length>0&&port.Walls.Count==plots.Length&&port.Damage.Count==0,"unique surviving meshes");
                Require(port.Walls.Values.Select(x=>x.Far).Distinct().Count()==plots.Length,"mesh sharing");
                int portId=age;
                var keys=port.Walls.ToDictionary(x=>x.Key,x=>x.Value.Far);
                Switch((age+1)%3);Switch(portId);
                Require(keys.All(p=>port.Walls[p.Key].Far==p.Value&&sites[p.Key].Model.Mesh==port.Walls[p.Key].Display),"restore after switching ports");
                if(!fullRuins){
                    Require(port.Walls.Values.All(w=>w.Distant&&w.CoarseFaces>0&&w.CoarseFaces<w.Surface.Count/3),"overview geometry");
                    int compact=port.Walls.Values.Sum(w=>w.CoarseFaces),total=port.Walls.Values.Sum(w=>w.Surface.Count/3);
                    Require(compact<total*.6f,"overview reduction");
                    GD.Print($"Overview {compact} / {total} faces");
                    zoom=goal=5;DrawRuins();
                    if(!StreamDetails)Require(keys.All(p=>sites[p.Key].Model.Mesh==port.Walls[p.Key].Mesh),"close-up geometry");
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
