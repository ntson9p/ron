using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        // The original combat sequence is local to each pilot. Transit and holding can
        // take any amount of time without advancing the other fighter's landing state.
        enum Leg {Mission,Climb,GoAround,Hold,Final}
        const float Rejoin=5.58f,Approach=27.8f;
        partial class Jet
        {
            public Leg Phase;
            public float Age,Epoch,InitialSize,InitialGear,End;
            public int Aborts,Landings,Departures;
            public bool Special=>Phase!=Leg.Mission;
            public Keyframe[] Track;
            public Vector3 OrbitStart,Direction;
            public Basis InitialRotation;
        }
        Vector3 Relocate(Vector3 p)=>deckOrigin+deckBasis*(HomeAxes.Inverse()*(p-HomePort));
        float PhaseTime(Jet j)=>Mathf.PosMod(air.Time+20*j.Type-j.Epoch,CycleTime);
        Jet Other(Jet j)=>air.Jets[1-j.Type];
        void ResetFlights(){
            foreach(var j in air.Jets){
                j.Phase=Leg.Mission;j.Age=j.Epoch=0;j.Aborts=j.Landings=j.Departures=0;
                j.Time=20*j.Type;
            }
        }
        string PhaseName(Jet j)=>j.Phase switch{
            Leg.GoAround=>"Go-around",Leg.Hold=>"Holding high",Leg.Final=>"Retrying approach",
            Leg.Climb=>"Climbing out",_=>"Patrol"
        };
        string ApproachStatus{
            get{
                for(int i=0;i<2;i++){
                    var j=air.Jets[i];
                    if(j.Phase is Leg.GoAround or Leg.Final or Leg.Hold)
                        return parts[21+i].Name+"    /    "+PhaseName(j);
                    if(!j.Special&&j.Time>=Approach&&j.Time<Touchdown)return parts[21+i].Name+"    /    Landing";
                }
                return "Right-click deep water to set course";
            }
        }
        int LeadJet(){
            for(int i=0;i<2;i++)if(air.Jets[i].Phase is Leg.GoAround or Leg.Final)return i;
            return PhaseTime(air.Jets[0])<PhaseTime(air.Jets[1])?0:1;
        }
        static float GearAmount(Jet j,float t)=>j.Enemy?0:j.Phase switch{
            Leg.Climb=>1-Ease(.32f,1.43f,j.Age),
            Leg.GoAround=>j.InitialGear*(1-Ease(.26f,1.38f,j.Age)),
            Leg.Hold=>0,Leg.Final=>Ease(j.End-4.36f,j.End-2.04f,j.Age),
            _=>1-Ease(3.77f,4.88f,t)+Ease(32.42f,33.84f,t)
        };
        float Power(Jet j)=>j.Phase switch{
            Leg.GoAround=>.94f*Ease(0,.38f,j.Age),
            Leg.Climb=>1-.83f*Ease(j.End-1.3f,j.End,j.Age),
            Leg.Hold=>.16f,_=>0
        };
        Vector3 Orbit(Jet j,float t){
            float r=j.Type==0?283:344;
            var a=j.Direction;
            var right=new Vector3(-a.Z,0,a.X);
            float theta=t*158/r;
            return j.OrbitStart+r*(a*Sin(theta)+right*(1-Cos(theta)));
        }
        Vector3 Sample(Jet j,float age)=>j.Phase==Leg.Hold?Orbit(j,age):PathAt(j.Track,age);
        Transform3D JetPose(Jet j,float t,float delta){
            if(j.Enemy)return Flight(t+delta,true);
            if(!j.Special){
                float moment=t+delta;
                var pose=Flight(moment,false);
                if(moment<Touchdown&&moment>3.45f)return pose;
                return new(deckBasis*HomeAxes.Inverse()*pose.Basis,Relocate(pose.Origin));
            }
            float a=Max(0,j.Age+delta);
            var p=Sample(j,a);
            var v=Sample(j,a+.035f)-Sample(j,a-.035f);
            var d=Sample(j,a+.18f)+Sample(j,a-.18f)-2*p;
            float bank=Math.Clamp(Atan((v.X*d.Z-v.Z*d.X)*.37f/Max(.1f,v.Length())),-1.03f,1.03f);
            float scale=Mathf.Lerp(j.InitialSize,3.53f,Ease(0,2.36f,a));
            float pitch=.033f;
            if(j.Phase==Leg.Final){
                float flare=Ease(j.End-3.62f,j.End,a);
                bank*=1-flare;pitch+=.226f*flare;
                scale=3.53f-1.53f*flare;
            }
            var b=Align(v,pitch,bank);
            if(a<.57f)b=j.InitialRotation.Slerp(b,Ease(0,.57f,a));
            return new(b.Scaled(Vector3.One*scale),p);
        }
        void BeginLeg(Jet j,Leg phase,Transform3D source,params Keyframe[] points){
            j.InitialSize=source.Basis.X.Length();
            j.InitialRotation=source.Basis.Orthonormalized();
            j.Track=points;j.Phase=phase;j.Age=0;j.End=points.Length>0?points[^1].T:0;
        }
        static Vector3 Horizontal(Transform3D pose){
            var x=pose.Basis.X;
            return new Vector3(x.X,0,x.Z).Normalized();
        }
        // Connect arbitrary headings with two tangent arcs and a straight leg. A single cubic
        // can double back through its own tangent when the carrier has reversed course.
        static float Transit(List<Keyframe> track,Vector3 destination,Vector3 arrival){
            const float radius=196,speed=174;
            var start=track[^1];
            Vector2 XZ(Vector3 v)=>new(v.X,v.Z);
            Vector2 Left(Vector2 v)=>new(-v.Y,v.X);
            Vector3 XYZ(Vector2 p,float h)=>new(p.X,h,p.Y);
            Vector2 p=XZ(start.P),d=XZ(start.V).Normalized(),last=XZ(arrival).Normalized();
            float length=float.MaxValue,first=0,second=0,straight=0;
            for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2){
                var centers=XZ(destination)-p+radius*(b*Left(last)-a*Left(d));
                float cross=(b-a)*radius,span=centers.Length();
                if(span<=Abs(cross)+.01f)continue;
                float bearing=centers.Angle()-Asin(cross/span);
                float k=Mathf.PosMod(a*(bearing-d.Angle()),Tau);
                float m=Mathf.PosMod(b*(last.Angle()-bearing),Tau);
                float middle=Sqrt(span*span-cross*cross);
                float total=(k+m)*radius+middle;
                if(total>=length)continue;
                length=total;first=k*a;second=m*b;straight=middle;
            }
            if(length==float.MaxValue||length<20){
                track.Add(new(start.T+1,destination,arrival));return start.T+1;
            }
            float flown=0;
            void PutKey(float distance){
                flown+=distance;
                if(length-flown<9||start.T+flown/speed-track[^1].T<.055f)return;
                float u=flown/length;
                float h=Mathf.Lerp(start.P.Y,destination.Y,u*u*(3-2*u));
                track.Add(new(start.T+flown/speed,XYZ(p,h),XYZ(d*speed,(destination.Y-start.P.Y)*6*u*(1-u)*speed/length)));
            }
            void Arc(float angle){
                if(Abs(angle)<.00001f)return;
                int n=(int)Ceiling(Abs(angle)/.34f);
                for(int i=0;i<n;i++){
                    var next=d.Rotated(angle/n);
                    p+=radius*Sign(angle)*(Left(d)-Left(next));d=next;
                    PutKey(radius*Abs(angle)/n);
                }
            }
            Arc(first);p+=d*straight;PutKey(straight);Arc(second);
            float time=start.T+length/speed;
            track.Add(new(time,destination,arrival));return time;
        }
        void ClimbOut(Jet j){
            var current=JetPose(j,3.45f,0);
            var from=current.Origin;
            var forward=deckBasis.X;
            var aim=Route(Rejoin);
            var v=(Route(Rejoin+.05f)-Route(Rejoin-.05f))*10;
            var gate=aim-v.Normalized()*235+Vector3.Up*119;
            var rise=from+forward*304+Vector3.Up*139;
            var path=new List<Keyframe>{
                new(0,from,forward*(126+nav.Speed)+Vector3.Up*19),
                new(1.83f,rise,forward*162+Vector3.Up*53)};
            float end=Transit(path,gate,v.Normalized()*145-Vector3.Up*72);
            path.Add(new(end+1.66f,aim,v));
            BeginLeg(j,Leg.Climb,current,path.ToArray());
            j.Departures++;
        }
        void AbortLanding(Jet j){
            float t=PhaseTime(j);
            var current=JetPose(j,t,0);
            j.InitialGear=GearAmount(j,t);
            var direction=Horizontal(current);
            var from=current.Origin;
            float h=265+48*j.Type;
            j.Direction=direction;
            j.OrbitStart=new Vector3(from.X,h,from.Z)+direction*511;
            BeginLeg(j,Leg.GoAround,current,
                new(0,from,direction*142+Vector3.Up*6),
                new(1.5f,from+direction*213+Vector3.Up*(h-from.Y)*.45f,direction*158+Vector3.Up*(h-from.Y)*.51f),
                new(3.38f,j.OrbitStart,direction*158));
            j.Aborts++;
            if(!automated)Notice(parts[21+j.Type].Name+"   /   Wave-off. Climbing clear");
        }
        bool CanLand(Jet j){
            var other=Other(j);
            if(nav.Sailing||other.Phase==Leg.Final)return false;
            if(other.Special)return true;
            float t=PhaseTime(other);
            return t>4.1f&&t<Touchdown;
        }
        void ReturnToDeck(Jet j){
            var from=JetPose(j,PhaseTime(j),0);
            var inbound=deckBasis*new Vector3(151,-9,-20.8f);
            var wire=Deck(-139,2,43.6f);
            var gate=Deck(-798,92.75f,181);
            var outward=Horizontal(from);
            var escape=from.Origin+outward*217;
            escape.Y=Max(235,escape.Y);
            var pre=Deck(-1081,131,236);
            var path=new List<Keyframe>{
                new(0,from.Origin,outward*160),
                new(1.5f,escape,outward*153+Vector3.Up*15)};
            float s=Transit(path,pre,deckBasis*new Vector3(152,-23,-20.8f));
            path.AddRange([
                new(s+1.72f,gate,deckBasis*new Vector3(169,-33,-23)),
                new(s+4.32f,Deck(-393,37,69),deckBasis*new Vector3(151,-23,-20.8f)),
                new(s+6.02f,wire,inbound)]);
            BeginLeg(j,Leg.Final,from,path.ToArray());
        }
        void Resume(Jet j,float phase){
            j.Epoch=air.Time+20*j.Type-phase;j.Phase=Leg.Mission;j.Age=0;
        }
        void AdvanceFlights(float dt){
            for(int i=0;i<2;i++){
                var j=air.Jets[i];float t=PhaseTime(j);
                if(j.Special){
                    if(j.Phase==Leg.Final&&nav.Sailing){AbortLanding(j);continue;}
                    j.Age+=dt;
                    if(j.Phase==Leg.Hold){
                        if(CanLand(j))ReturnToDeck(j);
                    }else if(j.Age>=j.End){
                        if(j.Phase==Leg.Climb)Resume(j,Rejoin);
                        else if(j.Phase==Leg.Final){
                            Resume(j,Touchdown+.001f);j.Landings++;
                        }else if(CanLand(j))ReturnToDeck(j);
                        else BeginLeg(j,Leg.Hold,JetPose(j,t,0));
                    }
                    continue;
                }
                if(t>=3.45f&&t-dt<3.45f){
                    if(nav.Departed)ClimbOut(j);else j.Departures++;
                }else if(t>=Approach&&t<37.47f&&nav.Sailing){
                    AbortLanding(j);
                }else if(t>=Approach&&t<Touchdown&&nav.Departed){
                    if(CanLand(j))ReturnToDeck(j);else AbortLanding(j);
                }else if(t>=Touchdown&&t-dt<Touchdown)j.Landings++;
            }
        }
    }
}
