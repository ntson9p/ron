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
        internal partial class TideHud:Control{
            internal Tide Game;
            readonly SystemFont font=new(){FontNames=["Segoe UI","Arial"],FontWeight=590};
            readonly SystemFont serif=new(){FontNames=["Georgia","Cambria"],FontWeight=700};
            static readonly Color brass=C("e2bf76"),faint=C("ab9160"),paper=C("f7ebcf"),ink=C("101d22ef"),jade=C("a7ded5");
            internal float U=>Min(Size.X/1344f,Size.Y/756f);
            float W=>Size.X/U;
            float H=>Size.Y/U;
            void Line(float x,float y,float a,float b,Color c,float w=1)=>DrawLine(new(x,y),new(a,b),c,w,true);
            void Text(string s,float x,float y,int size,Color color,bool title=false,float width=-1){
                var f=title?serif:font;
                var mode=width<0?HorizontalAlignment.Left:HorizontalAlignment.Center;
                DrawString(f,new(x+1,y+1),s,mode,width,size,C("080e10dd"));
                DrawString(f,new(x,y),s,mode,width,size,color);
            }
            void FrameBox(float x,float y,float w,float h,bool active=false){
                DrawRect(new Rect2(x+2,y+3,w,h),C("03090878"));
                DrawRect(new Rect2(x,y,w,h),active?C("24464aff"):ink);
                DrawRect(new Rect2(x+.5f,y+.5f,w-1,h-1),active?brass:faint,false,1);
                DrawRect(new Rect2(x+3,y+3,w-6,h-6),C("c8b48844"),false,1);
                foreach(var p in new[]{new Vector2(x+4,y+4),new Vector2(x+w-4,y+4),new Vector2(x+4,y+h-4),new Vector2(x+w-4,y+h-4)})
                    DrawCircle(p,1.31f,brass);
            }
            void Badge(float x,float y){
                var c=new Vector2(x,y);
                DrawCircle(c,19,C("122932"));DrawArc(c,18,0,Tau,38,brass,1.3f,true);
                for(int i=0;i<8;i++){
                    var dir=Vector2.Up.Rotated(i*Tau/8);
                    var side=dir.Orthogonal()*3.3f;
                    var tip=c+dir*(i%2==0?16:9);
                    DrawColoredPolygon([tip,c+side,c],brass);
                    DrawColoredPolygon([tip,c-side,c],faint);
                }
                DrawCircle(c,3,ink);DrawCircle(c,1.7f,paper);
            }
            void Resource(int i,float x,float y){
                var p=new Vector2(x,y);
                if(i==0){
                    DrawCircle(p,10,brass);DrawCircle(p,8,C("99612d"));DrawCircle(p,6.5f,C("d3983e"));
                    Text("$",x-4,y+5,13,paper);
                }else if(i==1){
                    for(int j=-1;j<=1;j++){
                        Line(x-5,y+9,x+j*6,y-8,brass,1.53f);
                        for(int k=0;k<3;k++)DrawCircle(new(x+j*5-1-k,y-8+k*3+j),1.99f,brass);
                    }
                }else{
                    DrawColoredPolygon([p+new Vector2(-10,-8),p+new Vector2(-1,-5),p+new Vector2(-1,9),p+new Vector2(-10,5)],jade);
                    DrawColoredPolygon([p+new Vector2(10,-8),p+new Vector2(1,-5),p+new Vector2(1,9),p+new Vector2(10,5)],paper);
                }
            }
            internal bool Press(Vector2 pos){
                var p=pos/U;var g=Game;
                if(p.Y>H-55&&p.Y<H-14)
                    foreach(var item in NavalButtons)
                        if(p.X>=item.X&&p.X<item.X+item.Width&&ShowNaval(item.Key)){
                            g.Hotkey(item.Key);return true;
                        }
                if(g.FleetAction&&g.selected<0){
                    if(p.Y>H-55&&p.X>=403&&p.X<526){g.ChartView();return true;}
                    if(g.helm&&p.Y>H-105&&p.Y<=H-55&&p.X<402){if(p.X>300)g.StopCarrier();return true;}
                }
                if(p.Y>H-55&&p.X>W-421&&p.X<=W-283){g.Hotkey(Key.G);return true;}
                if(g.FleetAction&&p.Y>H-55&&p.X>=13&&p.X<403&&g.selected<0){
                    g.FlightKey(p.X<143?Key.B:p.X<273?Key.J:Key.K);return true;
                }
                if(p.Y<62&&p.X<W*.5f+227&&p.X>=W*.5f-222){
                    g.Switch(Math.Clamp((int)((p.X-W*.5f+222)/148),0,2));return true;
                }
                if(p.Y<76&&p.X<292){g.FocusOn(0);return true;}
                if(p.Y<68&&p.X>W-347)return true;
                if(p.Y>H-54&&p.X>W-139){g.help=true;return true;}
                if(p.Y>H-54&&p.X>W-283){g.Commission();return true;}
                if(g.selected>=0&&p.Y>H-96&&p.X<529){
                    if(p.X>389)g.Inspect();
                    else if(p.X>260){if(g.selected>=100)g.Hotkey(Key.T);else g.Improve();}
                    return true;
                }
                return false;
            }
            public override void _Draw(){
                var g=Game;
                if(g==null||g.hidden)return;
                DrawSetTransform(Vector2.Zero,0,Vector2.One*U);
                if(g.panel){DrawPanel();return;}
                if(g.inspect){
                    Text(places[g.age].ToUpperInvariant()+"     /     MODEL VIEW",33,41,14,brass);
                    Text(g.SelectedName,32,82,28,paper,true);
                    FrameBox(W*.5f-386,H-56,772,41);
                    Text("Drag    Orbit          Wheel    Zoom          ←   →    Next model          F2    Hide controls          Esc    Return",W*.5f-378,H-30,14,paper,false,756);
                    return;
                }
                if(Input.IsKeyPressed(Key.Alt)){
                    for(int i=0;i<13;i++){
                        var coord=i==12&&g.age==2?new Vector2(0,-325):anchors[i];
                        var at=g.ToScreen(Chart(District(coord)))/U;
                        string name=g.parts[i].Name;
                        float width=font.GetStringSize(name,HorizontalAlignment.Left,-1,12).X+30;
                        FrameBox(at.X-width/2,at.Y-11,width,23);
                        Text(name,at.X-width/2,at.Y+5,12,paper,false,width);
                    }
                }
                Gunnery();
                if(g.plotIndex>=0&&g.Armed&&g.zoom>2.7f&&g.tracking==0){
                    var id=g.plots[g.plotIndex];var site=g.sites[id];
                    if(site.Bounds.Grow(12).HasPoint(g.focus)){
                        var spec=g.Plans[id].Design;
                        float y=g.stats?118:73;
                        FrameBox(13,y,244,94);
                        Text(site.Name,27,y+27,18,paper,true);
                        string description=g.Plans[id].Wings is { } wings?
                            $"{wings.Length+1} sections  /  {spec.Wall}  /  {spec.Frame}":
                            $"{spec.Wall}  /  {spec.Frame}  /  {spec.Heights.Length} floor{(spec.Heights.Length==1?"":"s")}";
                        Text(description,27,y+50,13,jade);
                        string state=g.port.Walls.TryGetValue(id,out var remnant)?$"{remnant.HitCount} hit{(remnant.HitCount==1?"":"s")}":"Intact";
                        Text($"{state}      Y   Next   {g.plotIndex+1} / {g.plots.Length}",27,y+76,13,brass);
                    }
                }
                FrameBox(13,12,261,54);
                Badge(43,39);
                Text(places[g.age],74,38,21,paper,true);
                Text(g.port.Damage.ContainsKey(0)?"CITY CENTER     /     RUINS":"CITY CENTER     /     LEVEL  "+g.port.Tier[0],75,54,11,brass);
                for(int i=0;i<3;i++){
                    float x=W*.5f-222+i*148;
                    FrameBox(x,12,145,38,g.age==i);
                    Text((i+1)+"    "+ages[i],x+2,36,14,i==g.age?paper:brass,false,141);
                    if(g.age==i)Line(x+4,48,x+141,48,brass,2);
                }
                FrameBox(W-347,12,334,48);
                for(int i=0;i<3;i++){
                    float x=W-327+i*109;
                    Resource(i,x,36);
                    Text(goods[i].ToUpperInvariant(),x+17,31,10,brass);
                    Text(((int)g.port.Bank[i]).ToString(),x+17,48,16,paper);
                }
                FrameBox(W-283,H-55,143,41);
                FrameBox(W-419,H-55,132,41);
                Text("G    Graphics",W-418,H-29,14,brass,false,130);
                if(g.FleetAction&&g.selected<0){
                    if(g.helm)Bridge();
                    FrameBox(403,H-55,123,41,g.zoom<.61f);
                    Text("O    Sea chart",403,H-29,14,brass,false,123);
                    for(int i=0;i<3;i++){
                        float x=13+130*i;
                        FrameBox(x,H-55,126,41,g.tracking==i+1);
                        Text(i==0?"B    Carrier":i==1?"J    Follow jet":"K    Relaunch",x,H-29,14,paper,false,126);
                    }
                    if(g.tracking!=0&&!g.helm){
                        FrameBox(13,H-96,386,37);
                        Text(g.FlightStatus,26,H-72,14,jade);
                    }
                }
                Text("N    Launch ship",W-282,H-29,14,paper,false,141);
                FrameBox(W-136,H-55,123,41);
                Text("H    Controls",W-135,H-29,14,brass,false,121);
                if(g.selected>=0){
                    bool ship=g.selected>=100;
                    var c=g.ToScreen(Chart(g.Location))/U;
                    var radius=ship?52:66;
                    if(ship&&g.SelectedShip.Manual&&!g.SelectedShip.Hold){
                        var dest=g.ToScreen(Chart(District(g.SelectedShip.Target)))/U;
                        DrawLine(c,dest,jade,1.42f,true);DrawArc(dest,9,0,Tau,24,paper,2,true);
                    }
                    DrawSetTransform(c,0,new Vector2(g.zoom,g.zoom*S));
                    DrawArc(Vector2.Zero,radius,.27f,PI-.27f,40,brass,2,true);
                    DrawSetTransform(Vector2.Zero,0,Vector2.One*U);
                    FrameBox(13,H-96,518,83);
                    Text(g.SelectedName,30,H-65,19,paper,true);
                    string info=ship?(g.SelectedShip.Hold?"Anchored":g.SelectedShip.Manual?"Under orders":"Trading at sea"):
                        $"Level {g.port.Tier[g.selected]}    +{g.Rate(g.selected):0.0} {goods[yieldType[g.selected]]}/s";
                    if(g.Armed){
                        float wait=g.SelectedShip.Reload-g.port.Clock;
                        info=g.Ammunition+(wait>0?$"    /    Reload {wait:0.0} s":"    /    Ready");
                    }
                    if(!ship&&g.port.Damage.ContainsKey(g.selected))info="Destroyed   /   Production stopped";
                    if(!ship&&g.port.Walls.ContainsKey(g.selected))
                        info=$"Damaged    /    +{g.Rate(g.selected):0.00} {goods[yieldType[g.selected]]}/s";
                    Text(info,30,H-44,13,jade);
                    Text(g.Armed?"Right-click land target or open water":ship?"Right-click open water to sail":professions[g.selected],30,H-27,12,brass);
                    FrameBox(263,H-81,124,53);
                    int tier=ship?0:g.port.Tier[g.selected];
                    Text(ship?"T    Trade":tier==3?"Maximum":"U    Improve",265,H-58,13,paper,false,120);
                    if(ship||tier==3)Text(ship?"Automatic route":"Level 3",265,H-40,11,brass,false,120);
                    else{
                        Resource(0,279,H-44);Text((110*tier).ToString(),293,H-40,12,brass);
                        Resource(2,337,H-44);Text((35*tier).ToString(),353,H-40,12,jade);
                    }
                    FrameBox(393,H-81,123,53,true);
                    Text("I    Inspect",394,H-50,14,paper,false,121);
                }
                if(g.noteTime>0||g.paused){
                    float nx=Max(g.selected<0?403:539,W*.5f-173);
                    FrameBox(nx,H-107,346,43);
                    Text(g.noteTime>0?g.note:"Paused    /    Space to resume",nx+1,H-80,14,paper,false,344);
                }
                if(g.stats){
                    FrameBox(13,73,260,34);Text($"{Engine.GetFramesPerSecond():0} FPS     /     {g.port.Fleet.Count} ships     /     "+(g.economy?"Economy":"Full detail"),28,95,13,jade);
                }
                if(g.help){
                    DrawRect(new(0,0,W,H),C("03101397"));
                    float x=W/2-289,y=H/2-218;
                    FrameBox(x,y,578,436);Badge(x+42,y+44);
                    Text("The trading ports",x+78,y+53,24,paper,true);
                    string[] lines=[
                        "1  /  2  /  3       Change port. Each city keeps its own treasury and fleet.",
                        "Select a building to see its output. U pays for improvements.",
                        "N launches a new ship for 130 crowns and 140 supplies.",
                        "Select a ship and right-click open water to set a course.",
                        "V  Warship    Y  Buildings    Q  Customs    Z  Tower    L  Restore",
                        "I or double-click opens the model viewer. Esc returns to the city.",
                        "C  City Center       F  Flagship       Home  Overview       R  Reset this port",
                        "Wheel  Zoom        WASD or middle drag  Pan        Space  Pause",
                        "G  Graphics       E  Economy      F2  Hide UI      F11  Fullscreen      P  FPS",
                        "B  Carrier     O  Sea chart     X  Stop     J  Follow jet     K  Restart flight",
                        "X  Stop selected ship      T  Trade      Select carrier to order deep water",
                    "Hold Alt  Building names        M  Sound        Alt+F4  Exit"];
                    for(int i=0;i<lines.Length;i++)Text(lines[i],x+32,y+91+i*27,14,i<5?paper:jade);
                    Text("H or click to return",x,y+417,14,brass,false,578);
                }
            }
        }
    }
}
