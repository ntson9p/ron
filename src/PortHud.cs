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
        internal partial class PortHud : Control
        {
            internal Harbor Game;
            readonly SystemFont font=new(){FontNames=["Segoe UI","Arial"],FontWeight=570};
            readonly SystemFont bold=new(){FontNames=["Segoe UI","Arial"],FontWeight=700};
            static readonly Color blue=C("9ec6d8"),edge=C("587889"),pale=C("e8f3f4"),black=C("071014"),gold=C("ffcc65"),green=C("88db66"),enemy=C("ee7544");
            static readonly string[] tips=["1   Battle tanks","2   Armored carriers","3   Rifle infantry","4   Fighter patrol","5   Gunships","6   Mounted scouts","7   Patrol boats",
                "Air strike   /   2,200 funds","G   Missile strike   /   4,200 funds","8   Rocket launchers","Q   Reinforcements   /   5,600 funds","Unavailable","Unavailable","Unavailable",
                "","","","","","","Attack or move","X   Hold position","Clear selection","Select all","Home   Overview","","","","","","Space   Pause","P   Mission and performance","M   Sound","H   Field manual"];
            float U=>Min(Size.X/1344,Size.Y/756);
            float W=>Size.X/U;
            float H=>Size.Y/U;
            static Rect2 Local(float x,float y,float w,float h)=>new(x,y,w,h);
            Rect2 MapRect=>new(7,H-165,159,159);
            public Rect2 MapBox=>new(MapRect.Position*U,MapRect.Size*U);
            Rect2 Slot(int i)=>i switch{
                <14=>Local(213+42.5f*(i%7),H-81+39*(i/7),39,35),
                <30=>Local(W-165+39*((i-20)%4),H-81+39*((i-20)/4),36,35),
                _=>Local(178,H-98+(i-30)*23,23,21)
            };
            public int Hit(Vector2 at){
                var p=at/U;
                for(int i=0;i<34;i++){
                    if(i is >=14 and <20 or >=25 and <30)continue;
                    if(Slot(i).HasPoint(p))return i;
                }
                if(p.X<173&&p.Y>H-180||p.X<=518&&p.Y>H-89||p.X>=W-171&&p.Y>H-89||p.X>W-369&&p.Y<38)return -2;
                return -1;
            }
            void Line(float x,float y,float a,float b,Color c,float w=1)=>DrawLine(new(x,y),new(a,b),c,w,true);
            void Box(float x,float y,float w,float h,Color c)=>DrawRect(new Rect2(x,y,w,h),c);
            void Text(string str,float x,float y,int size,Color c,bool strong=false,float width=-1){
                var style=strong?bold:font;
                var align=width<0?HorizontalAlignment.Left:HorizontalAlignment.Center;
                DrawString(style,new(x+1,y+1),str,align,width,size,C("020507d0"));
                DrawString(style,new(x,y),str,align,width,size,c);
            }
            void Panel(params float[] coords){
                var p=Polygon(coords);
                DrawColoredPolygon(p,C("0b1b22f2"));
                DrawPolyline(p.Append(p[0]).ToArray(),C("041219"),4,true);
                DrawPolyline(p.Append(p[0]).ToArray(),C("5e7580"),1.45f,true);
            }
            void Ring(Vector2 p,float r,Color c,float w=1.4f)=>DrawArc(p,r,0,Tau,35,c,w,true);
            void Icon(int id,Vector2 p,float scale,Color c){
                void Poly(params float[] xy)=>DrawColoredPolygon(Polygon(xy).Select(a=>p+a*scale).ToArray(),c);
                void L(float x,float y,float a,float b,float w=1.7f)=>DrawLine(p+new Vector2(x,y)*scale,p+new Vector2(a,b)*scale,c,w*scale,true);
                void Ball(float x,float y,float r)=>DrawCircle(p+new Vector2(x,y)*scale,r*scale,c);
                switch(id){
                    case 0:case 1:case 9:
                        Poly(-15,2,-12,-1,10,-1,14,3,10,7,-10,7);
                        for(int j=-3;j<=3;j++)Ball(3.1f*j,6,1.94f);
                        if(id==0){Poly(-9,0,-6,-5,3,-5,7,0);L(1,-3,15,-5,2);L(-5,-5,-6,-8,1);}
                        if(id==1){Poly(-12,0,-10,-5,4,-5,12,0);L(1,-4,9,-7);}
                        if(id==9){Poly(-14,-4,2,-12,5,-6,-11,1);L(-3,-3,1,0,4);Poly(6,0,6,-6,10,-6,13,-1);}
                        break;
                    case 2:
                        Ball(.1f,-10,3.1f);L(0,-7,-1,1,6);L(-2,0,-6,11,3.4f);L(1,0,3,11,3.3f);
                        L(-3,-5,5,-1,2.7f);L(1,-7,6,-4,2.8f);L(-1,-6,12,-2);L(7,-4,7,-.1f);
                        L(-4,-6,-5,0,3.8f);break;
                    case 3:case 7:
                        Poly(0,-14,2,-10,3,-5,14,4,14,6,3,4,3,8,7,12,6,13,0,11,-6,13,-7,12,-3,8,-3,4,-14,6,-14,4,-3,-5,-2,-10);
                        break;
                    case 4:
                        Poly(-10,-2,5,-4,13,1,13,4,-3,5,-8,1,-15,0,-16,-7,-13,-6);
                        L(-11,-7,15,-7,1.5f);L(1,-8,1,0,2);L(-5,7,9,7,1.4f);
                        Ball(-13,-2,2);L(3,1,5,7);break;
                    case 5:
                        Poly(-12,-3,-6,-4,5,-2,10,-8,14,-7,16,-3,11,-4,8,2,-4,4,-12,2);
                        Ball(-1,-9,2.6f);L(-1,-7,1,0,4);L(-1,-6,9,-3);L(-9,2,-14,9,2);L(-7,2,-4,8,2);L(6,1,11,9,2);L(4,2,3,10,2);L(-11,-2,-16,4,2);break;
                    case 6:
                        Poly(-16,1,15,1,10,6,-11,6);Poly(-7,2,-6,-4,3,-4,7,1);L(-2,-3,-2,-10);L(-6,-7,2,-7);break;
                    case 8:
                        Poly(-11,7,6,-10,13,-13,10,-6,-7,11,-15,13);L(-9,7,-11,2);L(-7,9,-2,11);break;
                    case 10:L(-9,0,9,0,4);L(0,-9,0,9,4);break;
                    case 20:case 21:case 22:case 23:
                        Ring(p,10*scale,c,2*scale);
                        if(id==20||id==23){
                            Ball(0,0,1.9f);
                            for(int k=-1;k<=1;k+=2){L(k*7,0,k*14,0);L(0,k*7,0,k*14);}
                        }
                        if(id==21||id==22)L(-8,8,8,-8,2);
                        if(id==22)L(-8,-8,8,8,2);
                        if(id==23)Ring(p,5.3f*scale,c);
                        break;
                    case 24:for(int k=-1;k<=1;k+=2)for(int j=-1;j<=1;j+=2){L(0,0,k*10,j*10,2);L(k*10,j*10,k*5,j*10,2);L(k*10,j*10,k*10,j*5,2);}break;
                    case 30:L(-4,-7,-4,7,4);L(4,-7,4,7,4);break;
                    case 31:for(int i=0;i<3;i++)L(-6+i*6,8,-6+i*6,3-i*6,3);break;
                    case 32:Poly(-9,-3,-4,-3,2,-9,2,9,-4,3,-9,3);L(6,-4,8,0);L(8,0,6,4);if(Game.app.muted)L(-9,9,9,-9,2);break;
                    case 33:Text("?",p.X-4,p.Y+5,14,c,true);break;
                    default:Ring(p+new Vector2(0,-2),3.4f,c);DrawRect(new Rect2(p-new Vector2(5,1),new Vector2(10,8)),c);break;
                }
            }

            void Resources(){
                float x=W-368;
                Panel(x-4,-4,W+3,-4,W+3,36,x+17,36,x+5,24);
                for(int i=0;i<4;i++){
                    float a=x+28+88*i;
                    var p=new Vector2(a,17);
                    if(i==0){
                        for(int k=0;k<3;k++){
                            DrawLine(p+new Vector2(-9+k*3,3+k*2),p+new Vector2(1+k*3,-7+k*2),C("347fa7"),5,true);
                            DrawLine(p+new Vector2(-8+k*3,2+k*2),p+new Vector2(2+k*3,-8+k*2),C("6cbdde"),1,true);
                        }
                    }else if(i==1){
                        DrawCircle(p,9,C("af7c21"));Ring(p,8,gold);Text("$",a-3.6f,21,12,gold,true);
                    }else if(i==2)DrawColoredPolygon(Polygon(a+1,6,a+7,6,a+2,14,a+7,14,a-5,29,a-1,18,a-7,18),gold);
                    else {DrawCircle(p+Vector2.Down*3,6,black);DrawColoredPolygon(Polygon(a-6,19,a,5,a+6,19),black);Line(a-4,20,a-2,23,edge);}
                    Text(i switch{0=>"Supply",1=>"Funds",2=>"Power",_=>"Oil"},a+14,16,12,pale,true);
                    Text(i switch{0=>Game.supply.ToString(),1=>Game.funds.ToString(),2=>Game.Power+".00",_=>Game.oil.ToString("0.00")},a+14,28,11,pale);
                }
            }

            void Chart(){
                var g=Game;
                var m=MapRect;
                Panel(-4,H+3,-4,H-181,83,H-181,92,H-174,166,H-174,173,H-166,173,H+3);
                Box(7,H-177,9,4,edge);Line(22,H-175,49,H-175,edge);
                for(int i=0;i<3;i++)Box(50+4*i,H-177,2,4,blue);
                DrawTextureRect(g.plate,m,false,new Color(.592f,.569f,.541f));
                DrawRect(m,black,false,3);
                DrawRect(m,edge,false,1);
                Vector2 V(Vector2 p)=>m.Position+p/ChartSize*m.Size;
                foreach(var u in g.army){
                    if(!u.Alive)continue;
                    var dot=V(u.P);
                    var col=u.Selected?pale:u.Side==0?green:enemy;
                    DrawCircle(dot,u.Foot?1.95f:2.8f,black);
                    DrawCircle(dot,u.Foot?1.18f:1.9f,col);
                    if(!u.Foot && u.Side==0)Ring(dot,3.5f,new Color(green,.5f),.76f);
                }
                for(int i=0;i<4;i++)if(g.hp[i]>0)DrawRect(new Rect2(V(g.sites[i])-Vector2.One*3,new Vector2(6,6)),i==0?enemy:green,false,1.38f);
                var half=g.screen/(2*g.Scale);
                DrawRect(new Rect2(V(g.focus-half),V(g.focus+half)-V(g.focus-half)).Grow(-1),C("efeed39b"),false,1.1f);
            }
            void Console(){
                var g=Game;
                int hover=Hit(g.mouse);
                Panel(174,H-110,197,H-110,209,H-92,209,H,174,H);
                Panel(206,H+1,206,H-90,496,H-90,513,H-83,517,H-10,510,H+1);
                Panel(W-171,H+2,W-171,H-80,W-162,H-89,W-60,H-89,W-49,H-98,W,H-98,W,H+2);
                Line(W-34,H-93,W-20,H-93,blue,2);Box(W-13,H-95,7,4,edge);
                for(int i=0;i<=33;i++){
                    if(i is >=14 and <20 or >=25 and <30)continue;
                    var r=Slot(i);
                    bool units=i<7||i==9;
                    int kind=i==9?7:i,count=0;
                    float fraction=0;
                    bool active=g.pending==i||i==30&&g.paused||i==31&&g.stats;
                    if(units)foreach(var u in g.army)if((int)u.K==kind&&u.Side==0&&u.Alive){
                        active|=u.Selected;count++;fraction+=u.Health/u.MaxHp;
                    }
                    bool dim=(units&&count==0)||(i>=11&&i<=13);
                    DrawRect(r,active?C("275065"):hover==i?C("274351"):dim?C("0c161d"):C("112732"));
                    DrawRect(r.Grow(-1),active?blue:dim?C("243640"):C("436070"),false,1);
                    DrawLine(r.Position+new Vector2(2,2),r.Position+new Vector2(r.Size.X-2,2),dim?C("18262d"):C("48616d"));
                    Icon(i,r.GetCenter()+(units?Vector2.Up:Vector2.Zero),i>=30?.72f:i>=20?1.06f:.91f,dim?C("32444c"):blue);
                    if(units&&count>0){
                        Text(count.ToString(),r.End.X-14,r.Position.Y+9,8,pale,false,12);
                        Box(r.Position.X+4,r.End.Y-5,(r.Size.X-8)*fraction/count,2,green);
                    }
                    if(i==7||i==8||i==10){
                        float seconds=(i==10?g.reinforce:g.support)-g.clock;
                        if(seconds>0){DrawRect(r,C("031822a8"));Text(Ceiling(seconds).ToString("0"),r.Position.X,r.Position.Y+23,14,pale,true,r.Size.X);}
                    }
                }
                if(hover>=0&&!g.help&&g.victor<0){
                    var pos=Slot(hover).Position;
                    float x=Min(W-222,pos.X);
                    Box(x,pos.Y-30,214,25,C("071923ed"));Text(tips[hover],x+7,pos.Y-13,12,pale);
                }
            }

            void Orders(){
                var g=Game;
                var hover=g.PickUnit(g.mouse);
                foreach(var u in g.army){
                    if(!u.Alive||!u.Selected&&u!=hover)continue;
                    float radius=Max(7,u.Radius*g.Scale)/U;
                    var p=g.Screen(u.P)/U;
                    var tint=u.Side==0?green:enemy;
                    if(!u.Flying){
                        var loop=new Vector2[37];
                        for(int i=0;i<37;i++)loop[i]=p+OnMap(Vector2.FromAngle(Tau*i/36)*radius*1.35f);
                        DrawPolyline(loop,tint,1.15f,true);
                    }else Ring(g.Icon(u)/U,radius*1.46f,tint,1);
                    var label=g.Icon(u)/U-Vector2.Down*(radius+8);
                    Box(label.X-14,label.Y,28,4,black);
                    Box(label.X-13,label.Y+1,26*u.Health/u.MaxHp,2,tint);
                    if(u==hover)Text(g.labels[(int)u.K],label.X-47,label.Y-4,11,pale,false,94);
                }
                int facility=g.PickSite(g.AtMap(g.mouse));
                if(hover==null&&facility>=0){
                    var at=g.Screen(g.sites[facility])/U-Vector2.Down*(facility>=2?56:90);
                    Text(g.facilities[facility],at.X-75,at.Y-5,12,pale,true,150);
                    Box(at.X-36,at.Y,72,5,black);Box(at.X-35,at.Y+1,70*g.hp[facility]/g.integrity[facility],3,facility==0?enemy:green);
                }
                if(g.dragging){
                    var r=new Rect2(g.origin/U,(g.mouse-g.origin)/U).Abs();
                    DrawRect(r,C("66bdde25"));DrawRect(r,C("ceedfa"),false,1);
                }
                if(g.markTime>g.uiTime)Ring(g.Screen(g.mark)/U,8+12*(g.markTime-g.uiTime),gold);
                if(g.pending>=0)Icon(20,g.mouse/U,1.36f,gold);
            }
            void Overlay(){
                var g=Game;
                if(g.uiTime<g.noticeUntil||g.paused){
                    Box(W*.5f-173,17,346,26,C("061823dc"));
                    Text(g.uiTime<g.noticeUntil?g.notice:"PAUSED     /     Space to resume",W*.5f-170,35,13,pale,true,340);
                }
                if(g.stats){
                    Box(12,13,319,83,C("071b24eb"));
                    Text((g.models?"NORTH QUAY":"BREAKWATER")+"     /     "+Engine.GetFramesPerSecond().ToString("0")+" FPS",23,34,14,blue,true);
                    Text("Destroy the enemy radio relay in the northwest.",23,54,12,pale);
                    Text($"HQ   {g.hp[1]:0}      Relay   {g.hp[0]:0}      Lost   {g.losses}      Kills   {g.kills}",23,77,12,gold);
                }
                if(!g.help&&g.victor<0)return;
                var center=new Vector2(W,H)/2;
                float x=center.X-243,y=center.Y-(g.help?161:80);
                Box(0,0,W,H,C("06151e65"));Box(x,y,486,g.help?322:160,C("0a1c25f7"));
                Line(x,y,x+486,y,blue,2);
                Text(g.help?(g.models?"NORTH QUAY":"BREAKWATER"):g.victor==0?"ENEMY RELAY DOWN":"HEADQUARTERS LOST",x,y+38,21,pale,true,486);
                if(!g.help){
                    Text($"{g.clock:0} seconds     /     {g.kills} hostiles down     /     {g.losses} lost",x,y+74,14,blue,false,486);
                    Box(center.X-72,center.Y+24,144,38,C("244859"));Text("R    Restart",x,center.Y+48,14,pale,true,486);
                    return;
                }
                string[] lines=[
                "Defend the headquarters beside the western bridge. Destroy the",
                    "radio relay at the upper left. Friendly units show green on the map.",
                    "Click or drag to select. Shift adds units. Right-click to move or fire.",
                    "1–8   Unit groups        Ctrl+A   All forces        X   Hold        R   Restart",
                    "Q   Deploy reserves       G   Missile strike       P   Mission and FPS",
                    "Space   Pause      M   Sound      E   Detail      F2   Hide interface",
                    "Wheel   Zoom      Middle drag or WASD   Pan      Home   Overview",
                    "F11   Fullscreen       B   Demolish the facility under the pointer"];
                for(int i=0;i<lines.Length;i++)Text(lines[i],x+24,y+70+i*26,13,i<2?gold:pale);
                Text(g.models?"I or F3–F8   Inspect buildings in 3D       H   Close":"H or click to close",x,y+300,13,blue,false,486);
            }
            public override void _Draw(){
                var g=Game;
                if(g==null)return;
                DrawSetTransform(Vector2.Zero,0,Vector2.One*U);
                if(g.exhibit>=0){
                    if(g.cleanView)return;
                    Box(0,H-60,W,60,C("041018c4"));
                    Text("NORTH QUAY     /     MODEL "+(g.exhibit+1).ToString("00")+"    OF    06",36,41,13,blue,true);
                    Text(exhibits[g.exhibit].Name,35,80,29,pale,true);
                    Text("F3–F8     Select building          Drag     Orbit          Wheel     Zoom          F2     Hide controls          Esc     Return to battle",0,H-25,14,pale,false,W);
                    return;
                }
                if(g.hidden)return;
                Orders();Resources();Chart();Console();Overlay();
            }
        }
    }
}
