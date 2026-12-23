using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static System.MathF;

namespace Farwater;
internal partial class Battle
{
    bool testing, benchmark, tour, catalog;
    int testFrame;
    string output;
    ulong lastUsec;
    float frameMs;
    readonly List<double> times = new();
    void InitDiagnostics()
    {
        var args = OS.GetCmdlineUserArgs();
        benchmark = args.Contains("--benchmark");
        tour = aurelia && args.Contains("--tour");
        catalog=aurelia && args.Contains("--catalog");
        testing = benchmark || tour || catalog || args.Contains("--check");
        if (!testing) return;
        // Windows can shrink the initial window to its desktop work area.
        if (args.Contains("--fullhd"))
        {
            GetWindow().Borderless = true;
            GetWindow().Size = new Vector2I(1920, 1080);
        }
        output = args.FirstOrDefault(x => x.StartsWith("--out="))?[6..] ?? ProjectSettings.GlobalizePath("user://checks");
        Directory.CreateDirectory(output);
        Engine.MaxFps = 0; DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        if (args.Contains("--economy")) SetQuality();
        if (aurelia && args.Contains("--scaled")) ToggleRenderScale();
        GD.Print($"TEST {RenderingServer.GetVideoAdapterName()} economy={economy} strait={strait} aurelia={aurelia} scaled={scaled}");
    }
    void Capture(string name)
    {
        using var image = GetViewport().GetTexture().GetImage();
        if (image == null || image.IsEmpty() || image.SavePng(Path.Combine(output, name + ".png")) != Error.Ok)
            throw new InvalidOperationException("Cannot capture " + name);
        GD.Print($"Image {name} {image.GetSize()}");
    }
    static void Require(bool pass, string note)
    {
        if (!pass) throw new InvalidOperationException("FAILED " + note);
        GD.Print("PASS ", note);
    }
    void CheckTerraces()
    {
        float leastGap=float.PositiveInfinity;
        float minCover=float.PositiveInfinity, maxClearance=0;
        int samples=0;
        foreach(var b in sites)
        {
            var pad=b.Pad;
            foreach(var other in sites)
            {
                if(other==b)continue;
                var q=other.Pad;
                float extent(Plinth a,Vector2 axis)=>Abs(axis.Dot(a.X))*a.Half.X+Abs(axis.Dot(a.Z))*a.Half.Y;
                float gap=float.NegativeInfinity;
                foreach(var axis in new[]{pad.X,pad.Z,q.X,q.Z})
                    gap=Max(gap,Abs(axis.Dot(b.Pos-other.Pos))-extent(pad,axis)-extent(q,axis));
                leastGap=Min(leastGap,gap);
            }
            for(int x=-16;x<=16;x++)
            for(int z=-16;z<=16;z++)
            {
                var p=pad.Point(pad.Half.X*x*.062499f,pad.Half.Y*z*.062499f);
                float soil=Ridge(p.X,p.Y);
                minCover=Min(minCover,Min(pad.Top-soil,soil-pad.Bottom));
                maxClearance=Max(maxClearance,pad.Top-soil);
                if(Ground(p).Y!=pad.Top || OnArch(BridgeLocal(p),3.1f) || Abs(p.X-Bend(p.Y))<=Bank(p.Y) ||
                    !nav.IsPointSolid(Cell(p)) && pad.Blocks(Cell(p)))
                    throw new InvalidOperationException($"Unseated or unblocked {b.Title} at {p}");
                samples++;
            }
        }
        Require(sites.Select(b=>b.Art).Distinct().Count()==Epochs.Library.Length,"all estate models in use");
        Require(leastGap>.5f,$"separate rotated foundations, minimum gap {leastGap:F3} m");
        Require(minCover>.09f,$"{samples} seated samples, margin {minCover:F3} m, maximum wall {maxClearance:F3} m");
        Require(sites.All(b=>!permanent.Contains(Cell(b.Pos))),"clear plot centers after demolition");
        Require(sites.All(b=>b.Pad.Shadow.Mesh!=null),"terraced shadow receivers");
    }
    void CheckFrame(ref float dt)
    {
        testFrame++;
        if (testFrame == 20)
        {
            using var frame = GetViewport().GetTexture().GetImage();
            GD.Print($"Rendered frame {frame.GetSize()}   Window {DisplayServer.WindowGetSize()}");
            if (OS.GetCmdlineUserArgs().Contains("--fullhd"))
                Require(frame.GetSize() == new Vector2I(1920, 1080), "full HD frame");
        }
        if(catalog)
        {
            dt=Step;
            cinema=true;
            int slot=(testFrame-1)/10;
            if(slot<6 && testFrame%10==1)Action(Key.F3+slot);
            if(slot<6 && testFrame%10==9)Capture(new[]{"ancient","medieval","renaissance","modern","future","titan"}[slot]);
            if(testFrame==62){SelectKind(1);Action(Key.Key5);}
            if(testFrame==80){Deselect();Volley();}
            if(testFrame==86)Capture("engage");
            if(testFrame==94){Action(Key.Home);size=targetSize=33;}
            if(testFrame==103)Capture("crossing");
            if(testFrame==112)FinishGame();
            return;
        }
        if(tour){dt=Step; TourFrame(); return;}
        if (benchmark)
        {
            // Identical simulation snapshots across hardware and resolutions.
            // Measure() above reads a real monotonic clock independently.
            dt = 1f / 60;
            if (testFrame > 60) times.Add(frameMs);
            if (testFrame == 120 || testFrame == 435) Volley();
            if (testFrame == 250) SelectKind(0);
            if (testFrame == 251) Issue(new(24, -4));
            if (testFrame == 370) Deselect();
            if (testFrame == 450) { for (int i = 0; i < sites.Count; i += 2) Wreck(sites[i]); }
            if (testFrame == 620) ToggleFog();
            if (testFrame == 810)
            {
                double[] sorted = times.Order().ToArray();
                string report = FormattableString.Invariant($"Samples {times.Count}, mean {times.Average():F2} ms, p50 {sorted[375]:F2} ms, p95 {sorted[712]:F2} ms, p99 {sorted[742]:F2} ms, throughput {1000 / times.Average():F1} fps");
                GD.Print(report);
                File.WriteAllText(Path.Combine(output, "summary.txt"), report);
                File.WriteAllLines(Path.Combine(output, "timings.csv"), new[] { "frame,ms" }.Concat(times.Select((t, i) => FormattableString.Invariant($"{i + 61},{t:F4}"))));
                if(aurelia)FinishGame(); else GetTree().Quit();
            }
            return;
        }
        dt = Step;
        switch (testFrame)
        {
            case 4:
                if (strait)
                {
                    Require(sites.Count == 42 && sites.All(b => nav.IsPointSolid(Cell(b.Pos))), "42 blocked lots");
                    Require(sites.All(b => b.Art>=0 && (aurelia ? b.Art<Epochs.Library.Length : b.Art!=10 && b.Art<=11)), "district artwork");
                    if(aurelia)CheckTerraces();
                }
                Require(units.Count(u => u.Kind == 0) == (aurelia&&!massBattle?72:300) && units.Count(u => u.Kind == 1) == 10 && units.Count(u => u.Kind == 2) == 5, "force counts");
                Require(sites.Select(b => b.Kind).Distinct().Count() == 5, "building types");
                foreach (int z in new[] { -29, 0, 29 })
                {
                    var path = nav.GetPointPath(FreeCell(new(Bend(z) - 13, z)), FreeCell(new(Bend(z) + 13, z)));
                    Require(path.Length > 0 && path.Any(OnBridge) && path.All(p => OnBridge(p) || Abs(p.X - Bend(p.Y)) >= Bank(p.Y)), "river route " + z);
                }
                break;
            case 7:
                var before = time;
                using (var key = new InputEventKey { Keycode = Key.Space, Pressed = true }) PlayerInput(key);
                Require(paused && before == time, "pause input");
                break;
            case 8: Require(paused, "pause persists"); Action(Key.Space); break;
            case 10:
                int index=aurelia?(massBattle?54:13):0;
                var pair=units.GetRange(index,2);
                Vector2 Anchor(Fighter u)=>Project(u.Pos+Vector3.Up*(aurelia?HitHeight(u)*.76f:.7f));
                var area=new Rect2(Anchor(pair[0]),Vector2.Zero).Expand(Anchor(pair[1])).Grow(17);
                using (var down = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = area.Position, Pressed = true }) PlayerInput(down);
                using (var up = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = area.End, Pressed = false }) PlayerInput(up);
                Require(pair.All(chosen.Contains) && chosen.All(a => a.Team == 0), "drag selection");
                Deselect(); break;
            case 48: if(strait) Action(Key.F2); break;
            case 66: if(strait) { Capture("strait"); Action(Key.F2); } break;
            case 82: Capture("overview"); Volley(); break;
            case 90:
                Capture("volley"); mouse = Project(units[1].Pos + Vector3.Up * .7f); BoxSelect(new(mouse, Vector2.Zero), false);
                Require(chosen.Count == 1, "click selection"); SelectKind(1); Require(chosen.Count == 5, "heavy unit shortcut");
                using (var order = new InputEventMouseButton { ButtonIndex = MouseButton.Right, Position = Project(Ground(new(15, 2))), Pressed = true }) PlayerInput(order);
                break;
            case 100:
                Require(chosen.All(u => u.Route.Length > 0), "orders"); Capture("orders"); Halt();
                Require(chosen.All(u => u.Hold), "halt"); Deselect(); focus = new(-26, -16); size = targetSize = 27; mouse = Vector2.Zero; break;
            case 120: Capture("fort"); if (strait) { Action(Key.J); Action(Key.F2); } else Action(Key.C); break;
            case 137: if (strait)
                {
                    Capture("oldtown");
                    Require(focus.DistanceTo(new Vector2(-35,aurelia ? -17 : -11))<1 && Abs(size-29)<.1f,"town camera");
                    var hotel=sites[2];
                    Require(PickSite(Project(Ground(hotel.Pos)+Vector3.Up*3.5f))==hotel,"building targeting");
                    Action(Key.F2); Action(Key.C);
                }
                break;
            case 180: Capture("flight"); Require(follow != null && size < 35, "flight camera"); Action(Key.Home); Action(Key.F); break;
            case 223: Capture("fog"); Action(Key.F); Action(Key.P); break;
            case 258: Capture("metrics"); Action(Key.P); focus = sites[6].Pos; size = targetSize = 26; break;
            case 346: if (strait) Action(Key.F2); break;
            case 360: if (strait) { Capture("strike"); Require(effects.Any(f=>f.Style==2),"explosion clip"); } break;
            case 373: Capture("collapse"); Require(fallen > 0, "building destruction"); Action(Key.Home); if (!strait) Action(Key.F2); break;
            case 411: if (strait) Require(!nav.IsPointSolid(Cell(sites[6].Pos)),"cleared rubble"); break;
            case 412: if(aurelia) Action(Key.F10); break;
            case 418: if(aurelia) {Capture("scaled"); Action(Key.F10); Require(!scaled && GetViewport().Scaling3DScale==1,"3D resolution toggle");} break;
            case 422: Capture("field"); Require(units.Any(u => u.Kind == 2 && !u.Alive), "aircraft interception"); Action(Key.F2); Action(Key.H); break;
            case 435: Capture("help"); Action(Key.H); Action(Key.E); break;
            case 460:
                // The rest of this check advances thousands of ticks without
                // rendering or processing any corresponding audio buffers.
                if(aurelia){muted=true; StopVoices();}
                Require(passes > 0 && launches > 250, "flight and fire");
                Require(units.All(u => u.Pos.IsFinite()), "finite positions");
                Require(economy && !groundTufts.Node.Visible && variants.All(v => v.batch.Node.Multimesh.Mesh == v.light), "economy");
                Action(Key.E);
                Require(!economy && variants.All(v => v.batch.Node.Multimesh.Mesh == v.detail), "restore full detail");
                GD.Print($"Battle time {time}  Shots {launches}  Passes {passes}  Lost structures {fallen}");
                for (int i = 0; i < 600; i++) Tick(Step);
                Require(!sites[6].Down, "rebuild");
                if(strait)
                {
                    Require(nav.IsPointSolid(Cell(sites[6].Pos)),"rebuilt footprint");
                    mouse=Project(Ground(sites[2].Pos)+Vector3.Up*3);
                    Action(Key.B);
                    Require(sites[2].Down,"manual collapse");
                }
                ResetBattle(); Require(fallen == 0 && chosen.Count == 0 && units.All(u => u.Alive), "restart");
                if(aurelia){RunMissionChecks();break;}
                var test = units[0];
                test.Pos = Ground(aurelia?Across(0,-10):new(-10,0)); Select(test); Issue(aurelia?Across(0,11):new(11,0));
                for (int j = 0; j < 230; j++) Tick(Step);
                GD.Print($"Test unit position {test.Pos}, health {test.Hp}, path {test.Next}/{test.Route.Length}");
                Require(test.Pos.X > Bend(0), "issued crossing traversed bridge");
                GD.Print("ALL CHECKS PASSED"); GetTree().Quit(); break;
            case 463:
                Capture("result");
                Require(hud.Press(screen*.5f+new Vector2(98,85)) && overtime && winner<0 && !paused,"continue after result");
                ResetBattle();break;
            case 466:
                Require(hud.Press(new Vector2(screen.X*.5f-111,screen.Y-62)) && chosen.Count==5,"Titan command badge");
                Require(hud.Press(new Vector2(screen.X*.5f,38)) && chosen.All(u=>u.Queued),"bridge banner");
                GD.Print("ALL CHECKS PASSED");FinishGame();break;
        }
    }
    // Reproducible in-engine footage. Capture using Godot's 30 fps movie writer.
    void TourFrame()
    {
        int f=testFrame;
        if(f==1)cinema=true;
        if(f<=250)
        {
            if(f%50==1)Visit(f/50);
            size=targetSize=Max(10,targetSize-.018f);
        }
        if(f==251){Visit(5);SelectKind(1);Action(Key.Key5);Deselect();}
        if(f==279)Volley();
        if(f>=322)
        {
            follow=null;
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp((f-391)/112f,0,1));
            focus=sites[6].Pos.Lerp(Vector2.Zero,t);
            size=targetSize=22+(Overview-22)*t;
        }
        if(f==504)Volley();
        if(f==548)cinema=false;
        if(f==605)FinishGame();
    }
    void Measure()
    {
        var micros = Time.GetTicksUsec();
        if (lastUsec > 0) frameMs = (micros - lastUsec) * .001f;
        lastUsec = micros;
    }
}
