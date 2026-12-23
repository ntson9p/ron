using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace Farwater;

internal sealed class Fighter
{
    public int Id, Team, Kind, Row, Group;
    public Vector2 Home, Order, JetTarget, Drift;
    public Vector3 Prev, Pos;
    public float Facing, Turret, Pitch, Roll, Hp, Reload, Phase, Travel, Kick, Death, Think, JetPhase;
    public float LastYaw, LastGun, LastPitch, LastRoll, LastPhase;
    public void CachePose()
    {
        LastYaw=Facing; LastGun=Turret; LastPitch=Pitch; LastRoll=Roll; LastPhase=Phase;
    }
    public float MaxHp => Kind == 0 ? 100 : Kind == 1 ? 640 : 390;
    public bool Manual, Hold, Selected, Queued;
    public Vector2[] Route = Array.Empty<Vector2>();
    public int Next;
    public Fighter Enemy, Lock;
    public Site Objective;
    public Vector2 Point => new(Pos.X, Pos.Z);
    public bool Alive => Hp > 0;
}
internal sealed class Site
{
    public int Team, Kind;
    public Vector2 Pos;
    public float Angle, Hp = 965, Age = 50;
    public MeshInstance3D[] Parts;
    public Transform3D[] Rest;
    public MeshInstance3D Banner;
    public bool Down => Hp <= 0;
    public int Art = -1;
    public Plinth Pad;
    public float Width;
    public string Title;
    public string Label => Title ?? (Art < 0 ? new[] { "Cottage", "Barracks", "Citadel", "Foundry", "Hangar" }[Kind]
        : new[] { "Hotel", "Café", "Apartments", "Villa", "City hall", "Market", "Hangar", "Radar", "Tower", "Refinery", "Ruins", "Terminal" }[Art]);
}
internal struct Shot
{
    public Vector3 From, To;
    public int Team, Type;
    public float T, Life, Power;
    public Fighter Target;
    public Site Structure;
}
internal struct Puff
{
    public Vector3 Pos, Velocity;
    public float Life, T, Size;
    public int Style;
}

