using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;

internal static class Models
{
    public static Color Flag(int team) => C(team == 0 ? "26c0cd" : "ef5838");
    public static Color Coat(int team) => C(team == 0 ? "166187" : "ac3729");
    static readonly Color Dark = C("273444"), Gold = C("ffc264"), Steel = C("86969a"), Linen = C("fff2d1"), Wood = C("73472e");
    // Retain separate joints and the helmet silhouette in the lightweight variants.
    public static Shape LightSoldier(int team)
    {
        Shape m = new();
        for (int k = -1; k <= 1; k += 2)
        {
            m.Joint = k;
            m.Box(.02f, .35f, k * .126f, .235f, .67f, .19f, Dark);
        }
        m.Joint = 0;
        m.Box(0, .92f, 0, .49f, .63f, .52f, Coat(team));
        m.Box(0, 1.35f, 0, .33f, .32f, .32f, C("e7ae79"));
        m.Frustum(0, 1.44f, 0, .30f, .15f, .24f, 5, Flag(team));
        m.Joint = 2;
        m.Box(.09f, 1.12f, 0, .37f, .18f, .69f, Flag(team));
        m.Box(.73f, 1.13f, .19f, 1.06f, .11f, .1f, Dark);
        return m;
    }
    public static Shape LightTree(int kind)
    {
        Shape m = new();
        m.Frustum(0, -.25f, 0, .3f, .15f, 2.73f, 4, Wood);
        var color = C(new[] { "1b5546","2b6849","327353","609739","98a83c","d69035","477f47" }[kind]);
        if (kind < 3)
        {
            m.Frustum(0, .85f, 0, 1.45f, 0, 3.38f, 6, color);
            m.Frustum(0, 2.38f, 0, 1.17f, 0, 3.05f, 6, color.Lightened(.08f));
        }
        else
        {
            m.Rock(new(0, 3, 0), new(1.97f, 1.94f, 1.99f), color, 6);
            m.Rock(new(.45f, 3.85f, .31f), new(1.48f, 1.36f, 1.44f), color.Lightened(.1f), 5);
        }
        return m;
    }
    public static Shape Soldier(int team)
    {
        Shape m = new();
        for (int k = -1; k <= 1; k += 2)
        {
            m.Joint = k;
            m.Box(0, .43f, k * .126f, .216f, .52f, .185f, Dark);
            m.Box(.056f, .14f, k * .126f, .31f, .24f, .21f, C("443332"));
        }
        m.Joint = 0;
        m.Box(0, .92f, 0, .37f, .61f, .51f, Coat(team));
        m.Box(-.2f, .91f, 0, .19f, .45f, .4f, Wood);
        m.Box(-.22f, 1.14f, 0, .2f, .11f, .48f, Linen);
        m.Box(.019f, .78f, 0, .4f, .09f, .54f, Gold);
        m.Box(0, 1.355f, 0, .3f, .31f, .32f, C("e7ae79"));
        m.Box(.055f, 1.44f, 0, .386f, .09f, .38f, Dark);
        m.Frustum(0, 1.48f, 0, .296f, .18f, .185f, 6, Flag(team));
        m.Box(0, 1.66f, 0, .12f, .09f, .18f, Gold);
        m.Joint = 2;
        foreach (int k in new[] { -1, 1 })
        {
            m.Box(.12f, 1.089f, k * .288f, .49f, .2f, .18f, Coat(team), k * .13f);
            m.Box(0, 1.2f, k * .29f, .32f, .15f, .16f, Flag(team));
        }
        m.Box(.478f, 1.13f, .203f, .87f, .118f, .114f, Wood);
        m.Box(.947f, 1.156f, .203f, .53f, .074f, .074f, Dark);
        m.Box(.77f, 1.153f, .203f, .08f, .138f, .136f, Gold);
        return m;
    }
    public static Shape Tank(int team, bool turret)
    {
        Shape m = new();
        var body = team == 0 ? C("397a86") : C("a54a35");
        if (turret)
        {
            m.Frustum(0, 0, 0, .87f, .79f, .33f, 8, Dark);
            m.Frustum(0, .21f, 0, .94f, .76f, .54f, 8, body, .9f, .39f);
            m.Frustum(-.2f, .75f, 0, .42f, .42f, .12f, 9, Flag(team));
            m.Box(-.2f, .83f, 0, .13f, .085f, .63f, Linen);
            m.Box(1.68f, .47f, 0, 2.25f, .21f, .21f, Dark);
            m.Box(1, .47f, 0, .85f, .36f, .37f, Steel);
            m.Box(2.69f, .47f, 0, .4f, .31f, .32f, Gold);
            m.Box(-.49f, 1.1f, .42f, .043f, 1.23f, .043f, Dark);
        }
        else
        {
            m.Box(0, .62f, 0, 3.41f, .82f, 1.85f, body);
            m.Box(.87f, 1.01f, 0, 1.33f, .13f, 1.66f, Flag(team));
            m.Box(-1.18f, 1.043f, 0, .82f, .16f, 1.3f, Dark);
            for (int j = 0; j < 5; j++) m.Box(-1.47f + j * .145f, 1.13f, 0, .05f, .03f, 1.18f, Steel);
            foreach (int k in new[] { -1, 1 })
            {
                m.Box(0, .48f, k, 3.6f, .86f, .54f, Dark);
                m.Box(0, .98f, k, 3.77f, .158f, .6f, body);
                for (int j = -5; j <= 5; j++)
                {
                    m.Box(j * .316f, .5f, k * 1.279f, .233f, .6f, .044f, Steel);
                }
                m.Box(.81f, 1.075f, k, .48f, .057f, .6f, Linen);
                m.Box(1.79f, .79f, k * .86f, .18f, .19f, .23f, Gold);
            }
        }
        return m;
    }
    public static Shape Flyer(int team)
    {
        Shape m = new();
        var wing = Flag(team);
        m.Rock(new(0, 0, 0), new(2.83f, .46f, .54f), C("dbdbce"), 10);
        m.Rock(new(.65f, .34f, 0), new(.85f, .38f, .38f), C("214258"));
        m.Box(-1.78f, .135f, 0, 1.2f, .24f, .69f, Coat(team), .05f);
        foreach (int s in new[] { 1, -1 })
        {
            float k = s;
            m.Face(new(1.3f, .12f, 0), new(-1.21f, .06f, 3.2f * k), new(-1.93f, .02f, 3.18f * k), new(-.99f, .05f, 0), wing);
            m.Face(new(.76f, .15f, k * .64f), new(-.28f, .11f, k * 2), new(-1.53f, .1f, k * 2), new(-1.17f, .11f, k * .64f), Linen);
            m.Box(-.31f, .01f, k * .88f, 2.59f, .43f, .45f, Coat(team));
            m.Box(.6f, .027f, k * .88f, .28f, .46f, .47f, Gold);
            m.Box(-1.65f, .005f, k * .88f, .37f, .31f, .33f, Dark);
            m.Tri(new(-1.41f, .1f, k * .23f), new(-2.44f, 1, k * .45f), new(-2.63f, .10f, k * .35f), wing);
            m.Face(new(-1.34f, .13f, 0), new(-2.27f, .13f, 1.51f * k), new(-2.87f, .14f, k * 1.5f), new(-2.37f, .18f, 0), wing);
        }
        return m;
    }
    public static Shape Tree(int kind)
    {
        Shape m = new();
        var r = new Random(135 + kind);
        m.Frustum(0, -.25f, 0, .29f, .15f, 2.73f, 6, C("694e35"));
        if (kind < 3)
        {
            Color[] pine = { C("1b5546"), C("2b6849"), C("327353") };
            for (int i = 0; i < 4; i++)
            {
                float a = 1.47f - .216f * i;
                m.Frustum(0, .74f + .77f * i, 0, a, .05f, 2.58f - .25f * i, 8, pine[kind].Lightened(.03f * i), 1, i * .36f);
            }
        }
        else
        {
            Color foliage = C(kind == 3 ? "609739" : kind == 4 ? "98a83c" : kind == 5 ? "d69035" : "477f47");
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.39f;
                float rad = i == 8 ? 0 : .65f + r.NextSingle() * .6f;
                float y = i == 8 ? 4.2f : 2.65f + .84f * r.NextSingle();
                m.Rock(new(rad * Cos(a), y, rad * Sin(a)), new(1.18f, 1.30f, 1.19f), foliage.Lightened(.1f * (y - 2.85f)), 6);
            }
        }
        return m;
    }
    public static Shape Banner(int team)
    {
        Shape m = new();
        m.Face(new(0, 0, 0), new(0, 1.02f, 0), new(1.86f, .88f, 0), new(1.74f, -.14f, 0), Flag(team));
        m.Box(.51f, .44f, .012f, .24f, .97f, .034f, Linen);
        m.Box(.7f, .49f, .019f, 1.4f, .16f, .03f, Linen);
        return m;
    }
    static readonly Color Ivory = C("e2cca3"), Stone = C("a5997f"), Coal = C("4a5056");
    // A structure consists of reusable rigid chunks. Each chunk gets its own pivot during a collapse.
    public static List<Shape> Structure(int kind, int team)
    {
        var chunks = new List<Shape>();
        Shape Part() { Shape p = new(); chunks.Add(p); return p; }
        Color roof = team == 0 ? C("317785") : C("c85232"), trim = team == 0 ? C("72b4ae") : C("ee9c54");
        float h = kind == 0 ? 2.84f : kind == 1 ? 3.6f : kind == 2 ? 4.62f : 3.52f;
        float w = kind == 0 ? 5 : kind == 4 ? 10 : 8, d = kind == 0 ? 4 : 6;
        var basePart = Part();
        basePart.Box(0, .06f, 0, w + 1.2f, .64f, d + 1, Stone);
        basePart.Box(0, .39f, 0, w + .46f, .23f, d + .5f, Ivory);
        basePart.Box(0, .2f, d / 2 + .8f, 2.8f, .45f, .68f, Stone);
        basePart.Box(0, .1f, d / 2 + 1.3f, 3, .26f, .48f, Ivory);
        for (int j = 0; j < 4; j++)
        {
            var wall = Part();
            int k = j % 2 == 0 ? 1 : -1;
            bool front = j < 2;
            float span = front ? w : d;
            void Plank(float x, float y, float z, float bw, float bh, float bd, Color c)
            {
                if (front) wall.Box(x, y, k * (d * .5f + z), bw, bh, bd, c);
                else wall.Box(k * (w * .5f + z), y, x, bd, bh, bw, c);
            }
            Plank(0, h * .5f, 0, span, h, .38f, kind >= 3 ? Stone : Ivory);
            Plank(0, h - .13f, .21f, span + .34f, .3f, .24f, Wood);
            Plank(0, .67f, .23f, span, .32f, .21f, Stone);
            if (j == 0)
            {
                float gate = kind == 4 ? w * .76f : 1.72f;
                Plank(0, h * .47f, .23f, gate + .42f, h * .79f, .16f, Wood);
                Plank(0, h * .47f, .33f, gate, h * .7f, .16f, kind == 4 ? Coal : C("4c3629"));
                for (int i = -2; i <= 2; i++) Plank(gate * i / 5f, h * .47f, .44f, .06f, h * .68f, .08f, Stone);
                Plank(0, h * .85f, .52f, gate + .72f, .21f, 1, roof);
            }
            for (float i = -span * .5f + .18f; i <= span * .5f; i += 1.88f)
            {
                if (j == 0 && Abs(i) < (kind == 4 ? 4.3f : 1.36f)) continue;
                Plank(i, h * .54f, .22f, .17f, h * .96f, .21f, Wood);
                if (i + .99f > span * .5f - .34f || j == 0 && Abs(i + .85f) < 1.44f) continue;
                Plank(i + .84f, h * .58f, .22f, .86f, .97f, .11f, Coal);
                Plank(i + .84f, h * .58f, .3f, .58f, .67f, .08f, Gold);
                Plank(i + .84f, h * .58f, .36f, .083f, .69f, .09f, Wood);
                Plank(i + .84f, h * .58f - .5f, .33f, 1, .12f, .26f, Ivory);
            }
        }
        float rise = kind == 4 ? 1.05f : 2.07f;
        for (int k = -1; k <= 1; k += 2)
        {
            var tile = Part();
            float angle = Atan2(rise, d * .5f + .51f);
            var slope = new Basis(Vector3.Right, k * angle);
            var p = new Vector3(0, h + rise * .5f, k * (d * .25f + .255f));
            float len = rise / Sin(angle);
            tile.Block(p, new(w + 1.1f, .3f, len), slope, roof);
            for (int i = 0; i <= 8; i++)
            {
                tile.Block(p + slope * new Vector3(0, .164f, (i / 8f - .5f) * len), new(w + 1.14f, .064f, .072f), slope, i == 0 || i == 8 ? trim : roof.Darkened(.18f));
            }
            for (int i = -2; i <= 2; i++) tile.Block(p + slope * new Vector3(i * w * .243f, .2f, 0), new(.099f, .084f, len), slope, trim);
            tile.Tri(new(w * k * .5f, h, -d * .5f), new(w * k * .5f, h, d * .5f), new(w * k * .5f, h + rise, 0), Ivory);
            tile.Box(0, h + rise, .01f, .0f + w + 1.5f, .24f, .3f, Gold);
        }
        if (kind == 2 || kind == 1)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * w * .47f, z = d * .39f, height = h + (kind == 2 ? 2.6f : 1.1f);
                var tower = Part();
                tower.Frustum(x, .3f, z, 1.41f, 1.17f, height, 8, Stone, 1, .39f);
                tower.Frustum(x, height - .42f, z, 1.18f, 1.55f, .4f, 8, Ivory, 1, .39f);
                tower.Frustum(x, height, z, 1.56f, 1.56f, .67f, 8, roof, 1, .39f);
                for (int k = 0; k < 8; k++)
                {
                    tower.Box(x + 1.3f * Cos(k * .785f), height + .79f, z + 1.3f * Sin(k * .785f), .51f, .56f, .49f, Ivory);
                }
                tower.Box(x, height - .96f, z + 1.1f, .33f, .76f, .13f, Dark);
                tower.Box(x, height * .59f, z + 1.28f, .83f, 2.23f, .14f, Flag(team));
                tower.Box(x, height * .59f, z + 1.37f, .25f, 2.1f, .1f, Gold);
            }
        }
        if (kind == 2)
        {
            var keep = Part();
            keep.Box(0, 6, 0, 3.56f, 4.28f, 3.49f, Ivory);
            keep.Box(0, 7.82f, 0, 4, .38f, 4, Wood);
            keep.Frustum(0, 7.99f, 0, 3.5f, .56f, 2.75f, 4, roof, 1, PI / 4);
            keep.Box(0, 7, 1.76f, 1.35f, 1.38f, .1f, Dark);
            keep.Box(0, 7, 1.85f, .85f, .83f, .13f, Gold, .785f);
            keep.Box(0, 11.45f, 0, .13f, 2.48f, .13f, Wood);
            keep.Frustum(0, 12.56f, 0, .25f, .05f, .43f, 7, Gold);
        }
        else if (kind == 4)
        {
            var parts = Part();
            for (int i = -2; i <= 2; i++) parts.Box(i * 1.37f, 3.1f, 3.61f, .45f, .23f, .19f, Gold);
            parts.Box(0, h + .74f, 2.08f, 2.61f, .12f, .49f, Linen);
            parts.Box(0, h + .74f, 2.08f, .56f, .14f, 1.63f, Linen);
        }
        else
        {
            for (int i = 0; i < (kind == 3 ? 2 : 1); i++)
            {
                var chimney = Part();
                float x = -w * .3f + i * 2, top = kind == 3 ? 7.77f : 5.85f;
                chimney.Frustum(x, h - .5f, -1, .65f, .43f, top - h + .5f, 8, Coal);
                chimney.Frustum(x, top - .83f, -1, .5f, .5f, .41f, 8, trim);
                chimney.Frustum(x, top, -1, .57f, .57f, .34f, 8, Wood);
            }
        }
        return chunks;
    }
}
