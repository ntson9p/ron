using Godot;
using System;
using System.Collections.Generic;
using static Farwater.Shape;
using static System.MathF;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        static readonly Vector2 SeaSize=new(2944,1656);
        float MinZoom=>FleetAction?1560/SeaSize.X:1;
        Vector2 MapSize=>FleetAction?SeaSize:MapCenter*2;
        const float Cruise=104;
        class Navigation
        {
            public Vector3 Origin=HomePort,Target=HomePort;
            public float Heading=DeckAngle,Speed,WaveAt,Turn;
            public bool Sailing,Braking,Departed;
        }
        Navigation nav=>port.Bridge;
        Vector3 deckOrigin=>nav.Origin;
        Basis deckBasis=>Yaw(nav.Heading);
        Vector3 Deck(float x,float z,float y=DeckHeight)=>deckOrigin+deckBasis*new Vector3(x,y,z);
        bool helm;
        void ChartView(){
            if(inspect)Inspect();
            selected=-1;helm=true;pan=help=false;tracking=0;
            zoom=goal=MinZoom;focus=SeaSize*.5f;
        }
        static float MinimumChannel(float x)=>Max(932,604+.26f*(Abs(x)-280));
        static bool OpenSea(Vector2 map){
            var p=Local(P(map));
            return map.X>=258&&map.X<=SeaSize.X-258&&map.Y>=148&&map.Y<=SeaSize.Y-148&&p.Y>=MinimumChannel(p.X);
        }
        void OrderCarrier(Vector2 map){
            if(!FleetAction)return;
            if(!OpenSea(map)){
                Notice("Choose deeper water inside the chart");return;
            }
            var target=P(map);
            if(target.DistanceTo(deckOrigin)<9){StopCarrier();return;}
            nav.Target=target;nav.Sailing=true;nav.Braking=false;
            app.Chime(.82f);
        }
        void StopCarrier(){
            if(!nav.Sailing)return;
            nav.Braking=true;
        }
        void Steam(float dt){
            if(!nav.Sailing)return;
            nav.Departed=true;
            var offset=nav.Target-deckOrigin;
            var distance=offset.Length();
            var desired=Atan2(offset.Z,offset.X);
            float error=Mathf.AngleDifference(nav.Heading,desired);
            float turn=nav.Braking?0:Math.Clamp(error*1.85f,-.5f,.5f);
            nav.Turn=Mathf.MoveToward(nav.Turn,turn,dt*.77f);
            nav.Heading+=Math.Clamp(nav.Turn*dt,-Abs(error),Abs(error));
            float pace=Min(Cruise,Sqrt(distance*52))*Max(0,Cos(error)*1.23f-.23f);
            nav.Speed=Mathf.MoveToward(nav.Speed,nav.Braking?0:pace,dt*(pace<nav.Speed||nav.Braking?38:22));
            var along=deckBasis.X;
            float step=Min(distance,nav.Speed*dt);
            var next=deckOrigin+along*step;
            if(OpenSea(Chart(next)))nav.Origin=next;
            else if(!nav.Braking&&Abs(error)<.16f)nav.Origin=deckOrigin.MoveToward(nav.Target,step);
            else nav.Speed=0;
            if(nav.Braking&&nav.Speed<=.01f||nav.Origin.DistanceTo(nav.Target)<2){
                if(!nav.Braking)nav.Origin=nav.Target;
                nav.Speed=nav.Turn=0;nav.Sailing=nav.Braking=false;
            }
            if(port.Clock>=nav.WaveAt&&nav.Speed>4&&On(Option.Ripples)){
                nav.WaveAt=port.Clock+.16f;
                foreach(int side in new[]{-1,1})ripples.Add(new Ring(Deck(-197,side*22,.32f),port.Clock,nav.Heading,-3));
            }
        }
        void PositionHull(){
            air.Hull.Transform=new(deckBasis,deckOrigin);
            air.Wash.Visible=On(Option.Ripples)&&nav.Speed>1;
            if(air.Wash.Visible){
                air.Froth.SetShaderParameter("clock",port.Clock);
                air.Froth.SetShaderParameter("power",nav.Speed/Cruise);
            }
        }
        internal partial class TideHud
        {
            Rect2 Mini=>new(W-266,71,253,142);
            Vector2 Plot(Vector2 coord)=>Mini.Position+coord/SeaSize*Mini.Size;
            internal bool RouteClick(Vector2 pixel,MouseButton button){
                var g=Game;
                var p=pixel/U;
                if(!g.FleetAction||!g.helm||g.hidden||g.zoom<.61f||!Mini.HasPoint(p))return false;
                var dest=(p-Mini.Position)/Mini.Size*SeaSize;
                if(button==MouseButton.Right)g.OrderCarrier(dest);
                else if(button==MouseButton.Left){
                    g.tracking=0;g.focus=dest;g.goal=g.zoom=Max(1.14f,g.zoom);
                }
                return true;
            }
            void Bridge(){
                var g=Game;var ship=g.nav;
                var pos=Chart(g.deckOrigin);
                Vector2 Pixel(Vector2 m)=>g.ToScreen(m)/U;
                var a=Pixel(pos);
                var target=Chart(ship.Target);var b=Pixel(target);
                float z=g.Scale/U;
                if(ship.Sailing&&!ship.Braking){
                    DrawDashedLine(a,b,C("fff4b4d1"),1.8f,10);
                    DrawArc(b,12,0,Tau,30,paper,2,true);
                    DrawCircle(b,4,brass);
                }
                var axis=new Vector2(g.deckBasis.X.X,g.deckBasis.X.Z);
                for(int i=0;i<56;i++){
                    float angle=Tau*i/56;
                    Vector2 Mark(float v)=>a+(axis*(273*Cos(v))+axis.Orthogonal()*(96*Sin(v)))*new Vector2(z,z*S);
                    DrawLine(Mark(angle),Mark(angle+.082f),C("ffdc84"),1.75f,true);
                }
                void Readout(){
                    string status=ship.Braking?"Slowing":!ship.Sailing?"On station":ship.Speed<2?"Turning":"Under way";
                    FrameBox(13,H-104,386,46,true);
                    Text("CV 72    /    "+status,25,H-84,14,paper);
                    Text(g.tracking==2?g.FlightStatus.Split('·')[0]:g.ApproachStatus,25,H-68,12,jade);
                    FrameBox(306,H-98,86,34);
                    Text("X   Stop",306,H-76,13,brass,false,86);
                }
                if(g.zoom<.61f){
                    var outline=new List<Vector2>();
                    for(int k=0;k<=42;k++){
                        float x=Mathf.Lerp(258,SeaSize.X-258,k/42f);
                        outline.Add(Pixel(new(x,SafeTop(x))));
                    }
                    outline.Add(Pixel(SeaSize-new Vector2(258,148)));
                    outline.Add(Pixel(new(258,SeaSize.Y-148)));
                    outline.Add(outline[0]);
                    DrawPolyline(outline.ToArray(),C("a6eee1aa"),1.55f,true);
                    Text("DEEP WATER     /     RIGHT-CLICK TO SAIL",W*.5f+44,H-101,12,jade);
                    Readout();
                    return;
                }
                Readout();
                var s=Mini;
                FrameBox(s.Position.X-2,s.Position.Y-2,s.Size.X+4,s.Size.Y+4);
                DrawRect(s,C("0f3c50"));
                for(int i=1;i<8;i++){
                    float x=s.Position.X+i*s.Size.X/8;
                    Line(x,s.Position.Y,x,s.End.Y,C("6bb9c22c"));
                }
                for(int i=1;i<5;i++){
                    float y=s.Position.Y+i*s.Size.Y/5;
                    Line(s.Position.X,y,s.End.X,y,C("6bb9c22c"));
                }
                // The chart and the course validator use the same depth contour.
                var edge=new List<Vector2>{s.Position};
                var safe=new List<Vector2>();
                for(int i=0;i<=80;i++){
                    float x=SeaSize.X*i/80;
                    float Coast(float m){var q=Local(P(new(x,m)));return q.Y-Shore(q.X);}
                    float l=0,h=SeaSize.Y;
                    for(int k=0;k<9;k++){float m=(l+h)*.5f;if(Coast(m)<0)l=m;else h=m;}
                    if(h>4)edge.Add(Plot(new(x,h)));
                    if(x<258||x>SeaSize.X-258)continue;
                    safe.Add(Plot(new(x,SafeTop(x))));
                }
                edge.Add(new(edge[^1].X,s.Position.Y));
                DrawColoredPolygon(edge.ToArray(),C("657450"));
                safe.Add(Plot(new(SeaSize.X-258,SeaSize.Y-148)));safe.Add(Plot(new(258,SeaSize.Y-148)));
                safe.Add(safe[0]);DrawPolyline(safe.ToArray(),C("82d5c9be"),1.33f,true);
                foreach(var v in g.port.Fleet)DrawCircle(Plot(Chart(District(v.Pos))),1.62f,paper);
                if(ship.Sailing&&!ship.Braking){
                    DrawLine(Plot(pos),Plot(target),brass,1.42f,true);
                    DrawCircle(Plot(target),3,brass);
                }
                DrawLine(Plot(pos)-axis*8,Plot(pos)+axis*8,brass,4,true);
                DrawCircle(Plot(pos)+axis*8,2.48f,paper);
                var half=g.screen/(g.Scale*2);
                var visible=new Rect2(Plot(g.focus-half),2*half/SeaSize*s.Size).Intersection(s);
                if(visible.HasArea())DrawRect(visible,C("d0f4f4bb"),false,1);
                Text("PORT AZURE",s.Position.X+8,s.Position.Y+19,10,paper);
                Text("RIGHT-CLICK TO SAIL",s.Position.X+115,s.End.Y-21,10,jade);
            }
            static float SafeTop(float x){
                float lo=148,hi=SeaSize.Y-148;
                for(int k=0;k<12;k++){float m=(lo+hi)*.5f;if(OpenSea(new(x,m)))hi=m;else lo=m;}
                return hi;
            }
        }
    }
}
