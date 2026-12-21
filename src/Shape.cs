using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace Farwater;

// Geometry is authored in local metres. +X is forward for every mobile unit.
internal class Shape
{
    readonly List<Vector3> points = new(), normals = new();
    readonly List<Vector2> uv = new();
    readonly List<Color> colors = new();
    public float Joint;
    // Shared, smooth normals around tapered elliptical loops. Only the end
    // caps need separate vertices. UV.x selects a joint for the gait shader.
    public void Tube(Vector3 a, Vector3 b, float r0, float r1, Color albedo, int sides=6, float depth=1)
    {
        var axis=(b-a).Normalized();
        var tangent=axis.Cross(Abs(axis.Z)>.91f ? Vector3.Right:Vector3.Back).Normalized();
        var across=tangent.Cross(axis);
        int start=points.Count;
        void Add(Vector3 v,Vector3 n) {points.Add(v);normals.Add(n);colors.Add(albedo);uv.Add(new(Joint,0));}
        Vector3 U(int i, float ratio) => Cos(i*Tau/sides)*tangent+Sin(i*Tau/sides)*across*ratio;
        for(int i=0;i<sides;i++)
        {
            var d=U(i,depth); var n=(U(i,1/depth)+axis*((r0-r1)/(a-b).Length())).Normalized();
            Add(a+r0*d,n); Add(b+r1*d,n);
        }
        for(int i=0;i<sides;i++)
        {
            int u=start+i*2, v=start+(i+1)%sides*2;
            indices.Add(u);indices.Add(u+1);indices.Add(v);
            indices.Add(v);indices.Add(u+1);indices.Add(v+1);
            if(i==0 || i==sides-1)continue;
            indices.Add(start);indices.Add(u);indices.Add(v);
            indices.Add(start+1);indices.Add(v+1);indices.Add(u+1);
        }
    }
    readonly List<int> indices=new();
    public static Color C(string hex) => new Color(hex);
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col)
    {
        var n = (b - a).Cross(c - a).Normalized();
        void Add(Vector3 p) { indices.Add(points.Count); points.Add(p); normals.Add(n); uv.Add(new(Joint, 0)); colors.Add(col); }
        Add(a); Add(b); Add(c);
    }
    public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
    { Tri(a, b, c, col); Tri(c, d, a, col); }
    public void Box(float x, float y, float z, float w, float h, float d, Color color, float tilt = 0)
        => Block(new(x, y, z), new(w, h, d), new Basis(Vector3.Back, tilt), color);
    public void Block(Vector3 p, Vector3 size, Basis basis, Color col)
    {
        Vector3 x = basis.X * (size.X * .5f), y = basis.Y * (size.Y * .5f), z = basis.Z * (size.Z * .5f);
        void Side(Vector3 n, Vector3 u, Vector3 v)
        { var o = p + n; Face(o - u - v, o + u - v, o + u + v, o - u + v, col); }
        Side(x, y, z); Side(-x, z, y); Side(y, z, x); Side(-y, x, z); Side(z, x, y); Side(-z, y, x);
    }
    public void Beam(Vector3 a, Vector3 b, float width, Color col, float depth = 0)
    {
        var v = b - a;
        var y = v.Normalized();
        var x = (Abs(y.Z) > .96f ? Vector3.Up : Vector3.Back).Cross(y).Normalized();
        Block((a + b) * .5f, new(width, v.Length(), depth > 0 ? depth : width), new Basis(x, y, x.Cross(y)), col);
    }
    public void Frustum(float x, float y, float z, float bottom, float top, float h, int sides, Color color, float stretch = 1, float spin = 0)
    {
        Vector3 center = new(x, y, z);
        Vector3 V(int i, float r, float dy)
        {
            float a = i * Tau / sides + spin;
            return center + new Vector3(r * Cos(a), dy, r * Sin(a) * stretch);
        }
        for (int i = 0; i < sides; i++)
        {
            var a = V(i, bottom, 0); var b = V(i + 1, bottom, 0); var c = V(i + 1, top, h); var d = V(i, top, h);
            Tri(a, d, b, color);
            if (top > 0) { Tri(b, d, c, color); Tri(d, center + Vector3.Up * h, c, color); }
        }
    }
    public void Rock(Vector3 p, Vector3 r, Color col, int sides = 7)
    {
        Vector3 V(int i, float h, float scale)
        {
            float a = (i + .32f * h) * Tau / sides;
            return p + new Vector3(Cos(a) * scale * r.X, h * r.Y, Sin(a) * r.Z * scale);
        }
        for (int i = 0; i < sides; i++)
        {
            var a = V(i, -.55f, .82f); var b = V(i + 1, -.55f, .82f);
            var c = V(i + 1, .1f, 1); var d = V(i, .1f, 1);
            var e = V(i, .68f, .66f); var f = V(i + 1, .68f, .66f);
            Face(a, d, c, b, col); Face(d, e, f, c, col);
            Tri(e, p + Vector3.Up * r.Y, f, col); Tri(a, b, p - Vector3.Up * r.Y, col);
        }
    }
    public ArrayMesh Mesh(Material material)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Index] = indices.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.TexUV] = uv.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, material);
        return mesh;
    }
}