internal partial class Battle
{
    readonly List<Fighter> units = new(315);
    bool massBattle;
    readonly List<Site> sites = new();
    readonly List<Shot> shots = new(360);
    readonly List<Puff> effects = new(500);
    readonly Queue<Fighter> routeJobs = new();
    readonly List<Fighter> chosen = new();
    readonly int[] neighbors = new int[48 * 48], previousInCell = new int[315];
    Random logic = new(1234), cosmetic = new(11);
    float time, orderTime, nextStrike, nextVolley;
    int strikes, fallen, launches, passes;
    Vector2 marker;
    bool showFog;
    readonly byte[] explored = new byte[128 * 128];
    readonly bool[] visible = new bool[128 * 128];
    float nextScout;
    void MakeForces()
    {
        for (int side = 0; side <= 1; side++)
        {
            int sign = side == 0 ? -1 : 1;
            Vector2[] bases = [new(41 * sign, -7), new(27 * sign, 9), new(30 * sign, -17), new(35 * sign, 24), new(24 * sign, -34)];
            for (int j = 0; j < bases.Length; j++) sites.Add(new Site { Team = side, Kind = j, Pos = bases[j], Angle = sign * .54f });
            for (int i = 0; i < 155; i++)
            {
                if(aurelia && !massBattle && i>=36 && i<150)continue;
                int kind = i >= 150 ? 1 : 0, group = kind == 0 ? i / (aurelia&&!massBattle?12:50) : i % 3;
                float z = kind == 0 ? (group - 1) * 22 + (i % 10 - 4.5f) * 1.23f : (i - 152) * 9;
                float x = kind == 0 ? Bend(z) + sign * (10.1f + (i / 10 % 5) * 1.51f + .45f * Sin(z * .58f)) : sign * 19.8f;
                units.Add(new Fighter { Id = units.Count, Team = side, Kind = kind, Home = new(x, z), Group = group, Row = i });
            }
        }
        if (strait) LayoutCoast();
        for (int i = 0; i < 5; i++) units.Add(new Fighter { Id = units.Count, Team = i % 2, Kind = 2, Row = i, Group = i % 3, Home = new(i % 2 == 0 ? -29 : 29, (i - 2) * 12) });
    }
    void Spawn(Fighter u)
    {
        u.Hp = u.MaxHp; u.Death = 0; u.Kick = 0; u.Facing = u.Turret = u.Team * PI;
        if(aurelia && u.Kind!=2)
        {
            var direction=Crossing((u.Group-1)*29)-u.Home;
            u.Facing=u.Turret=direction.Angle();
        }
        u.Reload = Rnd(logic, .2f, u.Kind == 0 ? 5.2f : 2); u.Phase = logic.NextSingle();
        u.Manual = u.Hold = u.Selected = u.Queued = false;
        u.Lock = u.Enemy = null; u.Objective = null; u.Think = logic.NextSingle() * .6f;
        u.JetPhase = u.Row * 1.91f; u.Drift = Vector2.Zero;
        u.Pitch=u.Roll=0;
        u.JetTarget = new(0, (u.Row - 2) * 10);
        u.Pos = Ground((Vector2)FreeCell(u.Home)) + (u.Kind == 0 ? new Vector3(Rnd(logic, -.21f, .21f), 0, Rnd(logic, -.21f, .21f)) : Vector3.Zero);
        if (u.Kind == 2) Fly(u, 0, true);
        u.CachePose();
        u.Prev = u.Pos; u.Route = Array.Empty<Vector2>(); u.Next = 0; u.Travel = 0;
    }
    void ResetBattle()
    {
        time = orderTime = nextScout = nextVolley = 0; strikes = fallen = launches = passes = 0; nextStrike = 10;
        Array.Clear(soundLimit); Array.Clear(marks); lastMark=0;
        shots.Clear(); effects.Clear(); chosen.Clear(); routeJobs.Clear(); logic = new(1234); cosmetic = new(11);
        foreach (var b in sites) { b.Hp = 965; b.Age = 50; SetFootprint(b, true); }
        foreach (var a in units) Spawn(a);
        showFog = false; veil.Visible = false; help = cinema = dragging = mapDrag = panning = false;
        Array.Clear(explored); Scout(); paused = false; follow = null; pace = 1; carry = 0; pan = Vector2.Zero;
        size = targetSize = Overview; focus = new(0, 0); PositionCamera();
        if(aurelia){NewCampaign();toastTime=0;}
        else Message(strait ? "J   /   Visit the old town" : "River crossing   /   Live exercise");
    }
    void PathTo(Fighter u, Vector2 p)
    {
        u.Order = p;
        if (u.Queued) return;
        routeJobs.Enqueue(u); u.Queued = true;
    }
    void RequestPaths()
    {
        for (int i = 0; i < 9 && routeJobs.TryDequeue(out var u); i++)
        {
            u.Queued = false;
            if (!u.Alive || u.Hold) continue;
            var start = FreeCell(u.Point); var end = FreeCell(u.Order);
            u.Route = nav.GetPointPath(start, end); u.Next = u.Route.Length > 1 ? 1 : 0;
            if(aurelia && u.Kind==1)
                for(int j=1;j<u.Route.Length;j++)u.Route[j]=TankLane(u.Route[j]);
        }
    }
    void Issue(Vector2 dest, Fighter target = null, Site b = null)
    {
        if (chosen.Count == 0) return;
        int n = 0, cols = (int)Ceiling(Sqrt(chosen.Count));
        foreach (var u in chosen)
        {
            u.Manual = true; u.Hold = false; u.Lock = target; u.Enemy = target; u.Objective = b;
              float spacing = aurelia ? (u.Kind==1?4.83f:2.68f) : u.Kind == 1 ? 3.9f : 1.47f;
            var pos = dest + new Vector2(n % cols - (cols - 1) * .5f, n / cols - (chosen.Count - 1) / cols * .5f) * spacing;
            if (u.Kind == 2) u.JetTarget = dest.Clamp(new Vector2(-43, -45), new Vector2(43, 45));
            else { PathTo(u, pos); n++; }
        }
        marker = dest; orderTime = 1.2f;
        if(aurelia) Chime(1);
        Message(b != null ? "Target  /  " + b.Label : target != null ? "Attack order" : "Formation moving");
    }
    void Halt()
    {
        foreach (var u in chosen)
        {
            if (u.Kind == 2) { u.JetTarget = u.Point.Clamp(new Vector2(-43, -45), new Vector2(43, 45)); }
            u.Hold = true; u.Manual = true; u.Lock = null; u.Objective = null;
            u.Route = Array.Empty<Vector2>(); u.Next = 0;
        }
        if (chosen.Count > 0) Message("Holding ground");
    }
    // A deliberately dense exchange for stressing tracers, impacts and transparency.
    void Volley()
    {
        if (time < nextVolley) return;
        nextVolley = time + 6;
        if(aurelia) PlaySound(5,-10,1);
        foreach (var u in units)
        {
            if (!u.Alive || u.Kind == 2 || u.Kind == 0 && u.Row % (aurelia&&!massBattle?2:6) != 0) continue;
            if (!Seen(u.Point)) continue;
            Fighter target = null; float nearest = 43 * 43;
            foreach (var candidate in units)
            {
                if (candidate.Team == u.Team || !candidate.Alive || candidate.Kind == 2 || !Seen(candidate.Point)) continue;
                float d = u.Point.DistanceSquaredTo(candidate.Point);
                if (d < nearest) { nearest = d; target = candidate; }
            }
            if (target == null) continue;
            var from = u.Pos + Vector3.Up * (u.Kind == 1 ? 1.55f : 1.18f);
            from += Yaw(u.Kind == 1 ? u.Turret : u.Facing) * Vector3.Right * (u.Kind == 1 ? 2.74f : 1.11f);
            if(aurelia)from=Muzzle(u);
            shots.Add(new Shot { From = from, To = target.Pos + Vector3.Up*HitHeight(target), Type = 3, Life = Rnd(logic, .44f, .9f), Power = 9, Target = target, Team = u.Team });
            launches++; u.Kick = 1;
        }
    }
    void Fly(Fighter u, float dt, bool reset = false)
    {
        // A continuous racetrack. The flatter middle of each pass is the dive window.
        float dir = u.Team == 0 ? 1 : -1;
        u.JetPhase += dt * (.37f + .014f * u.Row);
        float a = u.JetPhase;
        float radius = 34 + u.Row * 1.4f;
        Vector2 desired = new(dir * radius * Sin(a), 14 * Cos(a) + 3 * Sin(2 * a));
        Vector2 center = u.Manual ? u.JetTarget : new Vector2(0, (u.Row - 2) * 10);
        // Ease the orbit centre toward a new order instead of snapping the aircraft.
        if (reset) u.Order = center;
        var velocity = ((center - u.Order) * .64f).LimitLength(6.2f);
        u.Drift = u.Drift.Lerp(velocity, 1 - Exp(-2.6f * dt));
        u.Order += u.Drift * dt;
        Vector2 p = u.Order + desired;
        float speed = Cos(a);
        float height = 3.1f + 10.8f * Sin(a) * Sin(a) + .7f * Sin(3 * a + u.Row);
        if(aurelia)
        {
            float proximity=BridgeLocal(p).Abs().Y;
            height=Max(height,5.4f+3.52f*(1-Mathf.SmoothStep(3,11,proximity)));
        }
        for (int i = 0; i < sites.Count; i++)
        {
            var building = sites[i]; if (building.Down) continue;
            float r = (p - building.Pos).Length();
            float clear = strait ? building.Width * 1.1f + 1.9f : building.Kind == 2 ? 14.1f : 8.8f;
            if(aurelia)clear+=building.Pad.Top;
            height = Max(height, clear * (1 - Mathf.SmoothStep(6,19,r)));
        }
        var old = u.Pos;
        u.Pos = new(p.X, reset ? height : Mathf.Lerp(old.Y, height, 1 - Exp(-dt * 4.2f)), p.Y);
        Vector3 v = reset ? new Vector3(dir * radius * speed, 0, -14 * Sin(a) + 6 * Cos(2 * a)) : u.Pos - old;
        float heading = Atan2(v.Z, v.X);
        float turn = reset ? 0 : Mathf.AngleDifference(u.Facing, heading) / Max(dt, .001f);
        u.Facing = heading;
        u.Roll = Mathf.Lerp(u.Roll, Mathf.Clamp(-turn * .68f, -.81f, .81f), 1 - Exp(-5 * dt));
        u.Pitch = Mathf.Lerp(u.Pitch, Mathf.Clamp(Atan2(v.Y, Max(.001f, Xz(v).Length())), -.56f, .56f), 1 - Exp(-7 * dt));
        if (!reset && old.X * u.Pos.X < 0){passes++;if(aurelia)Cue(4,u.Pos);}
    }
    void GroundMove(Fighter u, float dt)
    {
        if (!u.Manual && !u.Queued && u.Next >= u.Route.Length && u.Row % 4 == 0)
        {
            int bridge = (u.Group - 1) * 29;
            var meeting = aurelia ? Across(bridge,(u.Team==0?-1:1)*(.6f+u.Row/4%4),u.Row%3-1) :
                new Vector2(Bend(bridge) + (u.Team == 0 ? -1 : 1) * (1.4f + (u.Row / 4 % 3) * 1.18f), bridge + u.Row % 5 - 2);
            if (u.Point.DistanceSquaredTo(meeting) > 1.3f) PathTo(u, meeting);
        }
        float speed = u.Kind == 0 ? 2.86f : 4.4f;
        if(!aurelia)u.Travel = 0;
        if (!u.Hold && u.Next < u.Route.Length)
        {
            var dest = u.Route[u.Next];
            if (nav.IsPointSolid(Cell(dest))) { PathTo(u, u.Order); return; }
            var p = u.Point.MoveToward(dest, speed * dt);
            var diff = p - u.Point;
            if (diff.LengthSquared() > .00001f)
            {
                float heading=diff.Angle();
                if(aurelia && u.Kind==1)
                {
                    var look=u.Route[Math.Min(u.Next+2,u.Route.Length-1)]-p;
                    if(look.LengthSquared()>.6f)heading=look.Angle();
                    if(OnBridge(u.Point))heading=Bearing(Span(p.Y))+(Cos(heading)<0?PI:0);
                }
                u.Facing = Mathf.LerpAngle(u.Facing,heading,Clamp01(dt * (aurelia && u.Kind==1?5:9)));
                u.Phase = (u.Phase + diff.Length() * (aurelia?1/(3.12f*RigScale(u)):.69f)) % 1;
                u.Travel = aurelia? Min(1,u.Travel+6*dt):1;
            }
            u.Pos = Ground(p);
            if (p.DistanceSquaredTo(dest) < .001f) u.Next++;
        }
        else
        {
                if (aurelia)u.Travel=Max(0,u.Travel-7*dt);
            u.Phase = (u.Phase + dt * .4f) % 1;
            if (u.Kind == 0 && u.Enemy is { Alive: true }) u.Facing = Mathf.LerpAngle(u.Facing, (u.Enemy.Point - u.Point).Angle(), Clamp01(dt * 6));
        }
    }
    // Each 4 m bin only checks earlier units in that bin and the eight adjacent bins.
    // This nudges converging formations apart without a physics body per soldier.
    void Separate()
    {
        Array.Fill(neighbors, -1);
        void Push(Fighter a, Vector2 p)
        {
            if(aurelia && a.Kind==1 && OnBridge(a.Point) && Abs(BridgeLocal(a.Point).Y)<1.26f)p=TankLane(p);
            if (!nav.IsPointSolid(Cell(p)) && !a.Hold && Abs(p.X) < 82 && Abs(p.Y) < 82) a.Pos = Ground(p);
        }
        foreach (var a in units)
        {
            if (!a.Alive || a.Kind == 2) continue;
            int cell = 24 + (int)Floor(a.Pos.X / 4) + (24 + (int)Floor(a.Pos.Z / 4)) * 48;
            for (int row = -1; row <= 1; row++) for (int col = -1; col <= 1; col++)
                    for (int j = neighbors[cell + row * 48 + col]; j >= 0; j = previousInCell[j])
                    {
                        var b = units[j];
                        Vector2 diff = a.Point - b.Point;
                        float width = aurelia ? (massBattle?1.26f:2.35f)+1.128f*(a.Kind+b.Kind) : .79f+.94f*(a.Kind+b.Kind), sq = diff.LengthSquared();
                        if (sq >= width * width) continue;
                        float dist = Sqrt(sq);
                        Vector2 away = dist < .001f ? Vector2.Right : diff / dist;
                        float step = Min(.12f, (width - dist) * .27f);
                        Push(a, a.Point + away * step); Push(b, b.Point - away * step);
                    }
            previousInCell[a.Id] = neighbors[cell]; neighbors[cell] = a.Id;
        }
    }
    void Aim(Fighter u, float dt)
    {
        float range = u.Kind == 0 ? 30 : u.Kind == 1 ? 51 : 28;
        bool objective = u.Objective is { Down: false };
        if (u.Objective is { Down: true }) u.Objective = null;
        u.Think -= dt;
        if (u.Think <= 0)
        {
            u.Think = .54f + logic.NextSingle() * .46f;
            if (u.Lock is { Alive: true })
            {
                u.Enemy = u.Lock;
                if (u.Kind != 2 && u.Point.DistanceTo(u.Lock.Point) > range && u.Next >= u.Route.Length) PathTo(u, u.Lock.Point);
            }
            else
            {
                u.Lock = null; u.Enemy = null;
                float best = range * range;
                foreach (var other in units)
                {
                    if (!other.Alive || other.Team == u.Team) continue;
                    if (u.Kind == 0 && other.Kind == 2 && other.Pos.Y > 6) continue;
                    float d = (u.Pos - other.Pos).LengthSquared() * (1 + ((other.Id * 17 + u.Id * 11) % 29) * (aurelia?.043f:.015f));
                    if (d < best) { best = d; u.Enemy = other; }
                }
            }
        }
        if (!objective && u.Enemy is not { Alive: true })
        {
            if(aurelia && u.Kind!=2)
                u.Turret=Mathf.LerpAngle(u.Turret,u.Facing+.141f*Sin(time*.76f+u.Id),Clamp01(dt*3.6f));
            return;
        }
        var goal = objective ? Ground(u.Objective.Pos) + Vector3.Up * 2.85f : u.Enemy.Pos + Vector3.Up * HitHeight(u.Enemy);
        var diff = goal - u.Pos; var bearing = Xz(diff).Angle();
        if (u.Kind == 1 || aurelia && u.Kind==0) u.Turret = Mathf.LerpAngle(u.Turret, bearing, Clamp01(dt * 6));
        if (u.Reload > 0 || diff.LengthSquared() > range * range) return;
        if (u.Kind == 2 && Abs(Mathf.AngleDifference(u.Facing, bearing)) > 1.12f) return;
        int type = strait ? u.Kind : u.Kind == 2 ? (logic.Next(3) == 0 ? 2 : 3) : u.Kind == 1 ? (u.Row % 2 == 0 ? 3 : 1) : (u.Row % 9 == 0 ? 3 : 0);
        float fireAngle = u.Kind == 1 ? u.Turret : u.Facing;
        var from = u.Pos + Yaw(fireAngle) * (u.Kind == 1 ? new Vector3(2.88f, 1.53f, 0) : u.Kind == 2 ? new Vector3(1.55f, 0, 0) : new Vector3(1.21f, 1.16f, .2f));
        if(aurelia && u.Kind!=2)
        {
            from=Muzzle(u);
            if(u.Kind==1 && u.Row%2==0)type=3;
        }
        var s = new Shot
        {
            From = from,
            To = goal,
            Type = type,
            Life = type == 3 ? .30f : Max(.16f, diff.Length() / (type == 2 ? 24 : 57)),
            Power = aurelia && !massBattle ? (u.Kind==0?11:u.Kind==1?77:28) : (u.Kind == 0 ? 7 : 34),
            Target = objective ? null : u.Enemy,
            Structure = objective ? u.Objective : null,
            Team = u.Team
        };
        shots.Add(s); launches++; u.Kick = 1;
        if(aurelia) Cue(u.Kind==0?1:2,from);
        u.Reload = u.Kind == 0 ? Rnd(logic, 4.8f, 8.8f) : u.Kind == 1 ? Rnd(logic, 2, 3.9f) : .84f;
        if(aurelia && !massBattle && u.Kind==0)u.Reload*=.41f;
        FX(from, 3, .17f, u.Kind == 0 ? .76f : 1.6f);
    }
    void FX(Vector3 where, int style, float life, float size)
    {
        if (effects.Count >= 450) return;
        effects.Add(new Puff
        {
            Pos = where,
            Style = style,
            Life = life,
            Size = size,
            Velocity = style == 0 ? new(.67f, 1.55f, 0) : style == 1 ? new(.33f, .56f, 0) : Vector3.Zero
        });
    }
    void Blow(Vector3 p, float scale)
    {
        if(aurelia)
        {
            Cue(3,p);
            var floor=Ground(Xz(p));
            if(floor.Y>.19f && p.Y-floor.Y<2.8f)
                marks[lastMark++%marks.Length]=(floor,4.8f*scale,time);
        }
        FX(p, 2, strait ? 1.23f : .83f, scale * 5); FX(p, 3, .45f, scale * 6);
        for (int j = 0; j < 4; j++)
            FX(p + new Vector3(Rnd(cosmetic, -1, 1), .55f, Rnd(cosmetic, -1, 1)) * scale, 0, Rnd(cosmetic, 2, 4), scale * 4.3f);
    }
    void Wreck(Site b)
    {
        if (b.Down) return;
        b.Hp = 0; b.Age = 0; fallen++;
        var impact=Ground(b.Pos)+Vector3.Up*3;
        if(strait) impact+=ScreenPlane.Z*(b.Width*(aurelia?.28f:.47f));
        Blow(impact, 1.43f);
        foreach (var u in units) if (u.Objective == b) u.Objective = null;
        Message((b.Team == 0 ? "West  /  " : "East  /  ") + b.Label + " destroyed");
    }
    void Hit(Shot s)
    {
        if (s.Type==4) {ShellDamage(s.To);return;}
        if (s.Type == 1 || s.Type == 2) Blow(s.To, .66f);
        else FX(s.To, s.Type == 3 ? 3 : 1, .34f, 1.13f);
        var b = s.Structure;
        if (b != null && !b.Down)
        {
            if (b.Hp <= s.Power) Wreck(b); else b.Hp -= s.Power;
        }
        var a = s.Target;
        if (a == null || !a.Alive) return;
        a.Hp -= s.Power;
        if (a.Alive) return;
        chosen.Remove(a); a.Selected = false; a.Death = 0;
        if (a.Kind == 1) Blow(a.Pos + Vector3.Up, 1.18f);
        if (a.Kind == 2) FX(a.Pos, 2, .82f, 3.4f);
    }
    static Vector3 Projectile(Shot s)
    {
        float k = Clamp01(s.T / s.Life);
        return s.From.Lerp(s.To, k) + Vector3.Up * (4 * k * (1 - k) * (s.Type == 2 ? 3 : s.Type == 1 ? 1.38f : 0));
    }
    // Reserve the footprint shortly before construction. Direct any occupants beyond
    // the foundation so a fresh building can never trap a unit on a blocked cell.
    void BeginRebuild(Site b)
    {
        SetFootprint(b, true);
        foreach (var u in units)
        {
            if (!u.Alive || u.Kind == 2 || !Occupies(b,u.Point) || !nav.IsPointSolid(Cell(u.Point))) continue;
            u.Hold = false; u.Next = 0;
            u.Route = [(Vector2)FreeCell(u.Point)];
        }
    }
    void Tick(float dt)
    {
        time += dt; orderTime -= dt;
        RequestPaths();
        foreach (var a in units)
        {
            a.Prev = a.Pos; a.Kick = Max(0, a.Kick - 4 * dt); a.Reload -= dt;
            a.CachePose();
            if (!a.Alive)
            {
                float prev = a.Death; a.Death += dt;
                if (a.Kind == 2 && prev < 1.12f)
                {
                    var dest = a.Pos + Yaw(a.Facing) * Vector3.Right * (7 * dt);
                    float level = Max(.25f, Ground(Xz(dest)).Y);
                    dest.Y = Max(level, dest.Y - 12 * dt);
                    a.Pos = dest; a.Pitch = -.78f; a.Roll += dt * 4;
                    if (dest.Y <= level + .01f) { Blow(dest, 1.18f); a.Death = 1.15f; }
                    else FX(dest, 0, .66f, 2.37f);
                }
                if (a.Death > 11) Spawn(a);
                continue;
            }
            if (a.Kind == 2) Fly(a, dt); else GroundMove(a, dt);
            Aim(a, dt);
        }
        Separate();
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var s = shots[i]; s.T += dt;
            if (s.Target is { Alive: true } && (s.Type == 2 || s.Type == 3)) s.To = s.Target.Pos + Vector3.Up * HitHeight(s.Target);
            if (s.T >= s.Life) { Hit(s); shots.RemoveAt(i); }
            else { shots[i] = s; if (s.Type == 2) FX(Projectile(s), 0, .51f, .79f); }
        }
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            var f = effects[i]; f.T += dt;
            if (f.T >= f.Life) effects.RemoveAt(i); else effects[i] = f;
        }
        // Recurring artillery exercise, so the demo can run unattended through multiple rebuilds.
        if (time >= nextStrike)
        {
            var b = sites[new[] { 6, 3, 9, 0, 7, 4, 8, 1, 5, 2 }[strikes % 10]];
            nextStrike += 14; strikes++;
            if (!b.Down) shots.Add(new Shot
            {
                From = Ground(b.Pos) + new Vector3(b.Team == 1 ? -19 : 19, 18, -18),
                To = Ground(b.Pos) + Vector3.Up * 2,
                Life = 1.38f,
                Power = 2000,
                Team = 1 - b.Team,
                Structure = b,
                Type = 2
            });
            if (strikes % 2 == 1)
            {
                var jet = units.Find(u => u.Kind == 2 && u.Team == 1 && u.Alive);
                if (jet != null) shots.Add(new Shot
                {
                    From = Ground(sites[2].Pos) + Vector3.Up * 8,
                    To = jet.Pos,
                    Life = 2.64f,
                    Power = 410,
                    Team = 0,
                    Target = jet,
                    Type = 2
                });
            }
        }
        foreach (var b in sites)
        {
            float prev = b.Age; b.Age += dt;
            if (b.Down)
            {
                if(strait && b.Age<1.1f)
                {
                    ReadOnlySpan<float> stages=[.28f,.59f,.94f];
                    foreach(float mark in stages)
                    {
                        if(prev>=mark || b.Age<mark) continue;
                        float lateral=mark<.5f ? -.21f : mark<.8f ? .26f : .05f;
                        var p=Ground(b.Pos)+new Vector3(lateral*b.Width,1.94f,b.Width*.41f);
                        FX(p,2,1.32f,b.Width*.49f);
                    }
                }
                if (b.Age < 2 && cosmetic.Next(3) != 0)
                    FX(Ground(b.Pos) + new Vector3(Rnd(cosmetic, -3.5f, 3.5f), .6f, Rnd(cosmetic, -3, 3)+(strait?b.Width*.37f:0)), 1, 2.3f, 5.1f);
                if (prev < 2 && b.Age >= 2) SetFootprint(b, false);
                if (prev < 16 && b.Age >= 16) BeginRebuild(b);
                if (b.Age >= 19)
                {
                    if (units.Exists(u => u.Alive && u.Kind != 2 && Occupies(b,u.Point) && nav.IsPointSolid(Cell(u.Point))))
                    {
                        BeginRebuild(b); continue;
                    }
                    b.Hp = 965; b.Age = 0; SetFootprint(b, true); Message(b.Label + " under construction");
                }
            }
            else if(aurelia && b.Art==3 && b.Age>3.4f && cosmetic.Next(7)==0)
            {
                float x=cosmetic.Next(2)==0?-1.479f:1.479f;
                var p=b.Pad.Point(x*b.Pad.Scale,-1.744f*b.Pad.Scale);
                FX(new(p.X,b.Pad.Top+6.565f*b.Pad.Scale,p.Y),0,2.64f,2.42f);
            }
            else if (((strait ? !aurelia && b.Art == 9 : b.Kind == 3) || b.Hp < 500) && cosmetic.Next(12) == 0)
            {
                var stack = aurelia ? new Vector3(0,b.Pad.Model.Top*b.Width*.62f,0) :
                    strait && b.Art == 9 ? new Vector3(.175f * b.Width, b.Width, 0) : Yaw(b.Angle) * new Vector3(-2.4f, b.Kind == 3 ? 8 : 4, -1);
                FX(Ground(b.Pos) + stack, 0, 3.5f, 2.9f);
            }
        }
        if (time >= nextScout) { nextScout = time + .26f; Scout(); }
        if(aurelia)UpdateCampaign(dt);
    }
}
