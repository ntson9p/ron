using Godot;
using System;
using System.Linq;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;

internal partial class Battle
{
    internal partial class Hud
    {
        static readonly Color Azure=C("7acdea"), Copper=C("f7936e"), Bright=C("ffcb80"), Dull=C("69787b"), Carbon=C("10171a");
        static readonly string[] Letters=["A","B","C"];
        static readonly string[] Branch=["Lancers","Titans","Air wing"];
        internal bool OverPanel(Vector2 p)
        {
            if(Chart.HasPoint(p))return false;
            return new Rect2(13,12,212,56).HasPoint(p) || new Rect2(W/2-201,9,402,76).HasPoint(p)
                || new Rect2(W-262,12,249,42).HasPoint(p) || new Rect2(W/2-221,H-105,442,94).HasPoint(p)
                || new Rect2(W-239,H-105,226,94).HasPoint(p) || new Rect2(12,H-184,170,173).HasPoint(p)
                || new Rect2(179,H-136,42,112).HasPoint(p) || (Game.stats && new Rect2(W-269,64,256,154).HasPoint(p));
        }
        Color House(int i)=>i==0?Azure:i==1?Copper:C("dfd4b8");
        void Brass(Rect2 r)
        {
            DrawRect(new Rect2(r.Position+new Vector2(0,3),r.Size).Grow(2),C("0207076b"));
            DrawRect(r,C("101a1ef5"));
            DrawRect(r,C("637273"),false,1);
            DrawLine(r.Position,r.Position+Vector2.Right*Min(r.Size.X*.16f,38),Bright,2);
        }
        void Caption(string label,float x,float y,int pt,Color tint,bool serif=false,float width=-1)
        {
            Words(label,x+1,y+1,pt,C("020407"),false,width);
            Words(label,x,y,pt,tint,false,width);
        }
        void Portrait(Rect2 r,int id, Color tint)
        {
            // Silhouette badges remain readable at the native 60 px command size.
            var p=r.GetCenter();float u=r.Size.X/60;
            var col=(id<3?C("c0e0e9"):Bright)*tint;
            DrawRect(r,C("263439"));DrawRect(r,C("48585d"),false,1);
            Vector2 V(float x,float y)=>p+new Vector2(x,y)*u;
            void Box(float x,float y,float w,float h,Color c)=>DrawRect(new(V(x,y),new Vector2(w,h)*u),c);
            void Stroke(float x,float y,float a,float b,float w)=>DrawLine(V(x,y),V(a,b),col,w*u,true);
            if(id<2){
                Box(-8,-12,16,14,col);Box(-6,-9,12,3,Carbon);
                foreach(int k in new[]{-1,1}){
                    float a=id==0?10:14;
                    Box(k*a-4,-10,8,9,col);Stroke(k*a,0,k*(a+2),8,4);
                    Stroke(k*4,4,k*8,9,5);Stroke(k*8,8,k*6,15,4);
                    Box(k*6-3,14,6,3,col);
                    if(id==1)Box(k*14-5,-16,10,4,col);
                }
            }else if(id==2){
                DrawColoredPolygon([V(0,-20),V(5,-5),V(20,6),V(20,10),V(4,6),V(5,12),V(9,17),V(0,14),V(-9,17),V(-5,12),V(-4,6),V(-20,10),V(-20,6),V(-5,-5)],col);
            }else if(id==3){
                DrawColoredPolygon([V(0,-18),V(12,-18),V(2,-3),V(11,-3),V(-9,20),V(-3,3),V(-12,3)],col);
            }else if(id==4){
                DrawArc(p,14*u,0,Tau,40,col,2*u,true);
                foreach(int k in new[]{-1,1}){Stroke(0,7*k,0,19*k,2);Stroke(7*k,0,19*k,0,2);}
                DrawCircle(p,3*u,col);
            }else{
                for(int j=0;j<3;j++)foreach(int k in new[]{-1,1})Stroke(0,-14+j*10,14*k,-6+j*10,4);
            }
        }
        bool Hit(Rect2 r,Key key,string info)
        {
            buttons.Add((r,key));
            if(!r.HasPoint(Game.mouse))return false;
            tip=info; return true;
        }
        void TextKey(Rect2 r,string name,Key key,string description,bool state=false)
        {
            bool hover=Hit(r,key,description);
            if(state||hover){DrawRect(r,C("364153"));DrawRect(r,Dull,false);}
            Caption(name,r.Position.X,r.GetCenter().Y+4.5f,13,hover||state?Bright:white,false,r.Size.X);
        }
        void UnitKey(float x,float y,int id,Key key,string label,string counts,string desc,bool active,float progress=1)
        {
            Rect2 rect=new(x,y,60,60);
            bool highlight=Hit(rect.Grow(2),key,desc);
            Portrait(rect,id,progress<1?C("766e65"):Colors.White);
            if(progress<1){
                DrawRect(new(x+3,y+54,54*progress,3),Bright);
                Caption(Ceiling(progress<1?(1-progress)*(id==4?22:id==3?6:14):0)+"s",x,y+37,17,white,false,60);
            }
            if(active || highlight)DrawRect(rect.Grow(1),highlight?Bright:Azure,false,2);
            Rect2 badge=new(x-2,y-2,18,17);
            DrawRect(badge,Carbon); DrawRect(badge,Dull,false);
            Caption(key.ToString().Replace("Key",""),x-2,y+11,11,Bright,false,18);
            if(counts.Length>0)
            {
                DrawRect(new(x+29,y+44,31,16),C("080d15e8"));
                Caption(counts,x+28,y+56,11,white,false,31);
            }
            Caption(label,x-5,y+75,12,active?Azure:highlight?Bright:light,false,70);
        }
        void Banner(float cx,float top,float scale,string letter,int post,bool shadow=false)
        {
            var g=Game;
            Color flagColor=g.owners[post] switch{0=>C("17498c"),1=>C("932e23"),_=>C("393635")};
            Vector2[] hull=[new(-15,0),new(15,0),new(15,27),new(0,35),new(-15,27),new(-15,0)];
            for(int i=0;i<hull.Length;i++)hull[i]=hull[i]*scale+new Vector2(cx,top);
            if(shadow)DrawCircle(new(cx,top+13*scale),16*scale,C("03101a8a"));
            DrawColoredPolygon(hull,flagColor);
            DrawPolyline(hull,Dull,1.5f,true);
            float capture=g.occupation[post];
            if(Abs(capture)>.001f)
            {
                DrawRect(new(cx-14*scale,top+1,28*scale*Abs(capture),2.7f),capture>0?Azure:Copper);
            }
            Caption(letter,cx-15*scale,top+22*scale,(int)(17*scale),Bright,true,30*scale);
        }
        void CampaignHead()
        {
            var g=Game; int tick=(int)g.time;
            Brass(new(14,13,210,54));
            Portrait(new(22,19,42,42),1,White());
            Caption("IRON MERIDIAN",74,39,17,white);
            Caption("WESTERN GUARD",75,55,10,Azure);
            float mid=W*.5f;
            float left=mid-200;
            Brass(new(left,10,400,52));
            for(int side=0;side<2;side++)
            {
                float x=side==0?left+10:left+270;
                float px=x+(side==0?0:61);
                float size=g.points[side]*1.16f;
                Caption(((int)g.points[side]).ToString(),px,43,24,House(side),true,56);
                Caption(side==0?"WEST":"EAST",x+(side==0?51:7),39,12,white,false,57);
                DrawRect(new(x,49,116,4),C("38322d"));
                DrawRect(new(x+(side==0?0:116-size),49,size,4),House(side));
            }
            for(int i=0;i<3;i++)
            {
                float x=mid+(i-1)*39;
                bool over=Hit(new(x-18,14,36,42),(Key)((long)Key.Key4+i),
                    g.posts[i]+(g.chosen.Count==0?"   •   View crossing":"   •   Send selected units"));
                Banner(x,18,over?1.1f:.985f,Letters[i],i);
            }
            DrawRect(new(mid-126,63,252,21),C("101721ec"));
            Caption("Hold crossings   •   First to 100 wins",mid-126,78,12,Bright,false,252);
            float r=W-261;
            Brass(new(r,13,247,40));
            Caption($"{tick/60:00}:{tick%60:00}",r+7,39,16,white,true,62);
            TextKey(new(r+72,18,36,29),g.pace.ToString("0.#")+"×",Key.Tab,"Tab   •   Change game speed",g.pace!=1);
            TextKey(new(r+108,18,56,29),g.paused?"Play":"Pause",Key.Space,"Space   •   Pause or resume",g.paused);
            TextKey(new(r+164,18,40,29),g.muted?"Off":"SFX",Key.M,"M   •   Toggle sound");
            TextKey(new(r+204,18,34,29),"?",Key.H,"H   •   Open field manual");
            for(int i=0;i<3;i++)
            {
                var loc=g.Project(GroundForFlag(i));
                if(loc.Y<8 || loc.Y>H-99 || loc.X<30 || loc.X>W-30)continue;
                float top=loc.Y-34;
                if(top<88 && Abs(loc.X-mid)<216)
                {
                    // Keep the flag visible beside its pole when it meets the score panel.
                    loc.X+=29;
                    top=Max(top,Abs(loc.X-mid)<143?88:66);
                }
                top=Max(top,4);
                if(!g.targeting)Hit(new(loc.X-13,top,26,28),(Key)((long)Key.Key4+i),
                    g.posts[i]+(g.chosen.Count==0?"   •   View crossing":"   •   Send selected units"));
                Banner(loc.X,top,.78f,Letters[i],i,true);
            }
        }
        Vector3 GroundForFlag(int i)=>Game.standards[i].Position+Vector3.Up*1.79f;
        void InspectTarget()
        {
            var g=Game;
            if(g.mouse==Vector2.Zero || g.winner>=0 || g.help || g.dragging || g.targeting ||
                g.panning || g.mapDrag || OverPanel(g.mouse) || Chart.HasPoint(g.mouse))return;
            var u=g.Pick(g.mouse,1)??g.Pick(g.mouse,0);
            Color color; Vector2 p; float health;
            if(u!=null)
            {
                if(u.Selected)return;
                p=g.Project(u.Pos)-new Vector2(0,Max(17,g.orderScale*(u.Kind==0?2.79f:u.Kind==1?5.53f:2.8f)));
                color=House(u.Team); health=u.Hp/u.MaxHp;
                Ring(g.Project(u.Pos),g.orderScale*(u.Kind==0?.85f:u.Kind==1?2.55f:3.3f),color);
            }
            else
            {
                var b=g.PickSite(g.mouse);
                if(b==null)return;
                p=g.Project(g.Ground(b.Pos))-new Vector2(0,g.orderScale*b.Width*.79f);
                color=House(b.Team);health=b.Hp/965;
                DrawRect(new(p.X-63,p.Y-22,126,22),C("0a131cd9"));
                Caption(b.Label,p.X-63,p.Y-6,13,white,false,126);
            }
            DrawRect(new(p.X-26,p.Y,52,5),Carbon);
            DrawRect(new(p.X-25,p.Y+1,50*health,3),color);
        }
        void WarMap()
        {
            int s=151;
            Chart=new(22,H-s-22,s,s);
            Brass(Chart.Grow(8));
            DrawTextureRect(map,Chart,false);
            PaintChart(); DrawTextureRect(dots,Chart,false);
            var extent=Game.Delta(Size*.5f);
            DrawRect(new Rect2(ToChart(Game.focus-extent),extent*2*s/176),white,false,1.4f);
            for(int i=0;i<3;i++){
                Vector2 center=ToChart(Game.Crossing(CrossingZ(i)));
                Dia(center,6,Carbon);Dia(center,4,House(Game.owners[i]));
            }
            Rect2 menu=new(179,H-135,40,110);
            Brass(menu);
            TextKey(new(182,H-130,34,31),"F",Key.F,"F   •   Reconnaissance fog",Game.showFog);
            TextKey(new(182,H-96,34,31),"C",Key.C,"C   •   Track a fighter",Game.follow!=null);
            TextKey(new(182,H-62,34,31),"P",Key.P,"P   •   Performance",Game.stats);
        }
        void OrdersPanel()
        {
            var g=Game;
            float x=W/2-220,y=H-104;
            Brass(new(x,y,440,92));
            for(int i=0;i<3;i++)
            {
                int count=0;
                foreach(var u in g.units)if(u.Alive && u.Team==0 && u.Kind==i)count++;
                UnitKey(x+10+i*70,y+9,i,(Key)((long)Key.Key1+i),Branch[i],count.ToString(),"Select all "+Branch[i].ToLowerInvariant(),
                    g.chosen.Count>0 && g.chosen.TrueForAll(a=>a.Kind==i));
            }
            DrawLine(new(x+219,y+10),new(x+219,y+82),Dull);
            bool any=g.chosen.Count>0;
            Caption(any?g.chosen.Count+" selected":"Field orders",x+234,y+28,18,white,true);
            Caption(any?"Right-click to move or attack":"Drag over blue troops to select",x+234,y+48,12,light);
            TextKey(new(x+226,y+56,91,25),"X   Hold",Key.X,"Stop selected units");
            TextKey(new(x+320,y+56,111,25),"F8   Titan",Key.F8,"Follow a selected or nearby Titan");
            float a=W-238;
            Brass(new(a,y,224,92));
            UnitKey(a+12,y+9,5,Key.Q,"Rally","","Send up to 16 reserves to a crossing",false,Clamp01(1-(g.reservesReady-g.time)/14));
            UnitKey(a+82,y+9,4,Key.G,"Barrage","","Target an artillery salvo",g.targeting,Clamp01(1-(g.supportReady-g.time)/22));
            UnitKey(a+152,y+9,3,Key.V,"Pulse","","Fire a mass laser volley on both sides",false,Clamp01(1-(g.nextVolley-g.time)/6));
        }

