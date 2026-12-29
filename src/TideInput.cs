using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        int Pick(Vector2 map){
            int result=-1;
            float nearest=1;
            for(int i=0;i<port.Fleet.Count;i++){
                var s=port.Fleet[i];
                var p=Chart(District(s.Pos));
                if(s.Type==0&&age==2){
                    var deck=Yaw(s.Course).Inverse()*(P(map+new Vector2(0,11))-District(s.Pos));
                    if(Abs(deck.X)<81&&Abs(deck.Z)<23)return 100+i;
                }
                float len=age==2?17:37;
                if(s.Type==2)len*=.65f;
                float d=((map-p+new Vector2(0,len*.79f))/new Vector2(80-16*s.Type,len+20)).Length();
                if(d<nearest){result=i+100;nearest=d;}
            }
            if(result>=100)return result;
            for(int i=0;i<anchors.Length;i++){
                var h=parts[i].Node.GetAabb().Size.Y;
                float w=i switch{0=>113,8=>48,9=>54,11=>38,_=>81};
                var point=i==12&&age==2?new Vector2(0,-325):anchors[i];
                var delta=map-Chart(District(point,h*.32f));
                float d=(delta/new Vector2(w,Max(39,h*.59f+11))).Length();
                if(d<nearest){nearest=d;result=i;}
            }
            return result;
        }
        void FocusOn(int id){
            tracking=0;helm=false;
            selected=id;
            focus=Chart(Location+Vector3.Up*(parts[Id].Node.GetAabb().Size.Y*.29f));
            zoom=goal=1.93f;
        }
        void Cycle(int n){
            if(selected is >=20 and <=25){
                int[] options=[20,21,22,25];
                int next=options[(Array.IndexOf(options,selected)+n+4)%4];
                Inspect();selected=next;Inspect();return;
            }
            int total=13+port.Fleet.Count;
            int index=selected>=100?selected-87:selected;
            index=(index+n+total)%total;
            if(inspect)Inspect();
            selected=index>=13?index+87:index;
            Inspect();
        }
        void Hotkey(Key key){
            if(key==Key.F11){
                var w=app.GetWindow();
                w.Mode=w.Mode==Window.ModeEnum.Fullscreen?Window.ModeEnum.Windowed:Window.ModeEnum.Fullscreen;
                return;
            }
            if(key==Key.G||panel&&key==Key.Escape){panel=!panel;pan=help=hidden=false;return;}
            if(panel)return;
            if(key==Key.F2){hidden=!hidden;return;}
            if(key is Key.Key1 or Key.Key2 or Key.Key3){Switch((int)key-(int)Key.Key1);return;}
            if(key==Key.Escape){
                if(inspect)Inspect();else if(help)help=false;else if(hidden)hidden=false;else if(tracking!=0)ResetView();else{selected=-1;helm=false;}
                return;
            }
            if(key==Key.I){if(helm&&!inspect)selected=20;Inspect();return;}
            if(FleetAction&&key==Key.O){ChartView();return;}
            if(!inspect&&key==Key.X&&SelectedShip!=null){
                SelectedShip.Target=SelectedShip.Pos;SelectedShip.Manual=SelectedShip.Hold=true;return;
            }
            if(FleetAction&&key==Key.X&&!inspect){StopCarrier();return;}
            if(FleetAction&&key is Key.B or Key.J or Key.K){FlightKey(key);return;}
            if(inspect){
                if(key==Key.Right||key==Key.Left)Cycle(key==Key.Left?-1:1);
                return;
            }
            if(key is Key.H or Key.F1){help=!help;hidden=false;return;}
            if(help)return;
            switch(key){
                case Key.Home:ResetView();break;
                case Key.Space:paused=!paused;break;
                case Key.P:stats=!stats;break;
                case Key.R:Switch(age,true);paused=false;break;
                case Key.E:Change(economy?FullPreset:EcoPreset);Notice(economy?"Economy mode":"Full detail");break;
                case Key.U:Improve();break;
                case Key.N:Commission();break;
                case Key.C:FocusOn(0);break;
                case Key.F:FocusOn(100);break;
                case Key.V:
                    int start=selected>=100?selected-99:0;
                    ResetView();
                    for(int i=0;i<port.Fleet.Count;i++){
                        int index=(start+i)%port.Fleet.Count;
                        if(port.Fleet[index].Type==0){selected=100+index;break;}
                    }
                    break;
                case Key.L:RestoreCity();break;
                case Key.Y:VisitPlot(1);break;
                case Key.Q:
                case Key.Z:
                    if(age==2){
                        if(!Armed)selected=100;
                        helm=false;tracking=0;pan=false;
                        var house=key==Key.Q;
                        focus=Chart(house?Plans[CustomsId].World(new(0,31,5)):sites[TowerId].Center);
                        zoom=goal=house?(FleetAction?5.39f:4.64f):(FleetAction?3.86f:3.32f);
                        Notice("Right-click a wall or roof to fire");
                    }
                    break;
                case Key.T:
                    if(SelectedShip!=null){SelectedShip.Manual=SelectedShip.Hold=false;SelectedShip.Target=lanes[(selected-100)%lanes.Length];}
                    break;
                case Key.M:app.muted=!app.muted;Notice(app.muted?"Sound off":"Sound on");break;
            }
        }
        public void Handle(InputEvent ev){
            if(automated||hud==null)return;
            InputCommand(ev);
        }
        void InputCommand(InputEvent ev){
            if(ev is InputEventKey k && k.Pressed&&!k.Echo)Hotkey(k.Keycode);
            if(ev is InputEventMouseMotion m){
                mouse=m.Position;
                if(panel)return;
                if(inspect&&(m.ButtonMask&(MouseButtonMask.Left|MouseButtonMask.Right))!=0){
                    yaw-=m.Relative.X*.0074f;
                    pitch=Mathf.Clamp(pitch+m.Relative.Y*.005f,.12f,1.5f);
                }else if(pan){tracking=0;focus-=m.Relative/Scale;}
            }
            if(ev is not InputEventMouseButton b)return;
            mouse=b.Position;
            if(panel){if(b.Pressed&&b.ButtonIndex==MouseButton.Left)hud.ClickPanel(mouse);return;}
            if(b.ButtonIndex==MouseButton.Middle){pan=b.Pressed&&!inspect;return;}
            if(!b.Pressed)return;
            if(help){help=false;return;}
            if(!inspect&&hud.RouteClick(mouse,b.ButtonIndex))return;
            if(b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown){
                float step=b.ButtonIndex==MouseButton.WheelUp?1.153f:1/1.153f;
                if(inspect)span=Mathf.Clamp(span/step,Id is 21 or 22?6:34,585);
                else{
                    goal=Mathf.Clamp(goal*step,MinZoom,tracking!=0?7:8.5f);
                    if(goal<1&&tracking!=0)tracking=0;
                }
                return;
            }
            if(inspect)return;
            if(b.ButtonIndex==MouseButton.Right){
                if(helm&&FleetAction)OrderCarrier(ToMap(mouse));
                else if(!TryFire(ToMap(mouse)))Sail(Local(P(ToMap(mouse))));
                return;
            }
            if(b.ButtonIndex!=MouseButton.Left)return;
            if(!hidden&&hud.Press(mouse))return;
            var picked=Pick(ToMap(mouse));
            if(picked<100&&FleetAction&&AirClick(ToMap(mouse),b.DoubleClick))return;
            helm=false;tracking=0;
            selected=picked;
            if(selected>=0){
                app.Chime(1.05f);
                if(b.DoubleClick)Inspect();
            }
        }
        public void Frame(float dt){
            try{
                if(automated)Run(ref dt);
                if(app.closing)return;
                dt=Min(dt,.09f);noteTime-=dt;realTime+=dt;
                if(inspect){
                    if(studyRotor.Visible){
                        var hub=District(new(-240,274),55);
                        studyRotor.Transform=Around(hub,new Basis(Yaw(-.71f).Z,realTime*.77f),hub);
                    }
                    running.SetShaderParameter("clock",realTime);
                    Camera();
                }else{
                    if(!automated&&!help&&!panel){
                        Vector2 movement=new((Input.IsKeyPressed(Key.D)?1:0)-(Input.IsKeyPressed(Key.A)?1:0),
                            (Input.IsKeyPressed(Key.S)?1:0)-(Input.IsKeyPressed(Key.W)?1:0));
                        focus+=movement.Normalized()*dt*488/Scale;
                        if(movement.LengthSquared()>0)tracking=0;
                        var at=ToMap(mouse);
                        zoom=Mathf.Lerp(zoom,goal,1-Exp(-dt*18));
                        focus+=at-ToMap(mouse);
                    }
                    if(!paused&&!help)Tick(dt);
                    DrawScene();
                }
                Lens();
                hud.QueueRedraw();
            }catch(Exception ex){GD.PushError(ex.ToString());app.SetProcess(false);app.GetTree().Quit(1);}
        }
    }
}
