using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Harbor
    {
        readonly Battle app;
        public Harbor(Battle root){app=root;}
        enum Kind { Tank, Carrier, Rifle, Jet, Helicopter, Rider, Patrol, Launcher, Supply }
        sealed class Unit{
            public Kind K;
            public int ID,Side,Site=-1,Next;
            public Vector2 P,Home,Destination;
            public Vector3 Previous;
            public float OldHeading,OldGun,OldBank,OldPhase;
            public void SavePose(){
                Previous=Pos;OldHeading=Heading;OldGun=Gun;OldBank=Bank;OldPhase=Phase;
            }
            public Vector2[] Way=[];
            public float Health,MaxHp,Heading,Gun,Phase,Speed,Kick,Height,Bank,Reload,Scan,Delay,Death,Retask,Pitch;
            public bool Hold,Moving,Selected,Explicit;
            public Unit Target;
            public bool Flying=>K is Kind.Jet or Kind.Helicopter;
            public bool Alive=>Health>0;
            public bool Foot=>K is Kind.Rifle or Kind.Rider;
            public float Size=>K switch{Kind.Rifle=>13.7f,Kind.Rider=>12.2f,Kind.Jet=>9.63f,Kind.Helicopter=>11.9f,
                Kind.Patrol=>11,Kind.Launcher=>10.94f,Kind.Supply=>8.9f,Kind.Carrier=>10.7f,_=>12.31f};
            public float Radius=>K switch{Kind.Rifle=>6,Kind.Rider=>10,Kind.Supply=>16,_=>20};
            public Vector3 Pos=>Point(P,Height);
            public Vector3 Aim=>Pos+Vector3.Up*(K switch{Kind.Rifle=>12,Kind.Rider=>17,Kind.Patrol=>11,Kind.Helicopter or Kind.Jet=>1,_=>13});
        }
        sealed class Round{
            public Vector3 A,B;
            public int Team,Site=-1;
            public Unit Victim;
            public float Duration,T,Height,Force,R;
            public bool Rocket;
            public Vector3 At(float f)=>A.Lerp(B,f)+Vector3.Up*(4*f*(1-f)*Height);
        }
        record class Puff(Vector3 P,int Type,float W,float Duration,Vector3 V,float Offset=0){public float T=Offset;}
        readonly List<Unit> army=new();
        readonly List<Puff> particles=new();
        readonly List<Round> shots=new();
        readonly string[] labels=["Tank","APC","Infantry","Fighter","Gunship","Cavalry","Patrol boat","Rocket truck","Supply truck"];
        readonly float[] speed=[44,54,29,145,71,56,49,35,49];
        readonly float[] power=[60,19,6,33,29,9,32,87,0];
        readonly float[] ranges=[236,180,133,256,227,145,293,495,0];
        readonly float[] armor=[430,308,57,258,296,124,405,272,161];
        readonly float[] delay=[2.78f,1.41f,1.59f,1.39f,1.32f,1.45f,2.76f,4.8f,0];
        readonly float[] audioLimit=new float[6];
        Random rng;
        int victor=-1,losses,kills,wave;
        float clock,carry,nextWave,support,reinforce;
        int funds,supply;
        float oil;
        int Power=45;
        bool paused,hidden,help,stats,cheap;
        string notice="";
        float noticeUntil,uiTime;
        float Rand(float a,float b)=>a+(b-a)*rng.NextSingle();
        void Sound(int id,Vector2 p){
            if(clock<audioLimit[id])return;
            audioLimit[id]=clock+(id==1?.095f:id==4?4.8f:.228f);
            app.PlaySound(id,(id==1?-22:id==4?-13:-14)-Min(16,(p-focus).Length()*.017f*zoom),Rand(.93f,1.07f));
        }
        void Note(string s){notice=s;noticeUntil=uiTime+2.2f;}
        Unit Spawn(Kind kind,int side,float x,float y,float facing,float wait=0){
            float height=kind==Kind.Jet?142:kind==Kind.Helicopter?66:0;
            var p=new Vector2(x,y+height*T);
            var u=new Unit{K=kind,ID=army.Count,Side=side,P=p,Home=p,Destination=p,Heading=facing,Gun=facing,
                Reload=Rand(1.5f,5),Phase=Rand(0,1),Health=armor[(int)kind],MaxHp=armor[(int)kind],
                Scan=Rand(.04f,.44f),Delay=wait,Height=height,Pitch=Rand(0,6.28f)};
            if(kind==Kind.Launcher)u.Gun=side==0?-2.54f:-.68f;
            u.SavePose();army.Add(u);return u;
        }

        void Restart(){
            army.Clear();particles.Clear();shots.Clear();
            rng=new Random(4271);
            clock=carry=support=reinforce=0; victor=-1;losses=kills=wave=0;nextWave=24;
            Array.Clear(audioLimit);Array.Clear(broke);Array.Clear(damage);Array.Copy(integrity,hp,4);
            funds=54902;supply=93000;oil=0;Power=45;
            focus=ChartSize*.5f;zoom=goalZoom=1;
            pending=-1;markTime=0;paused=help=dragging=scrolling=mapDrag=hidden=false;noticeUntil=0;
            // Positions refer to the ground contact in the 1344 x 756 composition.
            Spawn(Kind.Tank,0,753,535,.83f);
            Spawn(Kind.Tank,0,938,619,-2.4f);
            Spawn(Kind.Tank,0,1048,672,-2.4f);
            Spawn(Kind.Tank,0,1132,708,-2.42f);
            Spawn(Kind.Tank,0,936,699,-.73f);
            Spawn(Kind.Tank,0,1038,503,2.55f);
            Spawn(Kind.Tank,0,1088,396,2.39f);
            Spawn(Kind.Carrier,0,361,459,-.76f);
            var hostile=Spawn(Kind.Tank,1,176,196,.65f,13);
            Spawn(Kind.Rider,0,928,357,-1.19f);Spawn(Kind.Rider,0,889,551,-2.19f);
            var west=Spawn(Kind.Launcher,1,219,78,.78f);
            var mid=Spawn(Kind.Launcher,0,780,139,2.48f);
            var east=Spawn(Kind.Launcher,1,1217,221,2.43f);
            var far=Spawn(Kind.Launcher,1,1271,244,2.44f);
            east.Gun=far.Gun=mid.Gun=-2.73f;
            east.SavePose();far.SavePose();mid.SavePose();
            Spawn(Kind.Supply,0,607,373,.64f);Spawn(Kind.Supply,0,646,359,.65f);
            for(int i=0;i<4;i++)Spawn(Kind.Carrier,0,1300-i*26,611+i*13,2.44f);
            Spawn(Kind.Carrier,0,887,496,-2.34f);Spawn(Kind.Carrier,0,915,482,-2.35f);
            Spawn(Kind.Supply,0,1284,458,2.49f);
            for(int i=0;i<12;i++){
                float x=204+i*33+Rand(-4,4);
                float y=109+42*Pow((i-6)*.159f,2)+Rand(-6,5);
                Spawn(i>=4&&i<11?Kind.Rider:Kind.Rifle,1,x,y,1.45f,Rand(3,13));
            }
            void Squad(int side,float x,float y,int count,int cols,float heading,float wait=0){
                for(int i=0;i<count;i++){
                    float px=x+(i%cols)*20+Rand(-5,5)+(i/cols)*6;
                    float py=y+(i/cols)*17+Rand(-6,5);
                    Spawn(Kind.Rifle,side,px,py,heading+Rand(-.32f,.32f),side==1?wait+Rand(0,5):0);
                }
            }
            Squad(1,79,178,8,3,.65f,6);Squad(1,299,160,6,3,1,7);
            Squad(1,561,130,3,3,1.98f,7);Squad(1,393,161,2,1,1.61f,9);
            Squad(0,350,533,7,4,-1.16f);Squad(0,474,625,4,4,-2.1f);
            Squad(0,619,553,6,4,-2.14f);Squad(0,484,571,2,2,-1.27f);
            Squad(0,355,357,2,2,-1.33f);Squad(0,533,362,2,2,-1.95f);
            Squad(0,1025,349,8,4,-2.33f);Squad(0,1208,444,3,3,-1.87f);
            Squad(0,1312,231,2,2,2.65f);Squad(0,873,349,2,2,-1.7f);
            var jet=Spawn(Kind.Jet,0,377,49,.723f);
            var other=Spawn(Kind.Jet,0,646,54,2.65f);
            var heli=Spawn(Kind.Helicopter,0,258,218,.597f);
            Spawn(Kind.Helicopter,0,705,185,2.89f);
            Spawn(Kind.Helicopter,0,1306,276,2.72f);
            Spawn(Kind.Patrol,0,42,509,.675f);
            Spawn(Kind.Patrol,0,251,636,.69f);
            Spawn(Kind.Patrol,0,627,722,.693f);
            // Opening counter-battery fire. All rounds continue to travel after spawn.
            foreach(var (x,y) in new (int,int)[]{(495,154),(677,134),(96,255),(672,481)})
                Impact(Point(new(x,y)),x>400&&y<180?49:26);
            Launch(mid,Point(new(467,112)),null,-1,true,.146f);
            Launch(hostile,Point(new(370,357)),null,-1,false,.2f);
            Launch(far,Point(new(868,318)),null,-1,true,.039f);
            Launch(west,Point(new(523,351)),null,-1,true,.014f);
            Launch(east,Point(new(694,140)),null,-1,true,.044f);
            Launch(heli,Point(new(437,112)),null,-1,false,.51f);
            foreach(var u in new[]{west,mid,east,far}){
                var a=Socket(u);
                for(int i=0;i<7;i++)Cloud(a+new Vector3(-2*i,i*3,0),1,32,.974f,new(-9,9,0),.06f*i);
            }
            Launch(other,Point(new(492,155)),null,-1,true,.61f);
            Launch(jet,Point(new(626,131)),null,-1,true,.31f);
            for(int i=0;i<45;i++)Cloud(Point(new Vector2(501-i*1.5f,143-i*3.14f),16),1,15+i*.28f,.94f,Vector3.Up*9,.05f+i*.012f);
            foreach(var u in army.Where(u=>u.K==Kind.Patrol))Wake(u);
            Camera();
        }

        bool Route(Unit u,Vector2 destination){
            if(u.K==Kind.Patrol){
                if(!ValidWater(destination))return false;
                int n=(int)(u.P.DistanceTo(destination)/5)+1;
                for(int j=1;j<=n;j++)if(!ValidWater(u.P.Lerp(destination,(float)j/n)))return false;
                u.Way=[destination];
            }else if(u.Flying){
                u.Way=[destination];u.Home=destination;
            }else{
                var from=ClearTile(u.P);var end=ClearTile(destination);
                var route=paths.GetPointPath(from,end);
                if(route.Length==0)return false;
                var way=new List<Vector2>();
                for(int i=1;i<route.Length;i++)
                    if(i==route.Length-1 || route[i]-route[i-1]!=route[i+1]-route[i])way.Add(Center((Vector2I)route[i]));
                if(way.Count==0)way.Add(Center(end));
                u.Way=way.ToArray();
            }
            u.Next=0;u.Hold=false;u.Destination=u.Way[^1];u.Moving=true;
            return true;
        }

        void Fly(Unit u,float dt){
            bool jet=u.K==Kind.Jet;
            float wave=clock*(jet?.46f:.71f)+u.Pitch;
            var aim=u.Moving?u.Way[0]:u.Home;
            if(jet){
                if(u.Moving&&Dist(aim-u.P)<58)u.Moving=false;
                float orbit=clock*.604f+u.Pitch;
                if(!u.Moving)aim=(u.Home+OnMap(new Vector2(206*Cos(orbit),164*Sin(orbit)))).Clamp(new Vector2(55,95),new(1280,660));
                float next=Angle(aim-u.P);
                float change=Mathf.AngleDifference(u.Heading,next);
                float step=Min(1,clock*.81f)*dt;
                u.Heading+=Mathf.Clamp(change,-1.38f,1.38f)*step;
                u.Bank=Mathf.Lerp(u.Bank,Mathf.Clamp(change*.67f,-.84f,.84f),dt*4);
                u.P+=OnMap(Vector2.FromAngle(u.Heading)*speed[(int)u.K]*step);
                u.P=u.P.Clamp(new Vector2(12,66),new(1332,744));
                if(clock>2 && clock%11<.1f)Sound(4,u.P);
            }else{
                if(!u.Moving)aim+=(new Vector2(Sin(wave*.438f)*24,Cos(wave*.863f)*11))*Min(1,clock*.35f);
                var d=Flat(aim-u.P);
                u.P+=OnMap(d.LimitLength(speed[(int)u.K])*dt);
                if(d.Length()<3)u.Moving=false;
                if(u.Moving||u.Target!=null)u.Heading=Mathf.LerpAngle(u.Heading,u.Moving?d.Angle():u.Gun,dt*3);
                u.Bank=.064f*Sin(wave);
            }
            float desired=jet?133+63*Sin(wave):66+6*Cos(wave*1.87f);
            u.Height=Mathf.Lerp(u.Height,Min(desired,(u.P.Y-12)/T),dt*.88f);
        }

        void Advance(Unit u,float dt){
            if(u.Flying){Fly(u,dt);return;}
            float move=u.Moving?1:0;
            u.Speed=Mathf.Lerp(u.Speed,move,dt*10);
            if(!u.Moving){u.Phase=(u.Phase+dt*.308f)%1;return;}
            var d=Flat(u.Way[u.Next]-u.P);
            float step=speed[(int)u.K]*dt;
            u.Heading=Mathf.LerpAngle(u.Heading,d.Angle(),dt*8);
            u.P+=OnMap(d.LimitLength(step));
            u.Phase=(u.Phase+step/(u.Foot?21:32))%1;
            if(d.Length()<=step && ++u.Next>=u.Way.Length)u.Moving=false;
            if(u.K==Kind.Patrol && (int)(clock*9)!=(int)((clock-dt)*9))Wake(u);
            if(!u.Foot && u.K!=Kind.Patrol && rng.Next(11)==0)
                Cloud(u.Pos-Yaw(u.Heading).X*16,4,16,.71f,Vector3.Up*6);
        }

        void Engage(Unit u,float dt){
            int k=(int)u.K;
            if(u.K==Kind.Supply)return;
            if(u.Target!=null&&!u.Target.Alive || u.Site>=0&&hp[u.Site]<=0){u.Target=null;u.Site=-1;u.Explicit=false;}
            u.Scan-=dt;u.Reload-=dt;u.Kick=Max(0,u.Kick-dt*3.9f);
            if(u.Scan<=0&&!u.Explicit){
                u.Scan=Rand(.25f,.53f);
                float best=ranges[k];
                u.Target=null;u.Site=-1;
                foreach(var v in army){
                    if(!v.Alive||v.Side==u.Side || v.K==Kind.Jet&&u.K==Kind.Rider)continue;
                    var d=Dist(v.P-u.P);
                    if(d<best){best=d;u.Target=v;}
                }
                if(u.Side==1){
                    for(int i=1;i<4;i++){
                        float d=Dist(u.P-sites[i]);
                        if(hp[i]>0&&d<ranges[k]&&(u.Target==null||i==1&&d<132)){u.Target=null;u.Site=i;break;}
                    }
                }else if(hp[0]>0&&Dist(u.P-sites[0])<ranges[k]&&u.Target==null)u.Site=0;
            }
            if(u.Target==null&&u.Site<0)return;
            var goal=u.Target?.Aim??Point(sites[u.Site],26);
            var aim=u.Target?.P??sites[u.Site];
            float distance=Dist(aim-u.P);
            if(u.Explicit&&distance>ranges[k]&&!u.Moving&&u.K!=Kind.Patrol&&!u.Hold&&clock>u.Retask){
                u.Retask=clock+1.6f;
                Route(u,aim);
            }
            if(distance>ranges[k]*1.06f)return;
            if((u.Explicit||u.Side==1&&!u.Flying)&&distance<ranges[k]*.87f)u.Moving=false;
            u.Gun=Mathf.LerpAngle(u.Gun,Angle(aim-u.P),dt*(u.Foot?10:3.7f));
            if(u.Foot&&!u.Moving)u.Heading=u.Gun;
            if(u.Reload>0)return;
            if(u.K is Kind.Tank or Kind.Launcher && Abs(Mathf.AngleDifference(u.Gun,Angle(aim-u.P)))>.29f)return;
            Launch(u,goal,u.Target,u.Site,u.K is Kind.Launcher or Kind.Jet or Kind.Helicopter&&rng.Next(3)==0);
        }

        void Tick(float dt){
            clock+=dt;
            oil+=dt*(hp[3]>0?1.27f:.45f);
            Power=(hp[3]>0?28:0)+(hp[2]>0?17:0);
            funds+=(int)(clock*29)-(int)((clock-dt)*29);
            if(clock>=nextWave&&hp[0]>0){
                nextWave+=29;wave++;
                for(int i=0;i<6;i++)Spawn(i==0?Kind.Tank:i==1?Kind.Rider:Kind.Rifle,1,200+28*i,28+Rand(-5,5),1.3f,.91f);
                if(wave%2==1)Spawn(Kind.Launcher,1,143,211,1.15f,5);
                if(wave%2==0)Spawn(Kind.Tank,1,1312,271,2.43f,.4f);
                Note("Hostile column approaching");
            }
            for(int i=0;i<4;i++)if(hp[i]<=0){
                broke[i]+=dt;damage[i]=Mathf.SmoothStep(.13f,.69f,broke[i]);
                if(broke[i]<13&&rng.Next(5)==0)Cloud(Point(sites[i],14),0,67,3.1f,new(-9,26,0));
            }
            foreach(var u in army){
                u.SavePose();
                if(!u.Alive){u.Death+=dt;continue;}
                u.Delay-=dt;
                if(u.Side==1&&!u.Moving&&u.Delay<=0&&u.Target==null&&u.Site<0&&!u.Hold){
                    u.Delay=2;
                    Route(u,new Vector2(369+Rand(-14,19),375+Rand(-11,28)));
                }
                Advance(u,dt);
                Engage(u,dt);
            }
            Events(dt);
            if(hp[0]<=0&&broke[0]>1.82f || hp[1]<=0&&broke[1]>1.82f){
                victor=hp[1]<=0?1:0;paused=true;hidden=false;app.Chime(victor==0?1.25f:.69f);
            }
        }
    }
}