        void MissionOverlay()
        {
            var g=Game;
            float x=W/2, y=H/2;
            if(g.winner>=0)
            {
                buttons.Clear();
                DrawRect(new(0,0,W,H),C("070e19aa"));
                Brass(new(x-231,y-131,462,262));
                Portrait(new(x-42,y-113,84,84),g.winner==0?5:4,White());
                Caption(g.winner==0?"Meridian secured":"Meridian lost",x-210,y+6,30,Bright,true,420);
                Caption($"Western Guard   {(int)g.points[0]}     •     {(int)g.points[1]}   Eastern Guard",x-200,y+39,16,white,false,400);
                Button(x-188,y+69,178,"R   New match",Key.R,true,"Restart");
                Button(x+10,y+69,178,"Enter   Free play",Key.Enter,false,"Continue without scoring");
                return;
            }
            if(g.stats)
            {
                float edge=W-268;
                Brass(new(edge,65,254,152));
                Caption($"Performance    {g.currentFps} FPS",edge+15,94,18,Bright,true);
                Caption($"{g.frameMs:0.0} ms    •    {(int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} draws    •    {g.effects.Count} effects",edge+15,117,13,white);
                Caption($"OpenGL    •    {g.units.Count} units    •    {g.sites.Count} sites",edge+15,141,13,light);
                Button(edge+15,163,108,g.economy?"E   Economy":"E   Full",Key.E,g.economy,"Toggle quality");
                Button(edge+130,163,109,g.scaled?"F10   75%":"F10   100%",Key.F10,g.scaled,"Change 3D resolution");
            }
            if(g.targeting)
            {
                Ring(g.mouse,g.orderScale*4.77f,Copper);
                DrawLine(g.mouse-Vector2.Right*11,g.mouse+Vector2.Right*11,white,2);
                DrawLine(g.mouse-Vector2.Down*11,g.mouse+Vector2.Down*11,white,2);
            }
            string note=g.targeting?"Left-click to fire   •   Right-click to cancel":g.paused?"Paused   •   Space to resume":g.toastTime>0?g.toast:"";
            if(note.Length>0)
            {
                DrawRect(new(x-161,H-145,322,30),C("091523ed"));
                Caption(note,x-161,H-125,14,Bright,false,322);
            }
            if(!string.IsNullOrEmpty(tip)){
                float tx=Mathf.Clamp(g.mouse.X-151,10,W-312),ty=g.mouse.Y<H/2?g.mouse.Y+31:g.mouse.Y-50;
                Brass(new(tx,ty,302,34));Caption(tip,tx,ty+22,13,white,false,302);
            }
            if(!g.help)return;
            DrawRect(new(0,0,W,H),C("070e19a8"));
            float l=x-288,t=y-256;
            Brass(new(l,t,576,512));
            Portrait(new(l+23,t+15,66,65),1,White());
            Caption("Iron Meridian",l+106,t+44,25,Bright,true);
            Caption("Keep walkers on a bridge to capture it. Titans count as four.",l+106,t+68,14,white);
            Caption("Each flag earns one point per second. The first army to 100 wins.",l+28,t+106,15,gold);
            string[] rows=["Left drag   /   Shift","Select troops or add to a group","Right-click","Advance, attack or redirect aircraft",
                "1   2   3   /   X","Lancers, Titans, aircraft or hold position","4   5   6","Send to A, B or C. With no selection, visit the bridge.",
                "Q   /   G   /   V","Call reserves, deploy artillery or trigger a laser volley","WASD   /   Wheel","Pan and zoom. Middle drag also pans.",
                "J   /   C   /   Home","Town, aircraft tracking or overview","F   /   B","Fog of war or collapse the building under the pointer",
                "Space   /   Tab","Pause or change speed","P   /   E   /   M","Performance, economy detail or sound",
                "F2  /  F10  /  F11","Hide interface, scale 3D resolution or fullscreen","Esc   /   R","Cancel targeting, deselect or restart the match",
                "F3 – F7   /   F8","Visit the five eras or follow a heavy mech"];
            for(int i=0;i<rows.Length;i+=2){
                Caption(rows[i],l+29,t+144+i*13,14,gold);
                Caption(rows[i+1],l+176,t+144+i*13,14,white);
            }
            Caption("H    •    CLOSE FIELD MANUAL",l,t+484,13,Bright,false,576);
        }
        void CampaignHud()
        {
            Field(); InspectTarget(); CampaignHead(); WarMap(); OrdersPanel(); MissionOverlay();
        }
    }
}
