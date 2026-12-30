using Godot;
using System;
using static System.MathF;

namespace Farwater;
internal partial class Battle
{
    sealed partial class Ember
    {
        const int H=2048;
        readonly float[] heights=new float[H*H];
        ShaderMaterial sand;
        Texture2D grain;
        static ShaderMaterial Surface(string id)=>new(){Shader=GD.Load<Shader>($"res://assets/ember/{id}.gdshader")};
        static ImageTexture Layer(int w,int h,byte[] bytes,Image.Format format=Image.Format.Rgba8,bool mips=false){
            using var im=Image.CreateFromData(w,h,false,format,bytes);
            if(mips)im.GenerateMipmaps();
            return ImageTexture.CreateFromImage(im);
        }
        void Terrain(){
            Village();
            sand=Surface("sand");
            var noise=new byte[512*512*4];
            new Random(412).NextBytes(noise);
            grain=Layer(512,512,noise,Image.Format.Rgba8,true);
            sand.SetShaderParameter("noise_tex",grain);
            var mesh=town.Mesh(sand);town=null;
            using var arr=mesh.SurfaceGetArrays(0);
            var points=arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var indices=arr[(int)Mesh.ArrayType.Index].AsInt32Array();
            var data=new byte[H*H*4];
            // Orthographic height fields from the sun, above, and the actual
            // camera. The last field resolves a pointer to the topmost surface.
            Vector3 Q(Vector3 p,int mode)=>mode switch{
                0=>new(p.X+192+p.Y*.43f,p.Z+220+p.Y*1.2f,p.Y),
                1=>new(p.X+192,p.Z+220,p.Y),
                _=>new(p.X+192,p.Z*S-p.Y*U+400,p.Y)
            };
            for(int mode=0;mode<=2;mode++){
                Array.Clear(heights);
                for(int j=0;j<indices.Length;j+=3){
                    var a=Q(points[indices[j]],mode);var b=Q(points[indices[j+1]],mode);var c=Q(points[indices[j+2]],mode);
                    if(a.Z<=0&&b.Z<=0&&c.Z<=0)continue;
                    var low=a.Min(b).Min(c);var high=a.Max(b).Max(c);
                    int l=Math.Max(0,(int)low.X),r=Math.Min(H-1,(int)high.X);
                    int top=Math.Max(0,(int)low.Y),end=Math.Min(H-1,(int)high.Y);
                    var e=b-a;var f=c-a;float d=e.X*f.Y-e.Y*f.X;
                    if(Abs(d)<.00001f)continue;
                    for(int y=top;y<=end;y++){
                        float u=((l+.5f-a.X)*f.Y-(y+.5f-a.Y)*f.X)/d;
                        float v=((y+.5f-a.Y)*e.X-(l+.5f-a.X)*e.Y)/d;
                        for(int x=l;x<=r;x++,u+=f.Y/d,v-=e.Y/d){
                            if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
                            int n=y*H+x;
                            heights[n]=Max(heights[n],a.Z+u*e.Z+v*f.Z);
                        }
                    }
                }
                if(mode<2)for(int i=0;i<heights.Length;i++)data[i*4+mode]=(byte)Math.Clamp((int)Round(heights[i]),0,255);
            }
            // Third channel records compressed sand and tread marks.
            void Track(float x,float y,float u,float v,int weight){
                var a=OnGround(x,y);
                var delta=OnGround(u,v)-a;
                var dir=delta.Normalized();var across=dir.Cross(Vector3.Up);
                for(float i=-110;i<delta.Length()+150;i+=.53f)for(int lane=-1;lane<=1;lane+=2){
                    float center=lane*22+2*Sin(i*.012f);
                    for(float d=-6;d<=6;d+=.83f){
                        var p=a+dir*i+across*(center+d);
                        int ix=(int)(p.X+192),iz=(int)(p.Z+220);
                        if(ix<0||ix>=H||iz<0||iz>=H)continue;
                        int q=4*(iz*H+ix)+2;
                        int s=(int)(weight*(.56f+R()*.47f)*(Abs(d)>4||Abs(d)<1?1:.5f)*(i%4<1?.72f:1));
                        data[q]=(byte)Math.Min(255,data[q]+s);
                    }
                }
            }
            Track(-150,4,1221,751,39);Track(-20,29,1350,905,47);Track(-20,320,514,29,68);
            Track(214,220,259,377,41);Track(923,62,992,559,27);Track(933,204,1264,906,31);
            Track(1245,612,1444,912,42);Track(0,383,533,35,41);Track(56,34,158,604,41);
            sand.SetShaderParameter("land",Layer(H,H,data));
            app.AddChild(new MeshInstance3D{Mesh=mesh,Name="The crossing",CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            GD.Print($"Ember: {indices.Length/3} triangles");
        }
        Vector3 Contact(Vector2 map){
            int x=Math.Clamp((int)Floor(map.X+192),0,H-1);
            int y=Math.Clamp((int)Floor(map.Y+400),0,H-1);
            return OnGround(map.X,map.Y,heights[y*H+x]);
        }
    }
}
