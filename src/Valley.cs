using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;

internal partial class Battle
{
    const float Tilt = .59f;
    float Bend(float z) => aurelia ? -.415f*z + 2.38f*Sin(.13f*z) - 1.52f*Sin(.21f*z)
        : .16f * z + 4 * Cos(.09f * z) + 2 * Sin(.055f * z);
    float Bank(float z) => aurelia ? 6.69f-1.42f*Cos(z*.21667f)+.38f*Sin(z*.66f)+.17f*Sin(z*1.47f)
        : 4.35f + .62f * Cos(.215f * z) + .43f * Sin(.47f * z);
    static float Clamp01(float t) => Mathf.Clamp(t, 0, 1);
    float Land(float x, float z)
    {
        if (aurelia) return Ridge(x,z);
        float f = Clamp01((Max(Abs(x), Abs(z)) - 43) * .045f);
        return .4f + .17f * Sin(x * .23f) * Cos(z * .24f) + f * (1.4f + 1.95f * Sin(x * .16f + z * .035f) + 2.26f * Cos(z * .195f)) * Clamp01((Abs(x - Bend(z)) - 7) / 15)
            - 1.15f * Clamp01((Bank(z) + .94f - Abs(x - Bend(z))) * .76f);
    }
    static int Span(float z) => Math.Clamp((int)Round(z / 29), -1, 1) * 29;
    bool OnBridge(Vector2 p) => aurelia ? OnArch(BridgeLocal(p)) : Abs(p.Y - Span(p.Y)) <= 3.03f && Abs(p.X - Bend(Span(p.Y))) <= 9.01f;
    Vector3 Ground(Vector2 p)
    {
        if (aurelia)
        {
            var local=BridgeLocal(p);
            return new(p.X,OnArch(local) ? Deck(local.X) : FloorHeight(p),p.Y);
        }
        float y = Land(p.X, p.Y);
        if (OnBridge(p)) y = Max(y, .88f - .4f * Pow(Abs(p.X - Bend(Span(p.Y))) / 9, 2));
        return new(p.X, y, p.Y);
    }
    static Vector2 Xz(Vector3 p) => new(p.X, p.Z);
    static Basis Yaw(float angle) => new(Vector3.Up, -angle);
    static Transform3D At(Vector3 p, float yaw = 0, float scale = 1) => new(Yaw(yaw).Scaled(Vector3.One * scale), p);
    static float Rnd(Random r, float lo, float hi) => lo + (hi - lo) * r.NextSingle();
    static Color White(float a = 1) => new(1, 1, 1, a);
    static ShaderMaterial Mat(string file)
    {
        return new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/" + file + ".gdshader") };
    }
    ShaderMaterial solid, foot, flag, river;
    ShaderMaterial haze, blast, glow;
    readonly AStarGrid2D nav = new();
    readonly List<(Vector2 pos, float size)> forest = new();
    readonly List<Batch> scenery = new();
    readonly List<(Batch batch, Mesh detail, Mesh light)> variants = new();
    Batch groundTufts;
    void Variant(Batch batch, Mesh light)
    {
        variants.Add((batch, batch.Node.Multimesh.Mesh, light));
    }
    Vector2 lastEye = new(999, 999), lastRange;
    Batch Scenery(Mesh m, int capacity, string label)
    {
        var b = new Batch(this, m, capacity, label, true); scenery.Add(b); return b;
    }
    void CullView()
    {
        var extent = Delta(screen * .5f);
        if (focus.DistanceSquaredTo(lastEye) < 6 && extent.DistanceSquaredTo(lastRange) < 3) return;
        lastEye = focus; lastRange = extent;
        foreach (var layer in scenery) layer.Cull(focus + new Vector2(0, 3), extent + new Vector2(6, 13));
    }
    static Vector2I Cell(Vector2 pos) => new((int)Round(Mathf.Clamp(pos.X, -82, 82)), (int)Round(Mathf.Clamp(pos.Y, -82, 82)));
    Vector2I FreeCell(Vector2 p)
    {
        var c = Cell(p);
        if (!nav.IsPointSolid(c)) return c;
        for (int r = 1; r <= 24; r++) for (int j = -r; j <= r; j++)
            {
                foreach (int k in new[] { -r, r })
                {
                    var a = c + new Vector2I(j, k); var b = c + new Vector2I(k, j);
                    if (nav.IsInBoundsv(a) && !nav.IsPointSolid(a)) return a;
                    if (nav.IsInBoundsv(b) && !nav.IsPointSolid(b)) return b;
                }
            }
        return Cell(new(0, 0));
    }
    MeshInstance3D Put(Mesh m, string name, Transform3D t)
    {
        var item = new MeshInstance3D { Mesh = m, Name = name, Transform = t, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(item); return item;
    }
    void Surface()
    {
        const int nx = TerrainN, nz = TerrainN;
        int count = (nx + 1) * (nz + 1);
        var points = new Vector3[count]; var tex = new Vector2[count]; var cols = new Color[count];
        var idx = new int[nx * nz * 6]; int n = 0;
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
            {
                var u = new Vector2(i / (float)nx, j / (float)nz);
                int k = j * (nx + 1) + i;
                float z = 176 * u.Y - 88, x = 176 * u.X - 88;
                float h = Land(x, z);
                points[k] = new(x, Max(h, .045f), z);
                tex[k] = u;
                float light = Mathf.Clamp(.99f + .24f * (Land(x + 1, z) - Land(x - 1, z)) - .17f * (Land(x, z + 1) - Land(x, z - 1)), .69f, 1.24f);
                cols[k] = new(Clamp01(light * .78f), Clamp01(Abs(x - Bend(z)) / (Bank(z) * 1.3f)), 0);
                if (i == nx || j == nz) continue;
                idx[n++] = k; idx[n++] = k + 1; idx[n++] = k + nx + 1;
                idx[n++] = k + 1; idx[n++] = k + nx + 2; idx[n++] = k + nx + 1;
            }
        var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points; arrays[(int)Mesh.ArrayType.Index] = idx;
        arrays[(int)Mesh.ArrayType.TexUV] = tex; arrays[(int)Mesh.ArrayType.Color] = cols;
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        if (aurelia) ValleyFloor();
        else if (strait) CoastSurface();
        else river.SetShaderParameter("turf", GD.Load<Texture2D>("res://assets/meadow.png"));
        mesh.SurfaceSetMaterial(0, river);
        Put(mesh, "Lowlands", Transform3D.Identity);
    }
    void Bridge(int z)
    {
        var m = new Shape(); var wood = C("99633c"); var light = C("ca9661");
        for (int i = -15; i <= 15; i++)
        {
            float x = i * .574f;
            float y = .77f - .4f * x * x / 81;
            m.Box(x, y, 0, .56f, .19f, 6.4f, i % 3 == 0 ? light : C("b58652"));
            foreach (int k in new[] { 1, -1 })
            {
                m.Box(x, y - .13f, k * 2.95f, .59f, .46f, .34f, wood);
                if (i % 5 == 0)
                {
                    m.Box(x, y - .17f, k * 3.07f, .35f, 2.18f, .38f, wood);
                    m.Box(x, y + .91f, k * 3.07f, .4f, .17f, .42f, C("edd8ab"));
                    if (i < 15) m.Beam(new(x, y + .53f, k * 3.07f), new(x + 2.87f, .77f - .4f * (x + 2.87f) * (x + 2.87f) / 81 + .53f, k * 3.07f), .13f, wood);
                }
            }
        }
        Put(m.Mesh(solid), "TimberSpan", At(new(Bend(z), 0, z)));
    }
    static QuadMesh Card(Material mat, bool flat = false)
    {
        var quad = new QuadMesh { Size = Vector2.One, Material = mat };
        if (flat) quad.Orientation = PlaneMesh.OrientationEnum.Y;
        return quad;
    }
    void Landscape()
    {
        solid = Mat("solid"); foot = Mat("solid"); flag = Mat("solid");
        if (strait) { solid.SetShaderParameter("weathered",true); foot.SetShaderParameter("weathered",true); }
        foot.SetShaderParameter("infantry", true); flag.SetShaderParameter("standard", true);
        river = Mat(aurelia ? "aurelia/valley" : strait ? "strait/waterfront" : "river");
        haze = Mat("overlay"); blast = Mat("overlay"); glow = Mat("overlay");
        haze.SetShaderParameter("sheet", GD.Load<Texture2D>("res://assets/shade.png"));
        blast.SetShaderParameter("sheet", GD.Load<Texture2D>("res://assets/bursts.png"));
        blast.SetShaderParameter("animated", true);
        glow.SetShaderParameter("sheet", GD.Load<Texture2D>("res://assets/shade.png"));
        glow.SetShaderParameter("glowing", true);
        haze.RenderPriority = -5; blast.RenderPriority = 1; glow.RenderPriority = 2;
        Surface();
        nav.Region = new Rect2I(-82, -82, 165, 165); nav.CellSize = Vector2.One;
        nav.DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles; nav.Update();
        for (int z = -82; z <= 82; z++) for (int x = -82; x <= 82; x++)
            {
                bool wall = Abs(x - Bend(z)) <= Bank(z) + .83f && Abs(z - Span(z)) > 2;
                if(aurelia) wall = Abs(x-Bend(z)) < Bank(z)+.83f && !OnArch(BridgeLocal(new(x,z)),2.15f);
                nav.SetPointSolid(new(x, z), wall);
            }
        if (aurelia) { DressValley(); return; }
        if (strait) { CoastScenery(); return; }
        foreach (int z in new[] { -29, 0, 29 }) Bridge(z);
        var rng = new Random(661);
        var shade = Scenery(Card(haze, true), 3500, "CanopyShadows");
        var species = new Batch[7];
        for (int i = 0; i < 7; i++)
        {
            species[i] = Scenery(Models.Tree(i).Mesh(solid), 540, "Wood" + i);
            Variant(species[i], Models.LightTree(i).Mesh(solid));
        }
        var stone = new Shape();
        stone.Rock(new(0, .17f, 0), new(.87f, .73f, .69f), C("a59778"));
        stone.Rock(new(.59f, .11f, .45f), new(.51f, .46f, .41f), C("7b7e73"), 5);
        var rocks = Scenery(stone.Mesh(solid), 830, "Boulders");
        var grass = new Shape();
        for (int j = 0; j < 7; j++)
        {
            var p = new Vector3(Rnd(rng, -.41f, .4f), 0, Rnd(rng, -.34f, .31f));
            grass.Tri(p, p + new Vector3(.16f, 0, 0), p + new Vector3(Rnd(rng, -.22f, .25f), Rnd(rng, .21f, .62f), -.09f), C(j % 2 == 0 ? "ded578" : "98a449"));
        }
        var reeds = groundTufts = Scenery(grass.Mesh(solid), 2950, "MeadowGrasses");
        for (int i = 0; i < 2700; i++)
        {
            Vector2 p = new(Rnd(rng, -82, 82), Rnd(rng, -82, 82));
            if (Abs(p.X - Bend(p.Y)) < Bank(p.Y) + .4f || OnBridge(p)) continue;
            reeds.Add(At(Ground(p), Rnd(rng, -.52f, .52f), Rnd(rng, .55f, 1.56f)));
        }
        for (int i = 0; i < 680; i++)
        {
            float z = Rnd(rng, -84, 84);
            Vector2 p = new(Bend(z) + (rng.Next(2) * 2 - 1) * (Bank(z) + Rnd(rng, -.44f, 1.51f)), z);
            if (i % 5 == 0) p = new(Rnd(rng, -83, 83), Rnd(rng, -83, 83));
            if (OnBridge(p) || Abs(z - Span(z)) < 4) continue;
            var b = Ground(p);
            float s = Rnd(rng, .22f, 1.05f);
            rocks.Add(At(b, rng.NextSingle() * 6, s));
            shade.Add(Shadow(b, 1.92f * s, 1.8f * s));
        }
        for (int cl = 0; cl < 173; cl++)
        {
            var core = new Vector2(Rnd(rng, -84, 84), Rnd(rng, -87, 87));
            int main = rng.Next(7);
            for (int j = 0; j < 16; j++)
            {
                Vector2 p = core + new Vector2(Rnd(rng, -6, 6), Rnd(rng, -5, 5));
                if (Abs(p.X) > 87 || Abs(p.Y) > 87 || Abs(p.X - Bend(p.Y)) < Bank(p.Y) + 2.66f) continue;
                float side = Abs(p.X);
                if (side < 40 && Abs(p.Y) < 36) continue;
                if (side < 52 && Abs(p.Y - Span(p.Y)) < 5) continue;
                if (sites.Exists(b => b.Pos.DistanceSquaredTo(p) < 64)) continue;
                int speciesId = j % 5 == 0 ? rng.Next(7) : main;
                var pos = Ground(p);
                float s = Rnd(rng, .51f, 1.36f);
                species[speciesId].Add(At(pos, rng.NextSingle() * 6, s), White().Darkened(Rnd(rng, 0, .13f)));
                shade.Add(Shadow(pos + new Vector3(s, .01f, -.55f * s), 6.45f * s, 5 * s));
                if (s > .88f && side > 18 && Abs(p.Y - Span(p.Y)) > 5)
                {
                    forest.Add((p, s)); nav.SetPointSolid(Cell(p));
                }
            }
        }
        foreach (var b in sites) SetFootprint(b, true);
    }
    static Transform3D Shadow(Vector3 p, float width, float depth) => new(Basis.Identity.Scaled(new Vector3(width, 1, depth)), p + Vector3.Up * .075f);
    static int Footprint(Site site) => site.Art >= 0 ? (int)Round(site.Width * .4f) : site.Kind == 0 ? 3 : site.Kind == 4 ? 6 : 5;
    static bool Occupies(Site b,Vector2 p) => b.Pad!=null ? b.Pad.Distance(p)<=1 : p.DistanceTo(b.Pos)<=Footprint(b)+1;
    void SetFootprint(Site site, bool block)
    {
        int r = aurelia ? (int)Ceiling(site.Pad.Half.Length()+.5f) : Footprint(site);
        for (int x = -r; x <= r; x++) for (int z = -r; z <= r; z++)
                if (aurelia ? site.Pad.Blocks(site.Pos+new Vector2(x,z)) : x*x+z*z <= (r+.55f)*(r+.55f))
                {
                    var cell = Cell(site.Pos + new Vector2(x, z));
                    if (!block && aurelia && (permanent.Contains(cell) || sites.Exists(other => other != site && (!other.Down || other.Age < 2 || other.Age >= 16) &&
                        other.Pad.Blocks(cell)))) continue;
                    nav.SetPointSolid(cell, block);
                }
    }
}
