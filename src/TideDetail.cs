using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        // Orthographic depth test in pixel coordinates. No Godot resources
        // are touched here. The same worker that cuts the wall runs this.
        sealed class DepthGrid
        {
            public readonly int Width,Height;
            public readonly float[] Depth;
            readonly int[] owner;
            public DepthGrid(int w,int h,bool trackFaces=false){
                Width=w;Height=h;
                Depth=new float[w*h];Array.Fill(Depth,float.NegativeInfinity);
                if(trackFaces){owner=new int[w*h];Array.Fill(owner,-1);}
            }
            public void Draw(Vector3 a,Vector3 b,Vector3 c,int face=-1){
                int l=Math.Max(0,(int)Ceiling(Min(a.X,Min(b.X,c.X))));
                int t=Math.Max(0,(int)Ceiling(Min(a.Y,Min(b.Y,c.Y))));
                int r=Math.Min(Width-1,(int)Floor(Max(a.X,Max(b.X,c.X))));
                int end=Math.Min(Height-1,(int)Floor(Max(a.Y,Max(b.Y,c.Y))));
                var e=b-a;var f=c-a;
                float d=e.X*f.Y-e.Y*f.X;
                if(l>r||t>end||Abs(d)<1e-6f)return;
                float du=f.Y/d,dv=-e.Y/d;
                for(int y=t;y<=end;y++){
                    float u=(l-a.X)*du-(y-a.Y)*f.X/d;
                    float v=(l-a.X)*dv+(y-a.Y)*e.X/d;
                    int index=y*Width+l;
                    for(int x=l;x<=r;x++,u+=du,v+=dv,index++){
                        if(u<-.00002f||v<-.00002f||u+v>1.00002f)continue;
                        float z=a.Z+u*e.Z+v*f.Z;
                        if(z<=Depth[index])continue;
                        Depth[index]=z;
                        if(owner!=null)owner[index]=face;
                    }
                }
            }
            public void Collect(bool[] keep){
                foreach(int id in owner)if(id>=0)keep[id]=true;
            }
        }

        // Both cameras are fixed, including the mirrored sea view. Keep a
        // union of visible faces at sub-pixel spacing, independent of pan.
        static void Reduce(Remnant wall){
            var p=wall.Surface;
            if(p.Count==0)return;
            var visible=new bool[p.Count/3];
            void Mark(float density,float vertical){
                Vector3 Project(Vector3 v)=>new(v.X*density,(v.Z*S-vertical*v.Y*Cos(Tilt))*density,v.Z);
                Vector3 min=Project(p[0]),max=min;
                foreach(var q in p){var v=Project(q);min=min.Min(v);max=max.Max(v);}
                var span=(max-min).Ceil();
                var grid=new DepthGrid((int)span.X+3,(int)span.Y+3,true);
                var origin=new Vector3(Floor(min.X),Floor(min.Y),0);
                for(int i=0;i<p.Count;i+=3)
                    grid.Draw(Project(p[i])-origin,Project(p[i+1])-origin,Project(p[i+2])-origin,i/3);
                grid.Collect(visible);
            }
            Mark(3.5f,1);Mark(1.35f,-1);
            var reduced=new WallBatch();
            int index=0;
            foreach(var source in wall.Batches){
                for(int i=0;i<source.P.Count;i+=3,index++){
                    if(!visible[index])continue;
                    for(int j=i;j<i+3;j++)
                        reduced.Add(source.P[j],source.N[j],source.Uv[j],source.Tint[j],source.Soot[j].X);
                }
            }
            if(reduced.P.Count==0)return;
            wall.Coarse=reduced;
            wall.CoarseFaces=reduced.P.Count/3;
        }
        bool fullRuins;
        void DrawRuins(){
            float pixels=Scale;
            foreach(var (id,wall) in port.Walls){
                // Keep the original for inspection, close shots and picking.
                // Separate enter and exit thresholds avoid zoom flicker.
                bool small=!fullRuins&&!inspect&&wall.Far!=null&&pixels<(wall.Distant?2.35f:1.85f);
                if(small==wall.Distant)continue;
                wall.Distant=small;
                sites[id].Model.Mesh=wall.Display;
            }
        }
    }
}
