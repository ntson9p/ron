using Godot;
using System;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;
internal partial class Battle
{
    internal partial class Tide
    {
        static float Hash01(int i){
            uint a=unchecked((uint)i*2654435761u);
            a^=a>>16;a=unchecked(a*2246822519u);a^=a>>13;
            return (a&0xffff)/65536f;
        }
        // The same deterministic trajectories are sampled after returning to
        // the port. Heavy pieces drop first. Glass and grit rapidly lose speed.
        void Eject(FramePlan plan,Vector3 at,Vector3 outward,float t,bool roof){
            var side=Vector3.Up.Cross(outward);
            for(int i=0;i<118;i++){
                int key=i*13+(int)at.Y;
                float u=Hash01(key),v=Hash01(key+1),w=Hash01(key+2);
                bool strip=i%13==0;
                bool grit=i%3==0;
                float delay=i<63?.075f*u:.16f+.89f*u;
                float a=t-delay;
                if(a<0)continue;
                float d=2*v-1;
                var start=at+side*(d*18)+Vector3.Up*(roof?0:14*(2*w-1));
                var push=outward*(6+v*15)+side*(Hash01(key+3)*2-1)*23;
                if(i<63)push*=grit?2.9f:1.66f;
                float rise=(i<63?16+u*44:5+v*7)+(roof?17:0);
                const float g=89;
                float Flight(float height)=>(rise+Sqrt(rise*rise+4*g*Max(0,start.Y-height)))/(2*g);
                float floor=.59f+1.17f*w;
                if(roof){
                    var q=plan.LocalPoint(start+push*Flight(plan.Roof));
                    if(Abs(q.X)<plan.X-1&&Abs(q.Z)<plan.Z-1)floor+=plan.Roof;
                }
                float stop=Flight(floor);
                float s=Min(a,stop);
                float rest=Max(0,a-stop);
                if(rest>.76f&&(grit||i<43))continue;
                float bounce=Min(.23f,rest);
                var p=start+push*(s+bounce*.43f)+Vector3.Up*(rise*s-g*s*s+g*bounce*(.23f-bounce));
                if(a>=stop)p.Y=floor+g*bounce*(.23f-bounce)-.38f;
                float radius=strip?1:grit?.34f+.53f*v:.69f+1.88f*w;
                var scale=strip?new Vector3(4+v*4,.44f,.59f):new Vector3(radius*1.41f,radius*.65f,radius);
                float spin=(s+bounce)*(strip?3.58f:5+u*7);
                var basis=Yaw(spin+v*6.28f)*new Basis(Vector3.Back,spin*(1-Ease(0,.27f,rest))+.36f*d);
                var tint=strip?C("b78450"):grit?C("83abb0"):i%2==0?C("b8a99a"):C("746d65");
                if(rest>.12f&&floor<5){
                    p.Y=Mathf.Lerp(p.Y,radius*(.41f+w*.16f),Ease(.12f,.33f,rest));
                    var pad=Yaw(spin+v*6.28f)*Basis.FromScale(new Vector3(scale.X*3.3f,1,radius*3.2f));
                    fallenShadow.Add(new(pad,new(p.X-.9f,.16f,p.Z+.3f)));
                }
                var fragments=strip||!grit&&i%4==1?slabs:splinters;
                fragments.Add(new(basis*Basis.FromScale(scale),p),tint);
                if(a<.45f&&i<63&&i%2==0)
                    Spark(p,p-push*.12f-Vector3.Up*(rise-2*g*s)*.096f,1.56f,pearl,1-a/.45f);
                if(i%7==0&&a>stop&&rest<.83f){
                    var dust=p+Vector3.Up*rest*7;
                    Puff(dust,5+rest*28,v+rest,i,0,rest,new(.69f,.59f,.48f,.56f*(1-rest/.83f)));
                }
            }
        }
        void DrawBreach(Scar hit,ref Vector4 flash){
            float t=port.Clock-hit.When;
            var plan=Plans[hit.Shot.Id].SectionAt(hit.Hit);
            var q=plan.LocalPoint(hit.Hit);
            var axis=plan.Out(q);
            bool roof=axis.Y>.5f;
            var outward=roof?Vector3.Back:plan.Axes*axis;
            var side=Vector3.Up.Cross(outward);
            if(plan.Masonry)EjectMasonry(plan,hit,t);
            else Eject(plan,hit.Hit,outward,t,roof);
            if(t>=12)return;
            if(t<.96f){
                if(age==2)Exhaust(hit.Shot,hit.Hit+Vector3.Up*10*t,hit.Shot.Duration,t);
                float w=1.27f*Exp(-7*t)+.43f*(1-Ease(.11f,.89f,t));
                if(w>flash.W)flash=new(hit.Hit.X,hit.Hit.Y,hit.Hit.Z,w);
            }
            float size=plan.Radius/TowerPlan.Radius;
            var root=hit.Hit+ScreenPlane.Z*4;
            if(t<.49f){
                Radiance(root,209*size,orange,Exp(-11*t));
                Radiance(root,75*size,pearl,Exp(-8*t));
            }
            for(int i=0;i<13;i++){
                float a=t-i*.011f;
                if(a<0||a>2.8f)continue;
                float u=Hash01(i+5);
                float r=(1-Exp(-8*a))*(12+8*u)*size;
                var p=root+outward*(r*.8f)+side*(r*Sin(i*2.4f))+Vector3.Up*(r*.58f*Cos(2.4f*i)+a*(24+u*17))-Vector3.Right*(12*a);
                float heat=(1.52f-.48f*u)*(1-Ease(.04f,.45f+.29f*u,a));
                Puff(p,(41+u*17)*Sqrt(size)*(1-Exp(-10*a))+a*14,i+a*.43f,i,heat,a,new(.39f,.327f,.28f,.86f*(1-Ease(.24f,2.8f,a))));
            }
            if(t<.21f)return;
            float fade=1-Ease(3.6f,11.8f,t);
            for(int i=0;i<5;i++){
                float u=Hash01(i);
                float lift=roof?0:plan.Lobby+Floor((q.Y-plan.Lobby)/plan.Pitch)*plan.Pitch-q.Y;
                var seat=hit.Hit+side*((i-2)*7)+Vector3.Up*(roof?0:Max(2-q.Y,lift+(i%2==0?0:plan.Pitch)));
                if(plan.Masonry)seat=hit.Hit+side*((i-2)*Min(4.9f,plan.Radius*.31f))+Vector3.Up*(roof?0:Max(2-q.Y,-11+3*(i%3)));
                if(roof)seat+=outward*((u-.5f)*(plan.Design==null?35:1.4f*plan.Radius));
                else seat+=outward*(i%2==0?-5:1);
                for(int j=0;j<5;j++){
                    float f=Mathf.PosMod(t*(1.38f+u*.46f)+j*.2f+.39f*i,1);
                    var p=seat+new Vector3(-4*f+Sin(7*t+i),f*(12+6*u),f*3);
                    Puff(p,(9+7*u)*(1-f*.6f),u*3+f,i+j,1.46f-f*.65f,f,new(.29f,.225f,.182f,fade*Sin(f*PI)));
                }
                Radiance(seat,27,orange,.36f*fade);
                if(i%2==1)continue;
                for(int j=0;j<7;j++){
                    float f=Mathf.PosMod(t*.31f+j/7f+u,1);
                    if(f>t*.31f)continue;
                    var wind=new Vector3(-39*f,79*f,15+5*Sin(4*f+i));
                    Puff(seat+wind,12+43*f,f+u,i+j,0,f,new(.265f,.23f,.21f,fade*(1-f)*.76f));
                }
            }
            if(!roof&&t<3.0f)for(int i=0;i<33;i++){
                float a=Mathf.PosMod(t+Hash01(i),1);
                var p=root+side*(28*(Hash01(i+5)-.5f))+outward*(a*7)+Vector3.Down*(77*a*a);
                if(p.Y>1)Spark(p,p+Vector3.Up*(.64f+a*3),1.28f,orange,1-t/3);
            }
        }
    }
}
