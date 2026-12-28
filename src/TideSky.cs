using Godot;
using System;
using System.Collections.Generic;
using System.IO.Compression;
using static System.MathF;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        // Off-line volume projections share their density with the moving shadow footprints.
        readonly record struct CloudBank(Vector2 Start,float Altitude,float Width,float Wind,int Shape);
        static readonly CloudBank[] weather=[
            new(new(66,194),246,329,13.7f,0),new(new(1133,115),278,392,12.8f,1),
            new(new(275,650),256,348,13.1f,3),new(new(1502,484),273,551,13.4f,4),
            new(new(720,329),311,232,16.8f,2),new(new(549,34),316,329,16.6f,5),
            new(new(1888,221),272,383,13.9f,0),new(new(2390,640),357,504,16.1f,3),
            new(new(2193,1016),247,357,12.3f,2),new(new(910,1196),269,565,13.3f,4),
            new(new(2780,293),304,456,16.5f,5),new(new(136,1268),351,355,17.5f,2),
            new(new(2672,1414),286,618,13.4f,1),new(new(1662,1373),292,426,14.1f,3),
            new(new(1797,768),363,251,16.9f,5),new(new(684,854),308,253,16.1f,0),
            new(new(1324,940),247,416,12.8f,1),new(new(586,1518),324,504,16.5f,0),
            new(new(-290,400),271,310,13.6f,4),new(new(3140,863),303,428,15.2f,5)
        ];
        record SkyPair(MeshInstance3D Body,MeshInstance3D Shade,ShaderMaterial Sun,ShaderMaterial Sky);
        readonly List<SkyPair> sky=new();
        void InitWeather(){
            using var file=new System.IO.MemoryStream(Godot.FileAccess.GetFileAsBytes("res://assets/tide/weather.dat"));
            using var unzip=new GZipStream(file,CompressionMode.Decompress);
            using var r=new System.IO.BinaryReader(unzip);
            int w=r.ReadInt32(),h=r.ReadInt32(),n=r.ReadInt32();
            var clouds=new Texture2D[n];
            for(int i=0;i<n;i++){
                using var im=Image.CreateFromData(w,h,false,Image.Format.Rgb8,r.ReadBytes(w*h*3));
                im.GenerateMipmaps();clouds[i]=ImageTexture.CreateFromImage(im);
            }
            foreach(var layer in weather){
                var mat=Mat("tide/cumulus");mat.RenderPriority=10;
                mat.SetShaderParameter("cloud",clouds[layer.Shape]);
                mat.SetShaderParameter("wind",grain);
                mat.SetShaderParameter("seed",(float)sky.Count);
                var shadow=Mat("tide/cloudshade");shadow.RenderPriority=-90;
                shadow.SetShaderParameter("field",clouds[layer.Shape]);
                Vector2 size=new(layer.Width,layer.Width*h/w);
                shadow.SetShaderParameter("field_size",size);
                var mesh=Card(mat);mesh.Size=size;
                var receiver=Card(shadow);receiver.Size=new(size.X+343,size.Y*S+412);
                sky.Add(new(app.Put(mesh,"Cumulus",Transform3D.Identity),app.Put(receiver,"Sun occlusion",Transform3D.Identity),shadow,mat));
            }
        }
        static Vector3 BankLocation(CloudBank bank,float t){
            var x=Mathf.PosMod(bank.Start.X+bank.Wind*t+531,3920)-531;
            float y=bank.Start.Y+64*Sin(.016f*t+bank.Width*.22f);
            return P(new(x,y+bank.Altitude*Cos(Tilt)),bank.Altitude);
        }
        void Weather(){
            float t=port.Clock;
            var target=tracking==2?Chart(air.Jets[air.Lead].Pose.Origin):tracking==1?Chart(Deck(0,0)):focus;
            var clear=new Vector3(target.X,target.Y,tracking!=0?232:155);
            var half=screen/(Scale*2);
            bool InView(Vector2 pos,float margin)=>Abs(pos.X-focus.X)<half.X+margin&&Abs(pos.Y-focus.Y)<half.Y+margin;
            for(int i=0;i<sky.Count;i++){
                var bank=weather[i];var cloud=sky[i];
                var p=BankLocation(bank,t);
                var onGround=p-new Vector3(.98f,1,-.185f)*p.Y;
                cloud.Body.Visible=On(Option.Clouds)&&InView(Chart(p),bank.Width*.55f);
                cloud.Shade.Visible=On(Option.Shadows)&&InView(Chart(onGround),bank.Width*.62f+261);
                if(cloud.Body.Visible){
                    cloud.Body.Transform=new(ScreenPlane,p);
                    cloud.Sky.SetShaderParameter("clock",t);
                    cloud.Sky.SetShaderParameter("keep_clear",clear);
                    cloud.Sky.SetShaderParameter("opacity",(.81f-.47f*Ease(1.05f,3.2f,zoom))*(bank.Altitude>300?.71f:1));
                }
                if(cloud.Shade.Visible){
                    cloud.Shade.Transform=new(ScreenPlane,onGround+new Vector3(125,134,0));
                    cloud.Sun.SetShaderParameter("center",new Vector2(onGround.X,onGround.Z));
                    cloud.Sun.SetShaderParameter("cover",bank.Altitude>300?.29f:.41f);
                }
            }
        }
    }
}
