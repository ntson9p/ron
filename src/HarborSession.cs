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
        PortHud hud;
        bool dragging,scrolling,mapDrag,checking,bench,tour,still;
        Vector2 mouse,origin,mark;
        float markTime;
        int pending=-1;
        string output;
        int frame;
        ulong previous;
        readonly List<double> timings=new();

        public void Start(){
            var args=OS.GetCmdlineUserArgs();
            checking=args.Contains("--check");
            bench=args.Contains("--benchmark");
            tour=args.Contains("--tour");
            still=args.Contains("--catalog");
            models=app.QuayScenario&&!args.Contains("--breakwater");
            app.GetWindow().Title=models?"Farwater  /  North Quay":"Farwater  /  Breakwater";
            if(checking||bench||tour||still){
                output=args.FirstOrDefault(a=>a.StartsWith("--out="))?[6..]??ProjectSettings.GlobalizePath("user://breakwater");
                System.IO.Directory.CreateDirectory(output);
                if(args.Contains("--fullhd")){
                    app.GetWindow().Borderless=true;
                    app.GetWindow().Size=new Vector2I(1920,1080);
                }
                Engine.MaxFps=0;
                DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
                GD.Print(app.GetWindow().Title+"   "+RenderingServer.GetVideoAdapterName());
            }
            cheap=args.Contains("--economy");
            Quality();
            MapSetup();CreateUnits();FinishScene();Restart();
            if(models)BuildStage();
            var layer=new CanvasLayer{Layer=2};
            app.AddChild(layer);
            hud=new PortHud{Game=this,MouseFilter=Control.MouseFilterEnum.Ignore};
            layer.AddChild(hud);
            hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            GD.Print($"Map loaded, {army.Count} units, {faces.Count} depth surfaces, {quayTriangles} structural triangles");
        }
        void Quality(){
            app.GetViewport().Msaa3D=cheap?Viewport.Msaa.Disabled:Viewport.Msaa.Msaa2X;
            if(filter!=null)filter.Visible=!cheap;
        }
        void Capture(string file){
            using var shot=app.GetViewport().GetTexture().GetImage();
            if(shot.SavePng(System.IO.Path.Combine(output,file+".png"))!=Error.Ok)throw new InvalidOperationException("Capture failed");
            GD.Print(file+"  "+shot.GetSize());
        }
        public void Frame(float dt){
            try{
                frame++;
                dt=Min(.091f,dt);
                var now=Time.GetTicksUsec();
                if(bench&&frame>60)timings.Add((now-previous)/1000d);
                previous=now;
                if(bench||checking||tour||still)Diagnostics(ref dt);
                if(app.closing)return;
                uiTime+=dt;
                if(exhibit>=0){
                    spin+=dt;
                    StudioCamera();hud.QueueRedraw();return;
                }
                if(!paused&&!help){carry+=dt;while(carry>=Step&&!paused){Tick(Step);carry-=Step;}}
                if(!tour&&!still&&!bench&&!checking){
                    Vector2 motion=new((Input.IsKeyPressed(Key.D)||Input.IsKeyPressed(Key.Right)?1:0)-(Input.IsKeyPressed(Key.A)||Input.IsKeyPressed(Key.Left)?1:0),
                        (Input.IsKeyPressed(Key.S)||Input.IsKeyPressed(Key.Down)?1:0)-(Input.IsKeyPressed(Key.W)||Input.IsKeyPressed(Key.Up)?1:0));
                    if(motion!=Vector2.Zero)focus+=motion.Normalized()*dt*490/Scale;
                    var before=AtMap(mouse);
                    zoom=Mathf.Lerp(zoom,goalZoom,1-Exp(-dt*19));
                    if(!mapDrag&&!scrolling)focus+=before-AtMap(mouse);
                }
                Camera();DrawUnits();hud.QueueRedraw();
            }catch(Exception err){
                GD.PushError(err.ToString());app.SetProcess(false);app.GetTree().Quit(1);
            }
        }
        void Diagnostics(ref float dt){
            dt=tour?Step:1/60f;
            if(checking)Check();
            else if(bench)Profile();
            else if(tour)Film();
            if(still){
                if(frame<=8)dt=0;
                if(frame==7)Capture("base");
                if(frame==10)hidden=true;
                if(frame==37)Capture("combat");
                if(frame==42){focus=new(365,164);zoom=goalZoom=1.79f;}
                if(frame==48)Capture("field");
                if(frame==53){focus=new(769,380);zoom=goalZoom=1.56f;}
                if(frame==60){Demolish(2);Demolish(3);}
                if(frame==81)Capture("strike");
                if(frame==128){focus=ChartSize*.5f;zoom=goalZoom=1;}
                if(frame==233)Capture("damage");
                if(models && frame>=235){
                    int k=frame-235;
                    if(k==6*6)app.FinishGame();
                    else if(k%6==0)Inspect(k/6);
                    else if(k%6==3)Capture(new[]{"hq","gate","radar","hangar","city","relay"}[k/6]);
                }else if(frame==235)app.FinishGame();
            }
        }
    }
}
