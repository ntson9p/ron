using Godot;
using System;
using System.Linq;
using static Farwater.Shape;
using System.Collections.Generic;
using static System.MathF;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        enum Option {Reflection, Ripples, Glints, Focus, Daylight, Glow, Edge, Evening, AntiAlias, Clouds, Shadows, Sorties, BreachLight}
        const int EcoPreset=13,FullPreset=14;
        static readonly string[] labels=["Water reflections","Ship ripples","Sun on waves","Depth of field","Daylight contrast","Highlight bloom","Vignette","Sunset lighting","2× anti-aliasing","Drifting clouds","Cloud shadows","Carrier battle","Breach sunlight"];
        static readonly string[] info=["Ships and the shoreline","Expanding wakes","Moving highlights","Focus at screen center","Shadows and color","Soft light spill","Darken frame edges","Warm late-day tones","Smooth geometry","Wind and sunlit mist","Shade land, roofs and sea","Port Azure only","Relight broken buildings"];
        static readonly bool[] defaults=[true,true,true,true,true,true,true,false,true,true,true,true,true];
        readonly bool[] settings=(bool[])defaults.Clone();
        bool On(Option opt)=>settings[(int)opt];
        bool panel;
        const string ConfigFileName="user://harbor-lens.cfg";
        ShaderMaterial depthMat,finishMat;
        MeshInstance3D depthPass;
        ColorRect colorPass;
        SubViewport mirror;
        Batch rings;
        readonly record struct Ring(Vector3 Pos,float Born,float Course,int Type);
        readonly List<Ring> ripples=new();
        void SetupLens(){
            var config=new ConfigFile();
            if(!automated&&config.Load(ConfigFileName)==Error.Ok)
                for(int i=0;i<settings.Length;i++)settings[i]=config.GetValue("effects",((Option)i).ToString(),settings[i]).AsBool();
            if(args.Contains("--economy"))Preset(false);
            if(args.Contains("--baked-only"))settings[(int)Option.BreachLight]=false;
            if(args.Contains("--clear"))settings[(int)Option.Sorties]=false;
            mirror=new SubViewport{Name="SeaMirror",Size=new(832,468),TransparentBg=true,
                RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled,HandleInputLocally=false};
            app.AddChild(mirror);
            var b=new Basis(Vector3.Right,Tilt);
            mirrorCamera=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Near=1,Far=7400,Size=936,CullMask=4,Current=true,
                Transform=new(b,P(new(832,468))+b.Z*2050)};
            mirror.AddChild(mirrorCamera);
            sea.SetShaderParameter("mirror",mirror.GetTexture());
            InitWeather();
            rings=new(app,Card(Mat("tide/ripple"),true),140,"Ripple trails");
            depthMat=Mat("tide/optics");depthMat.RenderPriority=-127;
            var quad=Card(depthMat);quad.Size=new(2,2);
            depthPass=app.Put(quad,"Focus",Transform3D.Identity);depthPass.Layers=3;
            depthPass.ExtraCullMargin=9500;
            finishMat=Mat("tide/finish");
            var layer=new CanvasLayer{Layer=1};
            app.AddChild(layer);
            colorPass=new ColorRect{Material=finishMat,MouseFilter=Control.MouseFilterEnum.Ignore};
            layer.AddChild(colorPass);colorPass.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            Quality();
        }
        void Preset(bool full){
            for(int i=0;i<settings.Length;i++)
                if(i!=(int)Option.Sorties)settings[i]=full?defaults[i]:i==(int)Option.Ripples;
        }
        void Change(int index){
            if(index==EcoPreset||index==FullPreset)Preset(index==FullPreset);
            else settings[index]=!settings[index];
            if(!automated){
                var config=new ConfigFile();
                for(int i=0;i<settings.Length;i++)config.SetValue("effects",((Option)i).ToString(),settings[i]);
                if(config.Save(ConfigFileName)!=Error.Ok)Notice("Could not save graphics options");
            }
            Quality();
            if(index==(int)Option.Sorties&&age==2){
                ResetView();RestartAir();
            }
        }
        void Quality(){
            sunDirty=true;
            economy=!On(Option.AntiAlias);
            app.GetViewport().Msaa3D=economy?Viewport.Msaa.Disabled:Viewport.Msaa.Msaa2X;
            sea.SetShaderParameter("reflect_sea",On(Option.Reflection));
            sea.SetShaderParameter("sparkle",On(Option.Glints));
            if(!On(Option.Ripples))ripples.Clear();
            depthPass.Visible=On(Option.Focus);
            finishMat.SetShaderParameter("grade",On(Option.Daylight));
            finishMat.SetShaderParameter("bloom",On(Option.Glow));
            finishMat.SetShaderParameter("vignette",On(Option.Edge));
            finishMat.SetShaderParameter("sunset",On(Option.Evening));
            colorPass.Visible=On(Option.Daylight)||On(Option.Glow)||On(Option.Edge)||On(Option.Evening);
        }
        Camera3D mirrorCamera;
        void Lens(){
            if(On(Option.Focus)){
                float plane=1950;
                if(inspect)plane=1900;
                else if(tracking==2)plane-=ScreenPlane.Z.Dot(air.Jets[air.Lead].Pose.Origin-P(focus));
                else if(tracking==1)plane-=DeckHeight/S;
                else if(zoom>2){
                    float nearest=85;
                    if(SelectedShip!=null)plane-=19/S;
                    foreach(var id in Plans.Keys){
                        var center=sites[id].Center;
                        float distance=Chart(center).DistanceTo(focus);
                        if(distance>=nearest||id>=30&&distance>45)continue;
                        nearest=distance;
                        plane=1950-ScreenPlane.Z.Dot(center-P(focus))-(id>=30?8:17);
                    }
                }
                else if(SelectedShip!=null)plane-=19/S;
                depthMat.SetShaderParameter("plane",plane);
                depthMat.SetShaderParameter("extent",eye.Size*(inspect?1.4f:tracking==2?.88f:tracking==1?1.55f:1.32f));
            }
            // A half-resolution view below the water plane shares mesh instances with the main camera.
            mirror.RenderTargetUpdateMode=!inspect&&On(Option.Reflection)?SubViewport.UpdateMode.Always:SubViewport.UpdateMode.Disabled;
            if(!inspect&&On(Option.Reflection)){
                float height=Max(536,eye.Size*1.18f);
                Vector2 area=new(height*16/9,height);
                mirrorCamera.Size=height;
                mirrorCamera.Position=P(focus)+mirrorCamera.Basis.Z*3100;
                sea.SetShaderParameter("mirror_rect",new Vector4(focus.X-area.X/2,focus.Y-area.Y/2,area.X,area.Y));
            }
        }
        void Spread(Ship s){
            if(!On(Option.Ripples)||s.Hold||port.Clock<s.NextWave)return;
            s.NextWave=port.Clock+.31f;
            var p=District(s.Pos)-Yaw(s.Course).X*(64-16*s.Type);
            ripples.Add(new(p+Vector3.Up*.18f,port.Clock,s.Course,s.Type));
        }
        void DrawWaves(){
            for(int i=ripples.Count-1;i>=0;i--){
                var r=ripples[i];
                float u=(port.Clock-r.Born)/3.72f;
                if(u>=1){ripples.RemoveAt(i);continue;}
                float size=(.86f-.12f*r.Type)*(26+144*u);
                rings.Add(new(Yaw(r.Course)*Basis.FromScale(new(size*.75f,1,size)),r.Pos),
                    Colors.White,new Color(u,r.Pos.X,0,0));
            }
            rings.Flush();
        }
        internal partial class TideHud
        {
            internal void ClickPanel(Vector2 pos){
                var p=pos/U-new Vector2(W/2-248,H/2-342);
                if(p.X<0||p.X>496||p.Y<0||p.Y>684||p.Y<62&&p.X>429){Game.panel=false;return;}
                if(p.Y>=76&&p.Y<76+41*labels.Length){
                    int i=(int)(p.Y-76)/41;
                    Game.Change(i);
                }else if(p.Y>620&&p.Y<666)Game.Change(p.X<248?EcoPreset:FullPreset);
            }
            void DrawPanel(){
                DrawRect(new(0,0,W,H),C("040d166d"));
                float x=W/2-248,y=H/2-342;
                FrameBox(x,y,496,684);
                Text("Graphics & flight",x+24,y+40,24,paper,true);
                Text("G   /   Esc",x+406,y+37,14,brass);
                Text("Applies immediately     ·     Saved on this PC",x+25,y+62,13,jade);
                for(int i=0;i<labels.Length;i++){
                    float v=y+76+41*i;
                    bool on=Game.settings[i];
                    if(new Rect2(x,v,496,41).HasPoint(Game.mouse/U))DrawRect(new(x+9,v,478,41),C("305157"));
                    Line(x+19,v,x+476,v,C("59707488"));
                    Text(labels[i],x+24,v+27,15,paper);
                    Text(info[i],x+193,v+27,13,jade);
                    DrawRect(new(x+402,v+9,67,27),on?C("31766d"):C("293c41"));
                    Text(on?"ON":"OFF",x+402,v+28,12,on?paper:faint,false,67);
                }
                y+=88;
                FrameBox(x+19,y+533,223,44);
                Text("Economy",x+19,y+561,15,paper,false,223);
                FrameBox(x+252,y+533,223,44,true);
                Text("Full detail",x+252,y+561,15,paper,false,223);
            }
        }
    }
}
