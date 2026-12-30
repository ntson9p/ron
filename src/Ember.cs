using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace Farwater;
internal partial class Battle
{
    sealed partial class Ember
    {
        readonly Battle app;
        public Ember(Battle scene)=>app=scene;
        Camera3D camera;
        Vector2 focus=new(813.5f,450),last;
        float zoom=1,clock,rate=1;
        bool demo=true,freeze,pan,stats,help;
        int kind,seed=81;
        Vector2 screen=>app.screen;
        float scale=>Min(screen.X/1627,screen.Y/900)*zoom;
        Vector2 WorldPoint(Vector2 p)=>focus+(p-screen*.5f)/scale;
        CanvasLayer ui;
        ColorRect lens;
        ShaderMaterial glass;
        readonly Vector4[] waves=new Vector4[4];
        Label label;
        string output;
        int frame;
        bool stills,film,check;
        public void Start(){
            var args=OS.GetCmdlineUserArgs();
            stills=args.Contains("--ember-stills");film=args.Contains("--ember-film");check=args.Contains("--ember-check");
            if(stills||film||check){
                Engine.MaxFps=0;
                output=args.FirstOrDefault(x=>x.StartsWith("--out="))?[6..]??ProjectSettings.GlobalizePath("user://ember");
                System.IO.Directory.CreateDirectory(output);
            }
            app.GetWindow().Title="Farwater   /   Ember    ·    H for controls";
            app.GetViewport().Msaa3D=Viewport.Msaa.Msaa2X;
            camera=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Current=true,Near=.5f,Far=7000};
            app.AddChild(camera);
            Terrain();Effects();BuildSound();
            ui=new CanvasLayer();app.AddChild(ui);
            glass=Surface("lens");glass.SetShaderParameter("noise_tex",grain);
            lens=new ColorRect{Material=glass,MouseFilter=Control.MouseFilterEnum.Ignore};
            ui.AddChild(lens);lens.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            label=new Label{Position=new(22,20),MouseFilter=Control.MouseFilterEnum.Ignore};
            label.AddThemeColorOverride("font_color",new Color("ffebc9"));
            label.AddThemeColorOverride("font_shadow_color",new Color("281a11"));
            label.AddThemeColorOverride("font_outline_color",new Color(0,0,0,.74f));
            label.AddThemeConstantOverride("outline_size",6);ui.AddChild(label);
            Reset(true);Draw();
            if(film)Soundtrack();
        }
        void Reset(bool sequence){
            bursts.Clear();
            demo=sequence;clock=0;freeze=false;
            if(!sequence)return;
            void Cue(float time,int type,float x,float y,float size,int hash,bool flip=false)=>
                bursts.Add(new(OnGround(x,y),time,type,size,hash,flip));
            Cue(.89f,0,1101,875,366,622,true);
            Cue(2.07f,0,541,392,697,177);
            Cue(2.44f,2,1181,260,536,116);
            Cue(2.64f,1,416,157,542,511);
            Cue(4.42f,2,493,481,391,731,true);
            Cue(5.39f,1,1016,542,504,419,true);
            Cue(6.44f,0,767,362,596,579);
        }
        void Boom(int type){
            app.PlaySound(type,-1,1);
        }
        void Fire(Vector2 map,int type){
            if(demo){bursts.RemoveAll(v=>v.Time>clock);demo=false;}
            if(bursts.Count>=10)bursts.RemoveAt(0);
            int id=++seed;
            var hit=Contact(map);
            bursts.Add(new(hit,clock,type,(type==0?610:type==1?507:412)*(.96f+.09f*Sin(seed*4.33f)),id,id%2==0));
            freeze=false;Boom(type);
        }
        void Home(){focus=new(813.5f,450);zoom=1;}
        void Step(float dt){
            if(demo)foreach(float t in shots)if(clock<t&&clock+dt>=t)app.PlaySound(3,-1,1);
            foreach(var b in bursts)if(clock<b.Time&&clock+dt>=b.Time)Boom(b.Style);
            clock+=dt;
            if(demo&&clock>=11.8f)Reset(true);
        }
        public void Handle(InputEvent ev){
            if(output!=null||camera==null)return;
            if(ev is InputEventKey k&&k.Pressed&&!k.Echo){
                switch(k.Keycode){
                    case Key.Key1:kind=0;break;
                    case Key.Key2:kind=1;break;
                    case Key.Key3:kind=2;break;
                    case Key.R:Home();Reset(true);break;
                    case Key.C:Reset(false);break;
                    case Key.Space:freeze=!freeze;break;
                    case Key.Tab:rate=rate==1?.22f:1;break;
                    case Key.Period:freeze=true;Step(1/60f);break;
                    case Key.Home:Home();break;
                    case Key.H:help=!help;break;
                    case Key.P:stats=!stats;break;
                    case Key.G:lens.Visible=!lens.Visible;break;
                    case Key.M:app.muted=!app.muted;app.StopVoices();break;
                    case Key.Escape:if(help)help=false;else app.FinishGame();break;
                }
            }
            if(ev is InputEventMouseMotion motion&&pan){focus-=(motion.Position-last)/scale;last=motion.Position;}
            if(ev is not InputEventMouseButton b)return;
            if(b.ButtonIndex==MouseButton.Middle){pan=b.Pressed;last=b.Position;}
            if(!b.Pressed)return;
            var at=WorldPoint(b.Position);
            if(b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown){
                zoom=Math.Clamp(zoom*(b.ButtonIndex==MouseButton.WheelUp?1.16f:1/1.16f),1,3.4f);
                focus+=at-WorldPoint(b.Position);
            }else if(b.ButtonIndex is MouseButton.Left or MouseButton.Right)Fire(at,b.ButtonIndex==MouseButton.Right?1:kind);
        }
        void Draw(){
            var half=screen/(scale*2);
            var limit=(new Vector2(813.5f,450)-half).Max(Vector2.Zero);
            var center=new Vector2(813.5f,450);
            focus=center+(focus-center).Clamp(-limit,limit);
            camera.Size=screen.Y/scale;
            camera.Transform=new(Eye,OnGround(focus.X,focus.Y)+Eye.Z*3320);
            DrawFx();
            Array.Clear(waves);
            int count=0;
            for(int i=bursts.Count-1;i>=0&&count<4;i--){
                var burst=bursts[i];float age=clock-burst.Time;
                if(age<0||age>1.27f)continue;
                var pos=(Map(burst.At)-focus)*scale/screen+Vector2.One*.5f;
                waves[count++]=new(pos.X,pos.Y,burst.Width*scale,age);
            }
            glass.SetShaderParameter("pulse",waves);
            label.Visible=stats||help;
            if(label.Visible){
                string mode=kind==0?"Sand column":kind==1?"Fuel fire":"Masonry burst";
                label.Text=$"EMBER    /    {(demo?"Sequence":mode)}    {clock:0.00} s    {(freeze?"Paused":rate==1?"1×":"0.22×")}   {Engine.GetFramesPerSecond():0} fps";
                if(help)label.Text+="\n\n1   Sand        2   Fuel        3   Masonry\nLeft click   Detonate        Right click   Fuel\nC   Clear        R   Replay        Space   Pause\nTab   Slow motion        .   Advance one step\nWheel   Zoom        Middle drag   Pan        Home   Reset view\nG   Lens effects       M   Sound       P   Performance\nH   Close guide        Esc   Exit";
            }
        }
        public void Frame(float dt){
            try{
                if(output!=null){Trial();return;}
                if(!freeze)Step(Min(.09f,dt)*rate);
                Draw();
            }catch(Exception ex){GD.PushError(ex.ToString());app.GetTree().Quit(1);}
        }
        void Capture(string name){
            using var im=app.GetViewport().GetTexture().GetImage();
            if(im.SavePng(System.IO.Path.Combine(output,name+".png"))!=Error.Ok)throw new InvalidOperationException(name);
            if(!film)GD.Print(name+" "+im.GetSize());
        }
        readonly float[] stops=[0,1.99f,2.42f,2.79f,2.86f,3.29f,4.12f,5.57f,6.06f,6.87f,10.8f];
        readonly List<double> times=new();
        ulong then;
        void Trial(){
            frame++;
            if(frame<6){Draw();return;}
            int i=frame-6;
            if(stills||film){
                if(i>0)Capture(film?$"shot{i-1:0000}":$"scene{i-1:00}");
                if(i>=(film?354:stops.Length)){app.FinishGame();return;}
                clock=film?i/30f:stops[i];Draw();return;
            }
            void Verify(bool ok,string message){
                if(!ok)throw new InvalidOperationException(message);
                GD.Print("PASS "+message);
            }
            if(i==0){
                Verify(bursts.Count==7&&clouds.Length==3,"sequence and volumes");
                Verify(Contact(new(1199,341)).Y>95,"rooftop pick");
                Verify(Contact(new(820,340)).Y<3,"road pick");
                Verify(WorldPoint(screen/2).DistanceTo(focus)<.1f,"camera");
            }
            if(i>=30&&i<384)times.Add((Time.GetTicksUsec()-then)/1000d);
            then=Time.GetTicksUsec();
            if(i<384){clock=Max(0,(i-29)/30f);Draw();return;}
            if(i==384){
                var sorted=times.Order().ToArray();
                System.IO.File.WriteAllLines(System.IO.Path.Combine(output,"frames.csv"),times.Select(v=>FormattableString.Invariant($"{v:F4}")));
                GD.Print($"Ember {screen} {times.Count} frames {1000/times.Average():F1} fps, p95 {sorted[(int)(times.Count*.95)]:F2} ms");
                Reset(false);
                for(int j=0;j<15;j++)Fire(new(270+j*78,350+90*Sin(j)),j%3);
                Verify(bursts.Count==10,"bounded burst history");clock=.4f;
            }
            if(i==389){Reset(false);Fire(new(1199,341),2);clock=.28f;zoom=1.9f;focus=new(1120,358);}
            if(i==391)Capture("roof");
            if(i==393){clock=6;Draw();Verify(clouds.All(m=>m.Node.Multimesh.VisibleInstanceCount==0),"spent clouds released");}
            if(i==394){
                // Exercise the actual transforms, including a raised impact.
                // Two equally drifting cards would pass a mirror-only check.
                var hit=new Vector3(507,37,241);
                for(int style=0;style<3;style++){
                    bool anchored=true;
                    foreach(bool flip in new[]{false,true}){
                        Reset(false);
                        bursts.Add(new(hit,0,style,500,81,flip));
                        float cell=0;
                        foreach(float dt in new[]{.13f,1/30f,.22f/60,.65f,1f,1.2f,.8f}){
                            Step(dt);Draw();
                            var main=clouds[style].Node.Multimesh;
                            var shadow=shadows[style].Node.Multimesh;
                            float sample=main.GetInstanceCustomData(0).R;
                            anchored&=main.VisibleInstanceCount>0&&shadow.VisibleInstanceCount>0&&sample>cell;
                            anchored&=Abs(main.GetInstanceTransform(0).Origin.X-hit.X)<.01f;
                            anchored&=Abs(shadow.GetInstanceTransform(0).Origin.X-hit.X-hit.Y*.43f)<.01f;
                            for(int j=1;j<main.VisibleInstanceCount;j++)
                                anchored&=Abs(main.GetInstanceTransform(j).Origin.X-hit.X)<=30;
                            cell=sample;
                        }
                    }
                    Verify(anchored,$"effect {style} advances with fixed smoke and shadow origins");
                }
            }
            if(i==395){Home();Reset(true);Verify(demo&&clock==0&&bursts.Count==7,"replay");GD.Print("ALL EMBER CHECKS PASSED");app.FinishGame();return;}
            Draw();
        }
    }
}
