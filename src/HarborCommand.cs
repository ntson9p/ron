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
        IEnumerable<Unit> Selected=>army.Where(u=>u.Alive&&u.Selected);
        Vector2 Icon(Unit u)=>Screen(Map(u.Aim));
        Unit PickUnit(Vector2 point,int side=-1){
            float best=1;
            Unit found=null;
            foreach(var u in army){
                if(!u.Alive || side>=0&&u.Side!=side)continue;
                float d=point.DistanceTo(Icon(u))/Max(11,(u.Radius+6)*Scale);
                if(d<best){best=d;found=u;}
            }
            return found;
        }
        int PickSite(Vector2 map){
            for(int i=0;i<4;i++){
                var delta=map-sites[i]+new Vector2(0,i==2?9:26);
                if(hp[i]>0&&Abs(delta.X)<69&&Abs(delta.Y)<(i==2?42:65))return i;
            }
            return -1;
        }
        void Select(int id,bool append=false){
            foreach(var u in army)
                if(u.Alive&&u.Side==0&&((int)u.K==id||id==-2))u.Selected=true;
                else if(!append)u.Selected=false;
            if(id!=-1)app.Chime(1.05f);
        }
        void Box(Vector2 start,Vector2 end,bool shift,bool twice){
            var box=new Rect2(start,end-start).Abs();
            var under=PickUnit(end,0);
            if(!shift)Select(-1);
            if(box.Size.Length()<6){
                if(under!=null){
                    if(twice)Select((int)under.K,shift);
                    else under.Selected=!under.Selected;
                }else if(PickSite(AtMap(end))==0)Note("Destroy the enemy relay to win");
            }else foreach(var u in army)
                if(u.Side==0&&u.Alive&&box.HasPoint(Icon(u)))u.Selected=true;
            if(Selected.Any())app.Chime(1.17f);
        }
        void Order(Vector2 target,bool fromChart=false){
            var foe=fromChart?null:PickUnit(Screen(target),1);
            int site=foe==null&&PickSite(target)==0?0:-1;
            if(foe!=null)target=foe.P;
            else if(site==0)target=sites[0];
            var chosen=Selected.ToList();
            if(chosen.Count==0){Note("Select a unit or a group first");return;}
            int slot=0,accepted=0;
            int cols=(int)Ceiling(Sqrt(chosen.Count));
            foreach(var u in chosen){
                var order=target;
                bool attack=foe!=null||site==0;
                if(attack&&u.K==Kind.Supply)continue;
                if(!attack){
                    int row=slot/cols,col=slot%cols;
                    order+=new Vector2((col-(cols-1)*.5f)*(u.Foot?19:46),(row-(cols-1)*.5f)*(u.Foot?14:27));
                    slot++;
                }
                if(attack&&Dist(target-u.P)<ranges[(int)u.K])u.Moving=false;
                else if(!Route(u,order.Clamp(Vector2.Zero,ChartSize))){
                    if(u.K!=Kind.Patrol ||!Route(u,target))continue;
                }
                u.Target=foe;u.Site=site;u.Scan=.29f;u.Explicit=attack;u.Hold=false;accepted++;
            }
            if(accepted>0){mark=target;markTime=uiTime+.91f;app.Chime(.87f);}
            else Note("No route to that position");
        }
        void Support(Vector2 p){
            if(pending<0)return;
            bool heavy=pending==8;
            int bill=heavy?4200:2200;
            if(clock<support){Note($"Support ready in {Ceiling(support-clock):0} s");pending=-1;return;}
            if(hp[3]<=0||funds<bill){Note("Radar or funds unavailable");pending=-1;return;}
            for(int j=0;j<(heavy?7:4);j++){
                var hit=p+new Vector2(Rand(-37,37),Rand(-19,19));
                int site=PickSite(hit)==0?0:-1;
                shots.Add(new Round{A=Point(p+new Vector2(heavy?158:-220,78),291),B=Point(hit),Force=heavy?82:64,R=72,
                    Duration=1.03f+j*.173f,Site=site,Team=0,Rocket=true});
            }
            mark=p;markTime=uiTime+2.21f;funds-=bill;support=clock+(heavy?21:14);
            pending=-1;Note(heavy?"Missiles inbound":"Air strike inbound");Sound(4,p);
        }
        void Reinforce(){
            if(clock<reinforce){Note($"Motor pool ready in {Ceiling(reinforce-clock):0} s");return;}
            if(hp[2]<=0||funds<5600||supply<6000){Note("Motor pool or supplies unavailable");return;}
            Select(-1);
            var tank=Spawn(Kind.Tank,0,686,393,2.56f);
            tank.Selected=true;Route(tank,new(564,416));
            for(int j=0;j<4;j++){
                var u=Spawn(Kind.Rifle,0,613+14*j,416,2.7f);u.Selected=true;
                Route(u,new Vector2(587+j*17,452));
            }
            funds-=5600;supply-=6000;reinforce=19+clock;
            Note("Armor and infantry deployed");
        }
        void Button(int id){
            pending=-1;
            if(id>=0&&id<7){Select(id);return;}
            switch(id){
                case 7:case 8:
                    if(clock<support)Note($"Support ready in {Ceiling(support-clock):0} s");
                    else if(hp[3]<=0)Note("Radar destroyed");
                    else{pending=id;Note("Left-click a target     /     Esc to cancel");}break;
                case 9:Select(7);break;
                case 10:Reinforce();break;
                case 20:pending=20;Note("Right-click or left-click a target");break;
                case 21:
                    foreach(var u in Selected){u.Moving=false;u.Hold=true;u.Target=null;u.Site=-1;u.Explicit=false;u.Home=u.P;}
                    Note("Hold position");break;
                case 22:Select(-1);break;
                case 23:Select(-2);break;
                case 24:zoom=goalZoom=1;focus=ChartSize*.5f;break;
                case 30:paused=!paused;break;
                case 31:stats=!stats;break;
                case 32:app.muted=!app.muted;if(app.muted)app.StopVoices();Note(app.muted?"Sound off":"Sound on");break;
                case 33:help=!help;break;
            }
        }
        void Hotkey(Key key,bool ctrl){
            if(key==Key.F11){
                var window=app.GetWindow();
                window.Mode=window.Mode==Window.ModeEnum.Fullscreen?Window.ModeEnum.Windowed:Window.ModeEnum.Fullscreen;return;
            }
            if(key==Key.R){Restart();return;}
            if(victor>=0)return;
            if(key==Key.Escape){noticeUntil=0;if(help)help=false;else if(pending>=0)pending=-1;else if(hidden)hidden=false;else Select(-1);return;}
            if(key is Key.H or Key.F1){Button(33);return;}
            if(help)return;
            if(key==Key.F2)hidden=!hidden;
            if(key==Key.Space)Button(30);
            if(key==Key.E){cheap=!cheap;Quality();Note(cheap?"Economy":"Antialiasing on");}
            if(key==Key.P)Button(31);
            if(key==Key.M)Button(32);
            if(key==Key.Home)Button(24);
            if(key==Key.G)Button(8);
            if(key==Key.Q)Button(10);
            if(key==Key.X)Button(21);
            if(ctrl&&key==Key.A)Button(23);
            if(key>=Key.Key1&&key<=Key.Key8)Select((int)key-(int)Key.Key1);
            if(key==Key.B){
                int i=PickSite(AtMap(mouse));
                if(i>=0){Demolish(i);Note(facilities[i]+" hit");}else Note("Point at a facility to demonstrate demolition");
            }
        }
        void ChartMove(Vector2 mouse,bool order){
            Vector2 p=(mouse-hud.MapBox.Position)/hud.MapBox.Size*ChartSize;
            if(pending is 7 or 8)Support(p);
            else if(order||pending==20){Order(p,true);pending=-1;}
            else {zoom=goalZoom=Max(1.75f,zoom);focus=p;Camera();}
        }
        bool doubleClick;
        public void Handle(InputEvent ev){
            if(checking||tour||bench||still||hud==null)return;
            InputCommand(ev);
        }
        void InputCommand(InputEvent ev){
            if(models&&StudyInput(ev))return;
            if(ev is InputEventKey key&&key.Pressed&&!key.Echo)Hotkey(key.Keycode,key.CtrlPressed);
            if(ev is InputEventMouseMotion motion){
                mouse=motion.Position;
                if(scrolling)focus-=motion.Relative/Scale;
                if(mapDrag)ChartMove(mouse,false);
            }
            if(ev is not InputEventMouseButton button)return;
            mouse=button.Position;
            if(button.ButtonIndex==MouseButton.Middle){scrolling=button.Pressed;return;}
            if(!button.Pressed){
                if(button.ButtonIndex==MouseButton.Left){
                    if(dragging)Box(origin,mouse,button.ShiftPressed,doubleClick);
                    dragging=mapDrag=false;
                }
                return;
            }
            if(victor>=0){if(mouse.DistanceTo(screen*.5f+Vector2.Down*43)<72)Restart();return;}
            if(help){help=false;return;}
            bool right=button.ButtonIndex==MouseButton.Right;
            if(right&&pending is 7 or 8){pending=-1;return;}
            if(!hidden&&(right||button.ButtonIndex==MouseButton.Left)){
                if(hud.MapBox.HasPoint(mouse)){
                    mapDrag=!right&&pending<0;ChartMove(mouse,right);return;
                }
                int id=hud.Hit(mouse);
                if(id!=-1){if(!right&&id>=0)Button(id);return;}
            }
            if(button.ButtonIndex==MouseButton.WheelUp){goalZoom=Min(2.6f,goalZoom*1.159f);return;}
            if(button.ButtonIndex==MouseButton.WheelDown){goalZoom=Max(1,goalZoom/1.159f);return;}
            if(pending is 7 or 8){Support(AtMap(mouse));return;}
            if(right||pending==20){Order(AtMap(mouse));pending=-1;return;}
            if(button.ButtonIndex==MouseButton.Left){origin=mouse;dragging=true;doubleClick=button.DoubleClick;}
        }
    }
}
