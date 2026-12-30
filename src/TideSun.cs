using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using static System.MathF;

namespace Farwater;
internal partial class Battle
{
    internal partial class Tide
    {
        // Same sun vector, offsets and vertical quantization as DockLight.
        // A ray is indexed by the point where it would reach the ground.
        const int SunSize=1536;
        sealed record SunTile(int X,int Z,int Width,byte[] Height)
        {
            public static SunTile Bake(List<Vector3> mesh)=>Bake(mesh,null);
            public static SunTile Bake(IReadOnlyList<Vector3> points,int[] indices){
                if(points.Count==0)return new(0,0,0,Array.Empty<byte>());
                Vector3 Project(Vector3 p)=>new(p.X-.98f*p.Y+160,p.Z+.185f*p.Y+48,p.Y);
                var low=Project(points[0]);var high=low;
                foreach(var v in points){var q=Project(v);low=low.Min(q);high=high.Max(q);}
                int x=Math.Max(0,(int)Floor(low.X)),z=Math.Max(0,(int)Floor(low.Y));
                int w=Math.Min(SunSize,(int)Ceiling(high.X)+1)-x;
                int h=Math.Min(SunSize,(int)Ceiling(high.Y)+1)-z;
                if(w<1||h<1)return new(0,0,0,Array.Empty<byte>());
                var grid=new DepthGrid(w,h);
                Vector3 Local(int i)=>Project(points[indices==null?i:indices[i]])-new Vector3(x,z,0);
                for(int i=0;i<(indices?.Length??points.Count);i+=3)
                    grid.Draw(Local(i),Local(i+1),Local(i+2));
                var heights=new byte[w*h];
                for(int i=0;i<heights.Length;i++){
                    float y=grid.Depth[i];
                    if(y>0)heights[i]=(byte)Min(255,Round(1.25f*y));
                }
                return new(x,z,w,heights);
            }
            public void Merge(byte[] map,int channel){
                for(int j=0;j<Height.Length;j+=Width){
                    int offset=2*((Z+j/Width)*SunSize+X)+channel;
                    for(int x=0;x<Width;x++,offset+=2)
                        map[offset]=Math.Max(map[offset],Height[j+x]);
                }
            }
        }

        readonly byte[] heightsRG=new byte[SunSize*SunSize*2];
        byte[] permanent;
        ImageTexture sunDepth;
        bool sunDirty;
        void LoadSun(BinaryReader reader){
            if(reader.ReadUInt32()!=0x314E5553||reader.ReadInt32()!=SunSize)
                throw new InvalidDataException("Rebuild the ports to include SUN1 lighting");
            permanent=reader.ReadBytes(SunSize*SunSize);
            if(permanent.Length!=SunSize*SunSize)throw new EndOfStreamException();
            // R tracks the intact city. G is recomposed after impacts from
            // the surviving geometry, including other buildings on the ray.
            for(int i=0;i<permanent.Length;i++)heightsRG[2*i]=permanent[i];
            foreach(var s in sites.Values){
                s.OriginalSun=SunTile.Bake(s.Points,s.Indices);
                s.OriginalSun.Merge(heightsRG,0);
            }
            sunDirty=true;
        }
        void UpdateSun(){
            if(!sunDirty||permanent==null)return;
            sunDirty=false;
            bool active=On(Option.BreachLight)&&port.Walls.Count>0;
            stone.SetShaderParameter("live_sun",active);
            sea.SetShaderParameter("live_sun",active);
            if(!active&&sunDepth!=null)return;
            for(int i=0;i<permanent.Length;i++)heightsRG[2*i+1]=permanent[i];
            foreach(var s in sites.Values){
                if(s.Cleared)continue;
                var tile=port.Walls.TryGetValue(s.Id,out var wall)?wall.Sun:s.OriginalSun;
                tile.Merge(heightsRG,1);
            }
            using var image=Image.CreateFromData(SunSize,SunSize,false,Image.Format.Rg8,heightsRG);
            if(sunDepth==null){
                sunDepth=ImageTexture.CreateFromImage(image);
                stone.SetShaderParameter("sun_height",sunDepth);
                sea.SetShaderParameter("sun_height",sunDepth);
            }else sunDepth.Update(image);
        }
    }
}
