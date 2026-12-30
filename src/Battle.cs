using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace Farwater;

internal partial class Battle : Node3D
{
    [Export] public bool HarborScenario { get; set; }
    [Export] public bool QuayScenario { get; set; }
    Harbor harbor;
    [Export] public bool CitiesScenario { get; set; }
    Tide tide;
    [Export] public bool EmberScenario { get; set; }
    Ember ember;
    Camera3D camera;
    Hud hud;
    Vector2 focus, pan, mouse, dragFrom;
    Vector2 screen => GetViewport().GetVisibleRect().Size;
    float size = 58, targetSize = 58;
    float orderScale => screen.Y / size;
    float pace = 1, carry, toastTime;
    bool paused, dragging, panning, help, stats, economy, cinema;
    string toast = "";
    Fighter follow;
    int currentFps;
    const float Step = 1f / 30;
    bool strait, aurelia;
    bool scaled;
    void ToggleRenderScale()
    {
        scaled=!scaled;
        GetViewport().Scaling3DScale=scaled?.75f:1;
        Message(scaled?"3D resolution   /   75%":"3D resolution   /   100%");
    }
    float Overview => aurelia ? 56 : strait ? 51 : 58;
    public override void _Ready()
    {
        if(EmberScenario||OS.GetCmdlineUserArgs().Contains("--ember")){
            Engine.MaxFps=60;
            SoundBank();
            ember=new Ember(this);
            ember.Start();
            return;
        }
        if(CitiesScenario&&!OS.GetCmdlineUserArgs().Any(s=>s is "--quay" or "--breakwater" or "--classic" or "--meridian" or "--strait")){
            Engine.MaxFps=60;
            SoundBank();
            tide=new Tide(this);
            tide.Start();
            return;
        }
        if(HarborScenario && !OS.GetCmdlineUserArgs().Any(s=>s is "--classic" or "--strait" or "--meridian"))
        {
            Engine.MaxFps=60;
            SoundBank();
            harbor=new Harbor(this);
            harbor.Start();
            return;
        }
        strait = !OS.GetCmdlineUserArgs().Contains("--classic");
        aurelia = strait && !OS.GetCmdlineUserArgs().Contains("--strait");
        massBattle=OS.GetCmdlineUserArgs().Contains("--stress");
        if (strait) GetWindow().Title = aurelia ? "Farwater  •  Iron Meridian" : "Farwater  /  Azure Strait";
        Engine.MaxFps = 60;
        camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = size, Current = true, Near = .1f, Far = 340 };
        AddChild(camera);
        MakeForces(); Landscape(); CreateView();
        if(aurelia) SoundBank();
        hud = new Hud { Game = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        var layer = new CanvasLayer(); AddChild(layer); layer.AddChild(hud); hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ResetBattle(); InitDiagnostics();
    }
    void Message(string s) { toast = s; toastTime = 2.4f; }
    void PositionCamera()
    {
        var half = screen / (2 * orderScale); half.Y /= Sin(Tilt);
        var range = new Vector2(Max(0, 86 - half.X), Max(0, 86 - half.Y));
        focus = focus.Clamp(-range, range);
        camera.Size = size;
        camera.Transform = new(ScreenPlane, new Vector3(focus.X, 1, focus.Y) + ScreenPlane.Z * 151);
    }
    Vector2 Project(Vector3 p) => screen * .5f + new Vector2(p.X - focus.X, (p.Z - focus.Y) * Sin(Tilt) - (p.Y - 1) * Cos(Tilt)) * orderScale;
    Vector2 Delta(Vector2 p) => new(p.X / orderScale, p.Y / (orderScale * Sin(Tilt)));
    Vector2 World(Vector2 p)
    {
        var flat = focus + Delta(p - screen * .5f);
        var w = flat;
        for (int i = 0; i < 3; i++) w.Y = flat.Y + (Ground(w).Y - 1) / Tan(Tilt);
        return w.Clamp(new Vector2(-82, -82), new Vector2(82, 82));
    }
    void PanAndZoom(float dt)
    {
        if (!testing && !help)
        {
            var move = new Vector2((Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right) ? 1 : 0) - (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left) ? 1 : 0),
                (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down) ? 1 : 0) - (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up) ? 1 : 0));
            if (move != Vector2.Zero) follow = null;
            pan = pan.Lerp(move.Normalized() * size * .81f, 1 - Exp(-15 * dt));
            focus += pan * dt;
        }
        if (follow is { Alive: true })
        {
            var aim=follow.Point;
            if(aurelia) aim.Y-=follow.Kind==2?(follow.Pos.Y-1)*.84f:(follow.Pos.Y+1.66f)/Tan(Tilt);
            focus = focus.Lerp(aim, 1 - Exp(-5 * dt));
        }
        else follow = null;
        float limit = Min(86, 170 * screen.Y / screen.X);
        targetSize = Mathf.Clamp(targetSize, aurelia?8.5f:16, Max(limit, 16));
        var before = World(mouse);
        size = Mathf.Lerp(size, targetSize, 1 - Exp(-14 * dt));
        if (follow == null && mouse != Vector2.Zero && !dragging && !panning) focus += before - World(mouse);
        PositionCamera();
    }
    void Deselect() { foreach (var u in chosen) u.Selected = false; chosen.Clear(); }
    void Select(Fighter u)
    {
        if (u.Team != 0 || u.Selected || !u.Alive) return;
        chosen.Add(u); u.Selected = true;
    }
    void SelectKind(int kind)
    {
        Deselect(); foreach (var a in units) if (a.Kind == kind) Select(a);
        Message(chosen.Count + "  /  " + (aurelia?new[] {"Lancers","Titans","Air wing"}:new[] { "Rifles", "Armour", "Air wing" })[kind]);
    }
    Fighter Pick(Vector2 p, int side)
    {
        float closest = float.MaxValue; Fighter picked = null;
        foreach (var a in units)
        {
            if (!a.Alive || a.Team != side || side == 1 && !Seen(a.Point)) continue;
            float r = Max(10, orderScale * (aurelia && a.Kind!=2 ? 2.39f*RigScale(a):a.Kind==0?.81f:1.88f));
            float d = p.DistanceSquaredTo(Project(a.Pos + Vector3.Up * (aurelia?HitHeight(a)*.76f:a.Kind==2?0:.76f)));
            if (d < r * r && d < closest) { closest = d; picked = a; }
        }
        return picked;
    }
    Site PickSite(Vector2 p)
    {
        if (strait) return PickCoastSite(p);
        foreach (var b in sites)
        {
            if (b.Down || !Seen(b.Pos)) continue;
            if ((p - Project(Ground(b.Pos) + Vector3.Up * 2.1f)).Length() < orderScale * (b.Kind == 0 ? 3 : 5)) return b;
        }
        return null;
    }
    void BoxSelect(Rect2 zone, bool append)
    {
        if (!append) Deselect();
        if (zone.Size.Length() < 6)
        {
            var a = Pick(mouse, 0);
            if (a != null) Select(a);
        }
        else foreach (var a in units) if (zone.HasPoint(Project(a.Pos + Vector3.Up * (aurelia?HitHeight(a)*.76f:.7f)))) Select(a);
    }
    void Speed() { pace = pace >= 2 ? .5f : pace * 2; paused = false; }
    void FlyCam()
    {
        if (follow != null) { follow = null; targetSize = Overview; return; }
        follow = units.FirstOrDefault(a => a.Kind == 2 && a.Alive && a.Team == 0); targetSize = 28;
    }
    void SetQuality()
    {
        economy = !economy;
        distant=false;
        foreach (var v in variants) v.batch.Node.Multimesh.Mesh = economy ? v.light : v.detail;
        groundTufts.Node.Visible = !economy;
        if (strait)
        {
            river.SetShaderParameter("economy", economy);
            foreach (var layer in groundDetail) layer.Node.Visible = !economy;
        }
        Message(economy ? "Economy   /   lighter meshes" : "Native   /   full detail");
    }
    void Action(Key key)
    {
        if(aurelia)
        {
            if(key==Key.M){muted=!muted;if(muted)StopVoices(); Message(muted?"Sound off":"Sound on");return;}
            if(key==Key.F10){ToggleRenderScale();return;}
            if(winner>=0 && key==Key.Enter){winner=-1;overtime=true;paused=false;return;}
            if(winner>=0 && key!=Key.R && key!=Key.F11)return;
            if(targeting && key==Key.Escape){targeting=false;return;}
            if(!help)
            {
                if(key==Key.G){targeting=time>=supportReady && !targeting; if(time<supportReady)Message("Barrage reloading"); return;}
                if(key==Key.Q){CallReserves();return;}
                if(key==Key.Key4 || key==Key.Key5 || key==Key.Key6){BridgeCommand((int)key-(int)Key.Key4);return;}
            }
        }
        if (key == Key.H || key == Key.F1) { help = !help; return; }
        if (key == Key.Escape) { if (help) help = false; else if (cinema) cinema = false; else { follow = null; Deselect(); } return; }
        if (help) return;
        if(aurelia && key>=Key.F3 && key<=Key.F8)
        {
            Visit((int)key-(int)Key.F3);
            return;
        }
        switch (key)
        {
            case Key.Space: paused = !paused; break;
            case Key.Tab: Speed(); break;
            case Key.F: ToggleFog(); break;
            case Key.C: FlyCam(); break;
            case Key.P: stats = !stats; break;
            case Key.E: SetQuality(); break;
            case Key.V: Volley(); break;
            case Key.F11:
                var win = GetWindow();
                win.Mode = win.Mode == Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
                break;
            case Key.F2: cinema = !cinema; break;
            case Key.R: ResetBattle(); break;
            case Key.X: Halt(); break;
            case Key.Key1: SelectKind(0); break;
            case Key.Key2: SelectKind(1); break;
            case Key.Key3: SelectKind(2); break;
            case Key.Home: focus = Vector2.Zero; follow = null; targetSize = Overview; mouse=Vector2.Zero; break;
            case Key.J: if (strait) { follow = null; focus = new(-35, aurelia ? -17 : -11); targetSize = 29; mouse=Vector2.Zero; } break;
            case Key.B:
                var b = PickSite(mouse) ?? sites.FirstOrDefault(t => !t.Down && t.Team == 1 && Seen(t.Pos));
                if (b != null) Wreck(b); break;
        }
    }
    void Visit(int slot)
    {
        follow=null;pan=mouse=Vector2.Zero;
        if(slot==5)
        {
            follow=chosen.FirstOrDefault(a=>a.Alive && a.Kind==1) ??
                units.Where(a=>a.Team==0 && a.Alive && a.Kind==1).OrderBy(a=>a.Point.LengthSquared()).FirstOrDefault();
            if(follow==null){Message("Titans are redeploying");return;}
            focus=follow.Point-Vector2.Down*((follow.Pos.Y+1.66f)/Tan(Tilt));
            targetSize=size=10.8f;
            Message("Titan   /   Heavy walker");
        }
        else
        {
            int[] stops=[0,2,7,3,13];
            string[] era=["Ancient","Medieval","Renaissance","Modern","Future"];
            var b=sites[stops[slot]];
            var center=EstatePose(b).Origin;
            focus=Xz(center)-Vector2.Down*((center.Y-1)/Tan(Tilt));
            targetSize=size=Max(10,b.Width*(slot==1?1.195f:1.157f));
            Message(era[slot]+"   /   "+b.Title);
        }
        PositionCamera();
    }
    bool mapDrag;
    void OnChart(Vector2 p, bool order)
    {
        var rect = hud.Chart;
        var dest = ((p - rect.Position) / rect.Size - Vector2.One * .5f) * 176;
        if (order) Issue(dest); else { focus = dest; follow = null; PositionCamera(); }
    }
    public override void _Input(InputEvent ev)
    {
        if(ember!=null){ember.Handle(ev);return;}
        if(tide!=null){tide.Handle(ev);return;}
        if(harbor!=null){harbor.Handle(ev);return;}
        if (!testing && hud != null) PlayerInput(ev);
    }
    void PlayerInput(InputEvent ev)
    {
        if (ev is InputEventKey k && k.Pressed && !k.Echo) Action(k.Keycode);
        if (ev is InputEventMouseMotion motion)
        {
            mouse = motion.Position;
            if (panning) { focus -= Delta(motion.Relative); follow = null; }
            if (mapDrag) OnChart(mouse, false);
        }
        if (ev is not InputEventMouseButton mb) return;
        mouse = mb.Position;
        if (mb.ButtonIndex == MouseButton.Middle) { panning = mb.Pressed; return; }
        if (!mb.Pressed && mb.ButtonIndex == MouseButton.Left)
        {
            if (dragging) BoxSelect(new Rect2(dragFrom, mouse - dragFrom).Abs(), mb.ShiftPressed);
            dragging = mapDrag = false; return;
        }
        if (!mb.Pressed) return;
        if (help) { help = false; return; }
        if (!cinema && mb.ButtonIndex == MouseButton.Left && hud.Press(mouse)) return;
        if (winner>=0) return;
        if(targeting && mb.ButtonIndex==MouseButton.Right){targeting=false;return;}
        if(aurelia && !cinema && hud.OverPanel(mouse))return;
        if(targeting && mb.ButtonIndex==MouseButton.Left)
        {
            Bombard(!cinema && hud.Chart.HasPoint(mouse)?((mouse-hud.Chart.Position)/hud.Chart.Size-Vector2.One*.5f)*176:World(mouse));return;
        }
        if (!cinema && hud.Chart.HasPoint(mouse) && (mb.ButtonIndex == MouseButton.Right || mb.ButtonIndex == MouseButton.Left))
        {
            mapDrag = mb.ButtonIndex == MouseButton.Left; OnChart(mouse, !mapDrag); return;
        }
        switch (mb.ButtonIndex)
        {
            case MouseButton.WheelUp: targetSize *= .87f; break;
            case MouseButton.WheelDown: targetSize /= .87f; break;
            case MouseButton.Left: dragging = true; dragFrom = mouse; break;
            case MouseButton.Right:
                var enemy = Pick(mouse, 1); var site = PickSite(mouse);
                if (site != null && site.Team == 0) site = null;
                Issue(enemy?.Point ?? site?.Pos ?? World(mouse), enemy, enemy == null ? site : null); break;
        }
    }
    public override void _Process(double delta)
    {
        if (closing)return;
        if(ember!=null){ember.Frame((float)delta);return;}
        if(tide!=null){tide.Frame((float)delta);return;}
        if(harbor!=null){harbor.Frame((float)delta);return;}
        float dt = Min((float)delta, .13f);
        Measure();
        if (testing)
        {
            try { CheckFrame(ref dt); }
            catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); return; }
            if(closing)return;
        }
        toastTime -= dt;
        if (!paused)
        {
            carry += dt * pace;
            while (carry >= Step && !paused) { Tick(Step); carry -= Step; }
        }
        PanAndZoom(dt);
        RenderBattle(carry / Step);
        if(aurelia) Atmosphere();
        currentFps = (int)Engine.GetFramesPerSecond();
        hud.QueueRedraw();
    }
}
