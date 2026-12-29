using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    static ArrayMesh ReadShell(System.IO.BinaryReader reader,int n,ShaderMaterial finish,ref int triangles,
        Func<Color,Color> palette=null){
        Vector3 Read()=>new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
        var vertices=new Vector3[n*4];var normals=new Vector3[n*4];var paint=new Color[n*4];
        var atlas=new Vector2[n*4];var indices=new int[n*6];int k=0;
        for(int j=0;j<n*4;j+=4){
            var tint=Color.Color8(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
            if(palette!=null)tint=palette(tint);
            var normal=Read();
            for(int q=j;q<j+4;q++){vertices[q]=Read();normals[q]=normal;paint[q]=tint;}
            float a=reader.ReadSingle(),b=reader.ReadSingle(),c=reader.ReadSingle(),d=reader.ReadSingle();
            atlas[j]=new(a,b);atlas[j+1]=new(c,b);atlas[j+2]=new(c,d);atlas[j+3]=new(a,d);
            indices[k++]=j;indices[k++]=j+1;indices[k++]=j+2;
            if(vertices[j+2]!=vertices[j+3]){indices[k++]=j;indices[k++]=j+2;indices[k++]=j+3;}
        }
        Array.Resize(ref indices,k);
        triangles+=k/3;
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices;
        arrays[(int)Mesh.ArrayType.Normal]=normals;
        arrays[(int)Mesh.ArrayType.Color]=paint;
        arrays[(int)Mesh.ArrayType.TexUV]=atlas;
        arrays[(int)Mesh.ArrayType.Index]=indices;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        mesh.SurfaceSetMaterial(0,finish);
        return mesh;
    }
    internal partial class Harbor
    {
        bool models;
        int quayTriangles;
        readonly List<(MeshInstance3D Node,int Site)> buildings=new();
        static readonly Vector3 dishCenter=Point(new Vector2(1168.5f,556.14f),109);
        void LoadQuay(){
            using var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(
                Godot.FileAccess.GetFileAsBytes("res://assets/dock/quay.dat")));
            if(reader.ReadInt32()!=0x51555932)throw new InvalidOperationException("Invalid quay data");
            ImageTexture Lighting(){
                int w=reader.ReadInt32(),h=reader.ReadInt32();
                using var map=Image.CreateFromData(w,h,false,Image.Format.Rg8,reader.ReadBytes(w*h*2));
                return ImageTexture.CreateFromImage(map);
            }
            finish=Mat("dock/building");
            finish.SetShaderParameter("lightmap",Lighting());
            var grain=new byte[256*256];
            new System.Random(238).NextBytes(grain);
            using var grainMap=Image.CreateFromData(256,256,false,Image.Format.R8,grain);
            grainMap.GenerateMipmaps();
            finish.SetShaderParameter("patina",ImageTexture.CreateFromImage(grainMap));
            yard.SetShaderParameter("solid",true);
            groundLight=Lighting();
            yard.SetShaderParameter("irradiance",groundLight);
            int count=reader.ReadInt32();
            for(int i=0;i<count;i++){
                string title=System.Text.Encoding.ASCII.GetString(reader.ReadBytes(40)).TrimEnd('\0');
                int site=reader.ReadInt32(),n=reader.ReadInt32();
                var mesh=ReadShell(reader,n,finish,ref quayTriangles);
                buildings.Add((app.Put(mesh,title,Transform3D.Identity),site));
            }
            foreach(var _ in exhibits)floors.Add((reader.ReadSingle(),Lighting()));
        }
        ShaderMaterial finish;
        ImageTexture groundLight;
        void UpdateQuay(){
            finish.SetShaderParameter("sweep",clock*.41f);
            for(int i=0;i<buildings.Count;i++){
                var (node,site)=buildings[i];
                if(site<0)continue;
                if(site>=4){node.Visible=damage[site-4]>.31f;continue;}
                float t=damage[site];
                node.Visible=t<1;
                Basis r=i==7?Yaw(clock*.41f):Basis.Identity;
                Vector3 offset=i==7?dishCenter-r*dishCenter:Vector3.Zero;
                if(t>0){
                    var axis=Point(sites[site]);
                    var tilt=new Basis(Vector3.Back,(site%2==0?.24f:-.28f)*t);
                    offset=axis+tilt*(offset-axis)-Vector3.Up*(t*t*192);
                    r=tilt*r;
                }
                node.Transform=new(r,offset);
            }
        }
    }
}
