using Godot;
using System;
using System.Linq;

namespace Farwater;
internal partial class Battle
{
    internal partial class Tide
    {
        int[] cacheTour;
        // Play the same tour with and without --pin-details to compare
        // captures on identical simulation ticks, independently of frame rate.
        void CacheChecks(){
            void Check(bool ok,string why){
                if(!ok)throw new InvalidOperationException($"Cache check {frame}: {why}");
            }
            if(frame==1){
                Check(capital&&plots.Length==192&&!fullRuins,"use --capital --cache-check");
                hidden=true;selected=100;
                trialId=plots.First(i=>Plans[i].Wings!=null);
                var closest=plots.OrderBy(i=>sites[i].Bounds.GetCenter().DistanceSquaredTo(sites[trialId].Bounds.GetCenter()));
                cacheTour=closest.Take(25).Append(100).Distinct().ToArray();
            }
            if(frame<=cacheTour.Length){
                int id=cacheTour[frame-1];
                TryFire(PlotMark(id));
                Check(port.Rounds.Single().Id==id,"aim");
                FinishShot(18);
                return;
            }
            void Zoom(){
                selected=100;
                focus=sites[trialId].Bounds.GetCenter();
                zoom=goal=4.5f;
            }
            void Close(string name){
                var rem=port.Walls[trialId];
                Check(rem.Mesh!=null&&!rem.Distant&&sites[trialId].Model.Mesh==rem.Mesh,"missing close detail");
                Check(rem.Mesh.GetSurfaceCount()>0&&rem.Batches.Count==0,"incomplete geometry");
                Check(port.Walls.All(p=>!sites[p.Key].Bounds.Intersects(new Rect2(focus-screen/(Scale*2),screen/Scale))||
                    p.Value.Mesh!=null&&!p.Value.Distant),"neighbor detail");
                Capture(name);
            }
            // Leave the ship HUD visible for several frames after the plot
            // with the same numeric ID has taken damage.
            if(frame==27)hidden=false;
            if(frame==32){
                hidden=true;
                Check(port.Walls.Count==cacheTour.Length,"impact count");
                Check(port.Walls.Values.All(w=>w.Distant&&(w.Mesh!=null)==pinDetails),"overview residency");
                Inspect();Check(sample.Mesh==parts[100].Node.Mesh,"vessel versus plot 100");Inspect();
                Zoom();
            }
            if(frame==76){
                Close("close");
                TryFire(WingMark(trialId,Plans[trialId].Wings[0]));FinishShot(18);
                Check(port.Walls[trialId].HitCount==2,"strike after zoom");
                mark=PlotMark(trialId,true);
                Check(Aim(mark,out _)==sites[trialId],"second hit picking");
                paused=true;
            }
            if(frame==82){Close("repeat");ResetView();}
            if(frame==136){
                Check(port.Walls.Values.All(w=>w.Distant&&(w.Mesh!=null)==pinDetails),"eviction");
                Check(Aim(mark,out _)==sites[trialId],"picking after eviction");
                Zoom();
            }
            if(frame==185){
                Close("reload");
                Switch(0);Check(port.Walls.Count==0,"city isolation");
                Switch(1);Zoom();
            }
            if(frame==229){
                Close("return");
                Check(port.Walls[trialId].HitCount==2,"damage persistence");
                ResetView();
            }
            if(frame==280)Zoom();
            if(frame==281){
                Check(pinDetails||detailJobs.Count>0,"pending job");
                RestoreCity();
            }
            if(frame==300){
                Check(port.Walls.Count==0&&detailJobs.Count==0&&plots.All(i=>sites[i].Model.Mesh==sites[i].Undamaged),"stale detail after repair");
                GD.Print("ALL DETAIL CACHE CHECKS PASSED");app.FinishGame();
            }
        }
    }
}
