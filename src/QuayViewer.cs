using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Harbor
    {
        record Exhibit(string Name,Vector3 Center,float Height,int[] Parts);
        static readonly Exhibit[] exhibits=[
            new("Headquarters",Point(new(184,376),31),259,[0,1]),
            new("West gate",Point(new(451,324),49),178,[2,3]),
            new("Coastal radar",Point(new(1167,560),33),268,[5,6,7]),
            new("Motor pool",Point(new(768,358),20),116,[8]),
            new("Waterfront",Point(new(993,139),86),377,[11]),
            new("Radio relay",Point(new(87,112),33),212,[10])];
        int exhibit=-1;
        float azimuth,elevation,span,spin;
        bool cleanView;
        readonly List<MeshInstance3D> samples=new();
        readonly List<(float span,ImageTexture irradiance)> floors=new();
        ShaderMaterial stage;
        void BuildStage(){
            eye.CullMask=1;
            stage=Mat("dock/studio");
            var plane=Card(stage,true);
            plane.Size=new(10000,10000);
            app.Put(plane,"Studio",new Transform3D(Basis.Identity,new(672,-.21f,680))).Layers=2;
            foreach(var (part,site) in buildings.Take(13)){
                var item=app.Put(part.Mesh,"Study",Transform3D.Identity);
                item.Layers=2;
                item.Visible=false;
                samples.Add(item);
            }
        }
        void Inspect(int id){
            exhibit=id;
            dragging=scrolling=mapDrag=help=false;
            eye.CullMask=id<0?1u:2u;
            cleanView=false;
            for(int i=0;i<samples.Count;i++)
                samples[i].Visible=id>=0&&exhibits[id].Parts.Contains(i);
            if(id<0){Camera();return;}
            var item=exhibits[id];
            stage.SetShaderParameter("center",new Vector2(item.Center.X,item.Center.Z));
            stage.SetShaderParameter("radius",item.Height*.79f);
            stage.SetShaderParameter("extent",floors[id].span);
            stage.SetShaderParameter("lightmap",floors[id].irradiance);
            azimuth=id switch{1=>.11f,2=>-.12f,3=>.06f,4=>.18f,_=>-.125f};
            elevation=id switch{1=>.407f,3=>.42f,4=>.466f,_=>.547f};
            span=item.Height;
            spin=0;
            StudioCamera();
        }
        void StudioCamera(){
            var b=new Basis(Vector3.Up,azimuth)*new Basis(Vector3.Right,-elevation);
            eye.Transform=new(b,exhibits[exhibit].Center+b.Z*1950);
            eye.Size=span*Max(1,1.34f*screen.Y/screen.X);
            if(exhibit==2){
                var r=Yaw(spin*.41f);
                samples[7].Transform=new Transform3D(r,dishCenter-r*dishCenter);
                finish.SetShaderParameter("sweep",spin*.41f);
            }
        }
        bool StudyInput(InputEvent ev){
            if(ev is InputEventKey key&&key.Pressed&&!key.Echo){
                if(key.Keycode>=Key.F3&&key.Keycode<=Key.F8){
                    int k=(int)key.Keycode-(int)Key.F3;
                    Inspect(k==exhibit?-1:k);
                    return true;
                }
                if(key.Keycode==Key.I){Inspect(exhibit<0?0:-1);return true;}
                if(exhibit<0)return false;
                if(key.Keycode is Key.Home or Key.Escape)Inspect(-1);
                if(key.Keycode==Key.F11)Hotkey(Key.F11,false);
                if(key.Keycode==Key.F2)cleanView=!cleanView;
                if(key.Keycode is Key.Right or Key.Left)Inspect((exhibit+(key.Keycode==Key.Left?5:1))%6);
            }
            if(exhibit<0)return false;
            if(ev is InputEventMouseMotion drag && (drag.ButtonMask&(MouseButtonMask.Left|MouseButtonMask.Right))!=0){
                azimuth-=drag.Relative.X*.0072f;
                elevation=Mathf.Clamp(elevation+drag.Relative.Y*.005f,.112f,1.534f);
            }
            if(ev is InputEventMouseButton b&&b.Pressed){
                if(b.ButtonIndex==MouseButton.WheelUp)span*=.88f;
                if(b.ButtonIndex==MouseButton.WheelDown)span/=.88f;
                span=Mathf.Clamp(span,45,exhibits[exhibit].Height*2.12f);
            }
            return true;
        }
    }
}
