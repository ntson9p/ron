using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Hud : Control
    {
        internal Battle Game;
        readonly Color panel = new("112329f5"), ink = new("091920eb"), gold = new("e9c27b"), white = new("f7f2db"), light = new("bdcfc7"), line = new("52625d"), blue = new("63e4ea"), red = new("fa785e");
        readonly SystemFont text = new() { FontNames = ["Segoe UI", "Arial"], FontWeight = 600 };
        readonly SystemFont title = new() { FontNames = ["Georgia", "Cambria"], FontWeight = 700 };
        Texture2D map;
        const int Pixels = 192;
        readonly byte[] chartData = new byte[Pixels * Pixels * 4];
        ImageTexture dots;
        float painted = -10;
        bool oldFog;
        int oldCount;
        internal Rect2 Chart;
        readonly List<(Rect2 rect, Key key)> buttons = new();
        string tip;
        float W => Size.X;
        float H => Size.Y;
        public override void _Ready()
        {
            map=Game.aurelia ? Game.fieldChart : GD.Load<Texture2D>("res://assets/chart.png");
            if(Game.aurelia) TextureFilter=TextureFilterEnum.LinearWithMipmaps;
        }
        void Words(string str, float x, float y, int pt, Color col, bool fancy = false, float width = -1)
        {
            DrawString(fancy ? title : text, new(x, y), str, width < 0 ? HorizontalAlignment.Left : HorizontalAlignment.Center, width, pt, col);
        }
        void Plate(Rect2 r, Color? bg = null)
        {
            DrawRect(new Rect2(r.Position + new Vector2(2, 4), r.Size), new Color(0, 0, 0, .27f));
            DrawRect(r, bg ?? panel);
            DrawRect(r, line, false, 1);
            DrawLine(r.Position, r.Position + new Vector2(r.Size.X, 0), gold.Darkened(.22f), 1);
        }
        void Dia(Vector2 p, float s, Color color)
        {
            DrawColoredPolygon([p + new Vector2(0, -s), p + new Vector2(s, 0), p + new Vector2(0, s), p - new Vector2(s, 0)], color);
        }
        void Button(float x, float y, float w, string str, Key key, bool active, string hint)
        {
            Rect2 r = new(x, y, w, 32); buttons.Add((r, key));
            bool over = r.HasPoint(Game.mouse);
            if (over) tip = hint;
            DrawRect(r, active ? C("276069") : over ? C("33464a") : ink);
            DrawRect(r, over || active ? gold : line, false, 1);
            Words(str, x, y + 21, 13, over || active ? gold : white, false, w);
        }
        internal bool Press(Vector2 p)
        {
            for(int n=buttons.Count-1;n>=0;n--) if (buttons[n].rect.HasPoint(p)) { Game.Action(buttons[n].key); return true; }
            return false;
        }
        Vector2 ToChart(Vector2 p) => Chart.Position + (p / 176 + Vector2.One * .5f) * Chart.Size;
        void PaintChart()
        {
            if (dots != null && oldCount == Game.chosen.Count && oldFog == Game.showFog && Abs(Game.time - painted) < .15f) return;
            painted = Game.time; oldFog = Game.showFog; oldCount = Game.chosen.Count;
            Array.Clear(chartData);
            void Mark(Vector2 p, int r, Color c)
            {
                int x = (int)((p.X + 88) * Pixels / 176), y = (int)((p.Y + 88) * Pixels / 176);
                for (int v = Math.Max(y - r, 0); v <= Math.Min(y + r, Pixels - 1); v++)
                    for (int u = Math.Max(x - r, 0); u <= Math.Min(x + r, Pixels - 1); u++)
                    {
                        int i = 4 * (v * Pixels + u);
                        chartData[i] = (byte)c.R8; chartData[i + 1] = (byte)c.G8; chartData[i + 2] = (byte)c.B8; chartData[i + 3] = 255;
                    }
            }
            var tree = C("334e36");
            foreach (var t in Game.forest) Mark(t.pos, 1, tree);
            foreach (var site in Game.sites)
            {
                if (site.Down || site.Team == 1 && !Game.Seen(site.Pos)) continue;
                Mark(site.Pos, 4, ink); Mark(site.Pos, 2, site.Team == 0 ? blue : red);
            }
            foreach (var u in Game.units)
            {
                if (!u.Alive || u.Team == 1 && !Game.Seen(u.Point)) continue;
                Mark(u.Point, u.Kind == 2 ? 2 : 1, u.Selected ? white : u.Team == 0 ? blue : red);
            }
            using var img = Image.CreateFromData(Pixels, Pixels, false, Image.Format.Rgba8, chartData);
            if (dots == null) dots = ImageTexture.CreateFromImage(img); else dots.Update(img);
        }
        void DrawChart()
        {
            int sz = H > 700 ? 161 : 128;
            Chart = new(23, H - sz - 23, sz, sz);
            Plate(Chart.Grow(6));
            DrawTextureRect(map, Chart, false, new Color(.68f, .73f, .71f));
            if(Game.strait)
            {
                var grey=C("c8b995aa");
                foreach(int z in new[]{-29,0,29}) DrawLine(ToChart(new(-57,z)),ToChart(new(57,z)),grey,2);
                foreach(int x in new[]{-36,36}) DrawLine(ToChart(new(x,-42)),ToChart(new(x,42)),grey,2);
            }
            PaintChart();
            DrawTextureRect(dots, Chart, false);
            Vector2 corner = Game.Delta(Size * .5f);
            DrawRect(new Rect2(ToChart(Game.focus - corner), corner * 2 * sz / 176), white, false, 1.25f);
            DrawRect(Chart, ink, false, 1);
            DrawRect(new Rect2(23, Chart.Position.Y, sz, 18), ink);
            Words(Game.strait ? "AZURE STRAIT" : "THREE BRIDGES", 24, Chart.Position.Y + 13, 11, gold, false, sz - 2);
        }
        readonly Dictionary<int,ImageTexture> ringTextures = new();
        // Rasterize the ellipse once per size and batch units as tinted quads.
        // This keeps a 150-unit selection off the polyline tessellation path.
        void Ring(Vector2 p, float r, Color color)
        {
            if (p.X < -r || p.X > W+r || p.Y < -r || p.Y > H+r) return;
            float squash=Sin(Tilt);
            int radius = Math.Clamp((int)Round(r/3)*3,6,174);
            int w=radius+3, h=(int)Ceiling(radius*squash)+3;
            if (!ringTextures.TryGetValue(radius, out var ring))
            {
                var pixels = new byte[4*w*h*4];
                for(int j=0;j<2*h;j++)
                for(int i=0;i<2*w;i++)
                {
                    float x=i+.5f-w, y=(j+.5f-h)/squash;
                    float d=Sqrt(x*x+y*y);
                    float gap=Abs(d-radius)*d/Sqrt(x*x+y*y/(squash*squash));
                    int offset=4*(i+j*2*w);
                    pixels[offset]=pixels[offset+1]=pixels[offset+2]=255;
                    pixels[offset+3]=(byte)(255*Clamp01(1.36f-gap));
                }
                using var image=Image.CreateFromData(w*2,h*2,false,Image.Format.Rgba8,pixels);
                ring=ImageTexture.CreateFromImage(image);
                ringTextures[radius]=ring;
            }
            var extent=new Vector2(w,h)*(r/radius);
            DrawTextureRect(ring,new Rect2(p-extent,2*extent),false,color);
        }
        void Field()
        {
            foreach (var a in Game.chosen)
            {
                var p = Game.Project(Game.Ground(a.Point));
                if (a.Kind == 2)
                {
                    var top = Game.Project(a.Pos); DrawDashedLine(p, top, white, 1.3f, 5f); Ring(top, Game.orderScale * 3.3f, blue);
                }
                Ring(p, Max(6, (a.Kind == 0 ? Game.aurelia?1.26f:.86f : 2.55f) * Game.orderScale), blue);
                if (Game.chosen.Count < 40)
                {
                    var k = Game.Project(a.Pos) - new Vector2(13, (Game.aurelia && a.Kind!=2?5.13f*RigScale(a):a.Kind == 0 ? 1.93f : 2.5f) * Game.orderScale);
                    DrawRect(new(k, new Vector2(26, 4)), ink);
                    DrawRect(new(k + Vector2.One, new Vector2(24 * a.Hp / a.MaxHp, 2)), blue);
                }
            }
            if (Game.orderTime > 0) Ring(Game.Project(Game.Ground(Game.marker)), Game.orderScale * (1 + Game.orderTime * 2.2f), gold);
            if (Game.dragging)
            {
                var r = new Rect2(Game.dragFrom, Game.mouse - Game.dragFrom).Abs();
                DrawRect(r, new Color(.3f, .89f, .91f, .13f)); DrawRect(r, blue, false, 1.3f);
            }
        }
        void Commands()
        {
            var g = Game;
            float w = 369, x = W - w - 17, y = H - 94;
            Plate(new(x, y, w, 77));
            string selected = g.chosen.Count > 0 ? g.chosen.Count + " SELECTED" : "WESTERN GUARD";
            Dia(new(x + 19, y + 21), 6, blue); Words(selected, x + 34, y + 26, 13, white);
            Words(g.chosen.Count == 0 ? "Drag to select" : "Right-click to order", x + 205, y + 26, 13, light, false, 160);
            Button(x + 10, y + 36, 91, "1   Rifles", Key.Key1, g.chosen.Count > 0 && g.chosen.TrueForAll(u => u.Kind == 0), "Select all friendly infantry");
            Button(x + 106, y + 36, 93, "2   Tanks", Key.Key2, g.chosen.Count > 0 && g.chosen.TrueForAll(u => u.Kind == 1), "Select the tank platoon");
            Button(x + 204, y + 36, 81, "3   Air", Key.Key3, g.chosen.Count > 0 && g.chosen.TrueForAll(u => u.Kind == 2), "Select all friendly aircraft");
            Button(x + 290, y + 36, 69, "X  Hold", Key.X, false, "Halt ground movement");
            if (W > 980)
            {
                float left = Chart.End.X + 19;
                Plate(new(left, H - 57, 227, 40));
                Button(left + 4, H - 53, 68, "F   Fog", Key.F, g.showFog, "Toggle observer and west vision");
                Button(left + 76, H - 53, 89, "C   Follow", Key.C, g.follow != null, "Track a friendly aircraft");
                Button(left + 169, H - 53, 54, "H   ?", Key.H, false, "Show controls");
                if (g.toastTime <= 0)
                {
                    float mid = (left + 227 + x) / 2;
                    Plate(new(mid - 87, H - 57, 174, 40));
                    Button(mid - 83, H - 53, 166, g.time >= g.nextVolley ? "V    Pulse volley" : $"Recharging    {Ceiling(g.nextVolley - g.time):0}s", Key.V, g.time >= g.nextVolley, "Both sides fire energy weapons");
                }
            }
        }
        void Header()
        {
            var g = Game;
            Plate(new(17, 16, 235, 64));
            Dia(new(49, 48), 23, gold); Dia(new(49, 48), 20, C("195457"));
            for (int i = 0; i < 3; i++) DrawLine(new(37 + i * 3, 41 + 6 * i), new(61 - i * 3, 41 + 6 * i), white, 2.3f);
            Words("FARWATER", 85, 48, 23, white, true);
            Words(g.strait ? "MODERN ERA    /    J   TOWN" : "THE COPPER COAST", 87, 66, 11, gold);
            int l = 0, r = 0;
            foreach (var u in g.units) if (u.Alive) { if (u.Team == 0) l++; else r++; }
            if (W > 825)
            {
                float x = W * .5f - 156;
                Plate(new(x, 16, 312, 44));
                int t = (int)g.time;
                Words($"{t / 60:00}:{t % 60:00}", x + 111, 44, 17, white, false, 90);
                Dia(new(x + 19, 37), 6, blue); Dia(new(x + 293, 37), 6, red);
                Words("WEST   " + l, x + 32, 42, 14, blue);
                Words((g.showFog ? "?" : r.ToString()) + "   EAST", x + 206, 42, 14, red, false, 76);
                DrawRect(new(x, 57, 116f * l / 158, 3), blue);
                DrawRect(new(x + 312 - 116f * (g.showFog ? 1 : r / 157f), 57, 116f * (g.showFog ? 1 : r / 157f), 3), red);
            }
            Plate(new(W - 260, 16, 243, 44));
            Button(W - 254, 22, 82, g.currentFps + " FPS", Key.P, g.stats, "Performance details");
            Button(W - 167, 22, 67, g.pace.ToString("0.#") + "×", Key.Tab, g.pace != 1, "Change simulation speed");
            Button(W - 95, 22, 72, g.paused ? "Play" : "Pause", Key.Space, g.paused, "Space   /   toggle pause");
        }
        void Overlay()
        {
            var g = Game;
            if (g.stats)
            {
                float x = W - 291;
                Plate(new(x, 70, 274, 182));
                Words("PERFORMANCE", x + 14, 97, 15, gold);
                Words($"Frame interval   {g.frameMs:0.0} ms", x + 14, 121, 14, white);
                Words($"Draw calls   {(int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}     Effects   {g.effects.Count}", x + 14, 143, 14, white);
                Words($"Units   {g.units.Count}     Shots   {g.launches}", x + 14, 165, 14, white);
                Words($"3D scale   {g.GetViewport().Scaling3DScale:0%}    /    OpenGL", x + 14, 187, 14, light);
                Button(x + 14, 205, 245, "E    " + (g.economy ? "Economy" : "Native") + "    /    change detail", Key.E, g.economy, "Adjust rendering quality");
            }
            if (g.toastTime > 0 && W > 1100)
            {
                float y = H - 56;
                Plate(new(W / 2 - 133, y, 266, 36)); Words(g.toast, W / 2 - 131, y + 23, 14, white, false, 262);
            }
            if (!string.IsNullOrEmpty(tip))
            {
                float x = Mathf.Clamp(g.mouse.X - 115, 10, W - 251), y = g.mouse.Y < H / 2 ? g.mouse.Y + 29 : g.mouse.Y - 42;
                Plate(new(x, y, 241, 32)); Words(tip, x, y + 21, 13, white, false, 241);
            }
            if (!g.help) return;
            DrawRect(new(Vector2.Zero, Size), new Color(.02f, .07f, .10f, .55f));
            float left = W / 2 - 251, top = H / 2 - 210;
            Plate(new(left, top, 502, 420));
            Words("Field manual", left + 27, top + 46, 25, white, true);
            Words("H    /    CLOSE", left + 385, top + 41, 12, gold);
            string[] items = ["Drag   /   Shift", "Select west units or add to a group", "Right-click", "Move, attack or redirect a flight", "WASD   /   Wheel", "Pan and zoom toward the pointer", "Middle drag", "Move the map", "1   2   3   /   X", "Rifles, tanks, aircraft  /  hold position", "C   /   Home", "Track aircraft  /  overview", "F   /   B", "Toggle fog  /  collapse hovered building", "Space   /   Tab", "Pause  /  change speed", "P   /   E", "Performance  /  economy mode", "F2   /   R", "Hide interface  /  restart exercise", "Esc", "Deselect troops or leave camera mode"];
            for (int i = 0; i < items.Length; i += 2)
            {
                Words(items[i], left + 27, top + 88 + 14 * i, 14, gold);
                Words(items[i + 1], left + 196, top + 88 + 14 * i, 14, white);
            }
            Words("V   Pulse volley        /        F11   Fullscreen", left + 27, top + 399, 13, light);
        }
        public override void _Draw()
        {
            buttons.Clear(); tip = "";
            if (Game == null || Game.cinema) return;
            if(Game.aurelia){CampaignHud();return;}
            Field(); DrawChart(); Commands(); Header(); Overlay();
        }
    }
}
