using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static System.MathF;

namespace Farwater;
internal partial class Battle
{
    bool testing, benchmark;
    int testFrame;
    string output;
    ulong lastUsec;
    float frameMs;
    readonly List<double> times = new();
    void InitDiagnostics()
    {
        var args = OS.GetCmdlineUserArgs();
        benchmark = args.Contains("--benchmark");
        testing = benchmark || args.Contains("--check");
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
        GD.Print($"TEST {RenderingServer.GetVideoAdapterName()} economy={economy} strait={strait}");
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
                GetTree().Quit();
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
                    Require(sites.All(b => b.Art >= 0 && b.Art != 10 && b.Art <= 11), "district artwork");
                }
                Require(units.Count(u => u.Kind == 0) == 300 && units.Count(u => u.Kind == 1) == 10 && units.Count(u => u.Kind == 2) == 5, "force counts");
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
                var p = Project(units[0].Pos);
                using (var down = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = p - new Vector2(65, 50), Pressed = true }) PlayerInput(down);
                using (var up = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = p + new Vector2(65, 50), Pressed = false }) PlayerInput(up);
                Require(chosen.Count > 1 && chosen.All(a => a.Team == 0), "drag selection");
                Deselect(); break;
            case 48: if(strait) Action(Key.F2); break;
            case 66: if(strait) { Capture("strait"); Action(Key.F2); } break;
            case 82: Capture("overview"); Volley(); break;
            case 90:
                Capture("volley"); mouse = Project(units[1].Pos + Vector3.Up * .7f); BoxSelect(new(mouse, Vector2.Zero), false);
                Require(chosen.Count == 1, "click selection"); SelectKind(1); Require(chosen.Count == 5, "tank shortcut");
                using (var order = new InputEventMouseButton { ButtonIndex = MouseButton.Right, Position = Project(Ground(new(15, 2))), Pressed = true }) PlayerInput(order);
                break;
            case 100:
                Require(chosen.All(u => u.Route.Length > 0), "orders"); Capture("orders"); Halt();
                Require(chosen.All(u => u.Hold), "halt"); Deselect(); focus = new(-26, -16); size = targetSize = 27; mouse = Vector2.Zero; break;
            case 120: Capture("fort"); if (strait) { Action(Key.J); Action(Key.F2); } else Action(Key.C); break;
            case 137: if (strait)
                {
                    Capture("oldtown");
                    Require(focus.DistanceTo(new Vector2(-35,-11))<1 && Abs(size-29)<.1f,"town camera");
                    var hotel=sites[2];
                    Require(PickSite(Project(Ground(hotel.Pos)+Vector3.Up*3.5f))==hotel,"hotel targeting");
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
            case 422: Capture("field"); Require(units.Any(u => u.Kind == 2 && !u.Alive), "aircraft interception"); Action(Key.F2); Action(Key.H); break;
            case 435: Capture("help"); Action(Key.H); Action(Key.E); break;
            case 460:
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
                var test = units[0];
                test.Pos = Ground(new(-10, 0)); Select(test); Issue(new(11, 0));
                for (int j = 0; j < 230; j++) Tick(Step);
                Require(test.Pos.X > Bend(0), "issued crossing traversed bridge");
                GD.Print("ALL CHECKS PASSED"); GetTree().Quit(); break;
        }
    }
    void Measure()
    {
        var micros = Time.GetTicksUsec();
        if (lastUsec > 0) frameMs = (micros - lastUsec) * .001f;
        lastUsec = micros;
    }
}