internal class Batch
{
    readonly MultiMesh group;
    public readonly MultiMeshInstance3D Node;
    readonly float[] dataBuffer;
    readonly int capacity;
    readonly List<(Transform3D transform, Color tint, Color custom)> scenery;
    int count;
    public Batch(Node root, Mesh mesh, int capacity, string name, bool fixedScenery = false)
    {
        this.capacity = capacity;
        dataBuffer = new float[capacity * 20];
        if (fixedScenery) scenery = new();
        group = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            UseColors = true,
            Mesh = mesh,
            InstanceCount = capacity,
            VisibleInstanceCount = 0
        };
        Node = new MultiMeshInstance3D { Multimesh = group, Name = name, ExtraCullMargin = 4, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        root.AddChild(Node);
    }
    public void Add(Transform3D t, Color? color = null, Color? data = null)
    {
        if (scenery != null) { scenery.Add((t, color ?? Colors.White, data ?? default)); return; }
        Store(t, color ?? Colors.White, data ?? Colors.Transparent);
    }
    // Write rows in the MultiMesh 3D buffer layout. Upload a single array per material.
    void Store(Transform3D t, Color c, Color custom)
    {
        if (count >= capacity) return;
        int i = 20 * count++;
        var b = t.Basis; var a = dataBuffer;
        a[i] = b.X.X; a[i + 1] = b.Y.X; a[i + 2] = b.Z.X; a[i + 3] = t.Origin.X;
        a[i + 4] = b.X.Y; a[i + 5] = b.Y.Y; a[i + 6] = b.Z.Y; a[i + 7] = t.Origin.Y;
        a[i + 8] = b.X.Z; a[i + 9] = b.Y.Z; a[i + 10] = b.Z.Z; a[i + 11] = t.Origin.Z;
        a[i + 12] = c.R; a[i + 13] = c.G; a[i + 14] = c.B; a[i + 15] = c.A;
        a[i + 16] = custom.R; a[i + 17] = custom.G; a[i + 18] = custom.B; a[i + 19] = custom.A;
    }
    public void Cull(Vector2 center, Vector2 bounds)
    {
        foreach (var v in scenery)
        {
            var p = v.transform.Origin;
            if (Abs(p.X - center.X) < bounds.X && Abs(p.Z - center.Y) < bounds.Y)
                Store(v.transform, v.tint, v.custom);
        }
        Flush();
    }
    public void Flush()
    {
        if (count != 0) group.Buffer = dataBuffer;
        group.VisibleInstanceCount = count; count = 0;
    }
}
