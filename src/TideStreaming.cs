using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Farwater;
internal partial class Battle
{
    internal partial class Tide
    {
        // Keep the overview mesh, picking triangles, sunlight and exact impacts.
        // The high mesh can be reproduced from the immutable authored shell.
        // Never issue engine calls or mutate live damage on the worker.
        sealed record DetailJob(Site Site,Remnant Wall,Task<Queue<WallBatch>> Work);
        readonly List<DetailJob> detailJobs=new(2);
        bool fullRuins,pinDetails;
        bool StreamDetails=>plots.Length>48&&!fullRuins&&!pinDetails;
        static void ReleaseDetail(Remnant wall){
            if(wall.ReplayHits==null||wall.Far==null)return;
            wall.Distant=true;
            wall.Mesh?.Dispose();
            wall.Mesh=null;
        }
        void DrawRuins(){
            float pixels=Scale;
            // Start before the switch to high detail. Loading around the
            // edges absorbs slow pans. A second, wider band prevents churn.
            var half=screen/(2*pixels);
            var view=new Rect2(focus-half,half*2);
            var preload=view.Grow(45);
            var retain=view.Grow(110);
            bool approaching=pixels>=1.76f||pixels*goal/zoom>=2.35f;
            for(int i=detailJobs.Count-1;i>=0;i--){
                var (site,wall,work)=detailJobs[i];
                if(!work.IsCompleted)continue;
                var pieces=work.GetAwaiter().GetResult();
                detailJobs.RemoveAt(i);
                wall.Loading=false;
                // Repair, repeat impacts and changing districts can all
                // invalidate a completed job before it reaches the renderer.
                if(!approaching||!retain.Intersects(site.Bounds)||
                   sites.GetValueOrDefault(site.Id)!=site||port.Walls.GetValueOrDefault(site.Id)!=wall)continue;
                var mesh=new ArrayMesh();
                foreach(var piece in pieces)piece.Upload(mesh,stone);
                wall.Mesh=mesh;
                wall.ColdFrames=0;
                break; // At most one complete plot upload per frame.
            }
            Site next=null;
            float nearest=float.MaxValue;
            foreach(var (id,wall) in port.Walls){
                var site=sites[id];
                bool small=!fullRuins&&!inspect&&wall.Far!=null&&pixels<(wall.Distant?2.35f:1.85f);
                if(wall.ReplayHits!=null&&wall.Far!=null){
                    if(wall.Mesh==null){
                        if(approaching&&!wall.Loading&&detailJobs.Count<2&&preload.Intersects(site.Bounds)){
                            float d=focus.DistanceSquaredTo(site.Bounds.GetCenter());
                            if(d<nearest){next=site;nearest=d;}
                        }
                        continue;
                    }
                    if(!approaching||!retain.Intersects(site.Bounds)){
                        if(++wall.ColdFrames>=45){
                            if(!wall.Distant)site.Model.Mesh=wall.Far;
                            ReleaseDetail(wall);
                            continue;
                        }
                    }else wall.ColdFrames=0;
                }
                if(small==wall.Distant)continue;
                wall.Distant=small;
                site.Model.Mesh=wall.Display;
            }
            if(next!=null){
                var wall=port.Walls[next.Id];
                var plan=Plans[next.Id];
                wall.Loading=true;
                detailJobs.Add(new(next,wall,Task.Run(()=>
                    new WallCut(plan,wall.ReplayHits,null).Replay(next))));
            }
        }
    }
}
