using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    readonly Batch[,] batches = new Batch[2, 4];
    bool distant;
    Batch shadows, planes, smoke, streak, flashes, debris;
    Batch fireballs;
    MeshInstance3D veil;
    ImageTexture fogTexture;
    readonly byte[] fogBytes = new byte[128 * 128 * 4];
    static readonly Basis ScreenPlane = new(Vector3.Right, -Tilt);
    readonly Dictionary<(int kind, int index), Transform3D[]> falls = new();

    // Sample each rigid part once into a transform clip. No runtime rigid bodies or joints.
    Transform3D[] BakeFall(int kind, int index, Vector3 pivot)
    {
        if (falls.TryGetValue((kind, index), out var cached)) return cached;
        var clip = new Transform3D[61];
        var r = new Random(kind * 401 + index * 7);
        float delay = r.NextSingle() * .29f;
        float angle = (r.NextSingle() - .5f) * 1.64f;
        var away = new Vector3(pivot.X + .05f, 0, pivot.Z - .14f).Normalized();
        for (int f = 0; f <= 60; f++)
        {
            float u = Clamp01((f / 60f - delay) / .71f);
            float t = Min(1, u * u * 1.68f);
            var rot = new Basis(Vector3.Forward, angle * t) * new Basis(Vector3.Up, .37f * angle * t);
            var center = pivot.Lerp(new Vector3(pivot.X, .35f + .093f * index, pivot.Z) + away * 1.24f, t);
            center.Y += .36f * Max(0, Sin((u - .77f) * 14)) * (u > .77f ? 1 : 0);
            var basis = rot.Scaled(new(1 - .23f * t, 1 - .85f * t, 1 - .19f * t));
            clip[f] = index == 0 ? Transform3D.Identity : new Transform3D(basis, center - basis * pivot);
        }
        return falls[(kind, index)] = clip;
    }
    void CreateView()
    {
        if(aurelia)MakeWalkers();
        for (int i = 0; i < 2; i++)
        {
            batches[i, 2] = new(this, (strait ? Modern.Falcon(i) : Models.Flyer(i)).Mesh(solid), 3, "Kestrel" + i);
            if(aurelia)continue;
            batches[i, 0] = new(this, (strait ? Modern.Rifleman(i) : Models.Soldier(i)).Mesh(foot), 150, "Rifles" + i);
            Variant(batches[i, 0], Models.LightSoldier(i).Mesh(foot));
            batches[i, 1] = new(this, (strait ? Modern.ArmourUnit(i, false) : Models.Tank(i, false)).Mesh(solid), 5, "Hull" + i);
            batches[i, 3] = new(this, (strait ? Modern.ArmourUnit(i, true) : Models.Tank(i, true)).Mesh(solid), 5, "Gun" + i);
        }
        var buildings = Mat("solid"); buildings.SetShaderParameter("facade", true);
        if (!strait) foreach (var b in sites)
        {
            var parts = Models.Structure(b.Kind, b.Team);
            b.Parts = new MeshInstance3D[parts.Count]; b.Rest = new Transform3D[parts.Count];
            var home = At(Ground(b.Pos), b.Angle);
            for (int i = 0; i < parts.Count; i++)
            {
                var mesh = parts[i].Mesh(buildings);
                BakeFall(b.Kind, i, mesh.GetAabb().GetCenter());
                b.Rest[i] = home;
                b.Parts[i] = Put(mesh, b.Label + i, home);
            }
            if (b.Kind == 2) b.Banner = Put(Models.Banner(b.Team).Mesh(flag), "Colours", At(home.Origin + Vector3.Up * 11.48f));
        }
        shadows = new(this, Card(haze, true), 700, "Contact");
        planes = new(this, Card(Mat("airshadow"), true), 5, "AircraftSilhouettes");
        var brick = new Shape();
        brick.Box(0, 0, 0, .51f, .31f, .35f, C("ad8359"));
        debris = new(this, brick.Mesh(solid), 370, "LooseMasonry");
        smoke = new(this, Card(blast), 500, "Flipbooks");
        flashes = new(this, Card(glow), 320, "Flare");
        if (strait)
        {
            var plume = Mat("strait/flash");
            plume.SetShaderParameter("plumes",GD.Load<Texture2D>("res://assets/strait/plumes.png"));
            plume.RenderPriority=2;
            fireballs = new(this,Card(plume),500,"ShockAndFire");
        }
        var light = Mat("tracer"); light.RenderPriority = 3;
        streak = new(this, Card(light), 640, "Tracers");
        var map = Image.CreateFromData(128, 128, false, Image.Format.Rgba8, fogBytes);
        fogTexture = ImageTexture.CreateFromImage(map); map.Dispose();
        var mist = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoTexture = fogTexture,
            RenderPriority = 5
        };
        veil = Put(new PlaneMesh { Size = new(176, 176), Material = mist }, "Recon", At(new(0, 1.21f, 0)));
        veil.Visible = showFog;
    }
    void Scout()
    {
        if (fogTexture == null) return;
        Array.Clear(visible);
        void Disc(Vector2 p, int radius)
        {
            int xx = (int)((p.X + 88) * 128 / 176), yy = (int)((p.Y + 88) * 128 / 176);
            for (int y = MaxI(0, yy - radius); y <= Math.Min(127, yy + radius); y++)
                for (int x = MaxI(0, xx - radius); x <= Math.Min(127, xx + radius); x++)
                {
                    int sq = (x - xx) * (x - xx) + (y - yy) * (y - yy);
                    if (sq <= radius * radius) { visible[y * 128 + x] = true; explored[y * 128 + x] = 1; }
                }
        }
        foreach (var u in units) if (u.Team == 0 && u.Alive) Disc(u.Point, u.Kind == 2 ? 13 : 10);
        foreach (var b in sites) if (b.Team == 0 && !b.Down) Disc(b.Pos, 14);
        if (!showFog) return;
        for (int i = 0; i < visible.Length; i++)
        {
            fogBytes[i * 4] = 8; fogBytes[i * 4 + 1] = 25; fogBytes[i * 4 + 2] = 38;
            fogBytes[i * 4 + 3] = (byte)(visible[i] ? 0 : explored[i] > 0 ? 128 : 226);
        }
        using var image = Image.CreateFromData(128, 128, false, Image.Format.Rgba8, fogBytes);
        fogTexture.Update(image);
    }
    static int MaxI(int a, int b) => Math.Max(a, b);
    bool Seen(Vector2 p) => !showFog || visible[Math.Clamp((int)((p.Y + 88) * 128 / 176), 0, 127) * 128 + Math.Clamp((int)((p.X + 88) * 128 / 176), 0, 127)];
    void ToggleFog() { showFog = !showFog; veil.Visible = showFog; Scout(); Message(showFog ? "West reconnaissance" : "Observer vision"); }
    static Transform3D Billboard(Vector3 p, float w) => new(ScreenPlane.Scaled(Vector3.One * w), p);
    void Beam(Vector3 a, Vector3 b, float width, Color tint)
    {
        var axis = b - a;
        if (axis.LengthSquared() < .0001f) return;
        var y = ScreenPlane.Z.Cross(axis).Normalized();
        if (y.LengthSquared() < .05f) return;
        streak.Add(new(new Basis(axis, y * width, axis.Normalized().Cross(y)), (a + b) * .5f), tint);
    }
    void RenderBattle(float alpha)
    {
        if(aurelia && !economy && distant!=(size>32))
        {
            distant=size>32;
            foreach(var v in variants)v.batch.Node.Multimesh.Mesh=distant?v.light:v.detail;
        }
        CullView();
        river.SetShaderParameter("clock_time", time); flag.SetShaderParameter("clock_time", time);
        Vector2 bounds = Delta(screen * .5f) + new Vector2(6, 9);
        foreach (var b in sites)
        {
            bool seen = b.Team == 0 || Seen(b.Pos);
            if(aurelia)b.Pad.Shadow.Visible=seen && (!b.Down || b.Age<.87f);
            float build = b.Down ? 1 : Clamp01(.02f + b.Age / 3.4f);
            if (b.Banner != null) b.Banner.Visible = seen && !b.Down && build > .97f;
            if (strait) { if (seen) DrawCoastSite(b, build); }
            else for (int i = 0; i < b.Parts.Length; i++)
            {
                var part = b.Parts[i];
                part.Visible = seen; if (!seen) continue;
                if (b.Down)
                {
                    var clip = falls[(b.Kind, i)];
                    part.Transform = b.Rest[i] * clip[Math.Clamp((int)(b.Age * 30), 0, 60)];
                }
                else
                {
                    var home = b.Rest[i];
                    part.Transform = new(home.Basis.Scaled(new(1, build, 1)), home.Origin);
                }
            }
            if (seen && !strait) shadows.Add(Shadow(Ground(b.Pos) + new Vector3(2.2f, .12f, -1.78f), b.Kind == 0 ? 13 : 18, b.Kind == 0 ? 10 : 15));
            if (seen && b.Down && (!strait || b.Age < 2.5f)) for (int j = 0; j < 34; j++)
                {
                    float t = Clamp01((b.Age - j % 8 * .068f) / 1.52f);
                    if (t <= 0) continue;
                    float angle = j * 2.395f;
                    Vector2 flat = b.Pos + Vector2.FromAngle(angle) * (2 + (j % 9) * .56f) * t;
                    float h = 2.3f * (1 - t) + (3.4f + j % 5) * 4 * t * (1 - t);
                    float scale = strait ? (.37f+.152f*(j%5))*Clamp01(2.5f-b.Age) : 1;
                    debris.Add(new Transform3D((Yaw(angle + t * 11) * new Basis(Vector3.Right, t * angle)).Scaled(Vector3.One*scale), Ground(flat) + Vector3.Up * (h + .19f)));
                }
        }
        foreach (var a in units)
        {
            if (a.Kind != 2 && (Abs(a.Pos.X - focus.X) > bounds.X || Abs(a.Pos.Z - focus.Y) > bounds.Y)) continue;
            if (a.Team == 1 && !Seen(a.Point)) continue;
            Vector3 pos = a.Prev.Lerp(a.Pos, alpha);
            float yaw=aurelia ? Mathf.LerpAngle(a.LastYaw,a.Facing,alpha):a.Facing;
            var basis = Yaw(yaw);
            if(aurelia && a.Kind!=2){Walk(a,pos,basis,alpha);continue;}
            Color shade = a.Alive ? White() : C("6f6461");
            if (a.Kind == 0)
            {
                if (!a.Alive)
                {
                    if (a.Death > 4.8f) continue;
                    basis *= new Basis(Vector3.Back, Clamp01(a.Death * 2.42f) * 1.51f); pos.Y += .12f;
                }
                float cycle=aurelia?Mathf.Lerp(a.LastPhase,a.Phase+(a.Phase<a.LastPhase?1:0),alpha):a.Phase;
                batches[a.Team, 0].Add(new(basis, pos), shade, new Color(cycle%1,a.Travel,a.Kick,a.Id%3==0?1:0));
                shadows.Add(Shadow(pos + new Vector3(.37f, 0, -.28f), 2.02f, 1.39f));
            }
            else if (a.Kind == 1)
            {
                var incline=Basis.Identity;
                if(aurelia)
                {
                    var span=Xz(basis.X)*1.61f;
                    float dh=Ground(Xz(pos)+span).Y-Ground(Xz(pos)-span).Y;
                    incline=new Basis(basis.Z,Mathf.Clamp(Atan2(dh,3.22f),-.228f,.228f));
                    if(a.Alive && a.Travel>.5f)pos.Y+=.023f*Sin(a.Phase*Tau);
                }
                batches[a.Team, 1].Add(new(incline*basis, pos), shade);
                float k = a.Alive ? 0 : Clamp01(a.Death * 1.64f);
                Vector3 basePos = pos + new Vector3(k * .88f, 1 + .97f * Sin(k * PI) - k * .43f, k * .64f);
                var turret=incline*Yaw(aurelia?Mathf.LerpAngle(a.LastGun,a.Turret,alpha):a.Turret);
                batches[a.Team, 3].Add(new(turret * new Basis(Vector3.Right, k * 1.14f), basePos-turret.X*(aurelia?a.Kick*.153f:0)), shade);
                shadows.Add(Shadow(pos, 5.56f, 4.68f));
                if (strait) shadows.Add(Shadow(pos+new Vector3(.6f,.097f,-.32f),6.62f,5.13f));
            }
            else
            {
                if (!a.Alive && a.Death >= 1.12f) continue;
                basis *= new Basis(Vector3.Back, Mathf.Lerp(a.LastPitch,a.Pitch,alpha)) * new Basis(Vector3.Right,Mathf.Lerp(a.LastRoll,a.Roll,alpha));
                batches[a.Team, 2].Add(new(basis, pos), shade);
                var p = Xz(pos) + new Vector2(.42f, -.25f) * pos.Y;
                var at = Ground(p); at.Y = Max(.045f, at.Y);
                var shadow = new Transform3D(Yaw(a.Facing) * Basis.Identity.Scaled(new(7, 1, 7)), at + Vector3.Up * (strait ? .35f : .21f));
                planes.Add(shadow, White(Mathf.Clamp(1.1f - (strait ? .029f : .046f) * pos.Y, .36f, .95f)));
                for (int k=-1;k<=1;k+=2)
                {
                    Vector3 jet = pos + basis * (strait ? new Vector3(-2.66f,0,k*.621f) : new Vector3(-1.82f, 0, k*.88f));
                    Beam(jet, jet - basis.X * .9f, .32f, C("ffac52"));
                    if (strait) flashes.Add(Billboard(jet,.82f),C("ffa451"));
                    if (!economy) Beam(jet - basis.X, jet - basis.X * 3.7f, .14f, new Color(.78f, .93f, 1, .25f));
                }
            }
        }
        if (strait) FlushCoast();
        foreach (var batch in batches) batch?.Flush();
        if(aurelia){foreach(var part in rigs)part.Flush();walkerShadows.Flush();}
        shadows.Flush(); planes.Flush(); debris.Flush();
        int index = 0;
        foreach (var f in effects)
        {
            if (!Seen(Xz(f.Pos)) || (economy && f.Style == 0 && ++index > 14)) continue;
            int frame = f.Style * 16 + Math.Clamp((int)(f.T / f.Life * 16), 0, 15);
            float scale = f.Size * (economy ? .8f : 1);
            if (strait && (f.Style == 2 || f.Style == 0))
            {
                float fraction=Clamp01(f.T/f.Life);
                var puff=f.Pos+f.Velocity*f.T;
                bool fire=f.Style==2;
                float phase=fire ? Min(1,1.26f*fraction) : .875f+fraction*.125f;
                float fade=fire ? 1-Mathf.SmoothStep(.59f,1,fraction) : .61f*(1-fraction);
                float width=scale*(fire ? .41f+.76f*Sqrt(fraction) : .23f+.79f*fraction);
                if(fire) puff.Y+=fraction*scale*.38f;
                fireballs.Add(Billboard(puff,width),White(fade),new Color(phase,0,0,1));
                if(fire && fraction<.33f)
                {
                    var warm=C("ff892f"); warm.A=.65f-fraction*1.9f;
                    flashes.Add(Billboard(puff,scale*1.82f),warm);
                }
                continue;
            }
            smoke.Add(Billboard(f.Pos + f.Velocity * f.T, scale), White(), new Color(frame / 63f, 0, 0, 1));
        }
        foreach (var s in shots)
        {
            if (!Seen(Xz(s.From)) || !Seen(Xz(s.To))) continue;
            Vector3 p = Projectile(s);
            var dir = (s.To - s.From).Normalized();
            Color tint = s.Team == 0 ? C("31e9ff") : C("ff5124");
            if (s.Type == 3)
            {
                if(aurelia)
                {
                    float t=Clamp01((s.T-Step*(1-alpha))/s.Life);
                    float start=Clamp01(t*1.35f-.35f);
                    float end=Clamp01(t*1.35f);
                    var head=s.From.Lerp(s.To,end);
                    var tail=s.From.Lerp(s.To,start);
                    // The broad halo decays behind a moving, white-hot core.
                    tint.A=.16f*(1-t);
                    Beam(s.From,head,Max(.34f,5/orderScale),tint);
                    tint.A=.24f;
                    Beam(tail,head,Max(1.56f,25/orderScale),tint);
                    tint.A=.95f;
                    Beam(tail,head,Max(.46f,8/orderScale),tint);
                    flashes.Add(Billboard(head,1.67f),tint);
                    if(t<.26f)flashes.Add(Billboard(s.From,2.6f-t*8),tint);
                    if(t>.74f)flashes.Add(Billboard(s.To,2.2f+1.12f*Sin(t*13)),tint);
                    continue;
                }
                float fade = 1 - .69f * s.T / s.Life; tint.A = fade;
                Beam(s.From, s.To, Max(.58f, 10 / orderScale), tint);
                flashes.Add(Billboard(s.From, 1.63f), tint);
                flashes.Add(Billboard(s.To, 2.45f), tint);
            }
            else
            {
                Beam(p, p - dir * (s.Type == 0 ? 1.3f : 2.5f), s.Type == 0 ? .16f : .44f, s.Type == 0 ? C("ffda84") : C("ff8b31"));
                if (s.Type != 0) flashes.Add(Billboard(p, 1.22f), C("ffbc4b"));
            }
        }
        streak.Flush(); smoke.Flush(); flashes.Flush(); fireballs?.Flush();
    }
}
