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
            public static SunTile Bake(IReadOnlyList<Vector3> points,int[] indices){
                if(points.Count==0)return new(0,0,0,Array.Empty<byte>());
                Vector3 Project(Vector3 p)=>new(p.X-.98f*p.Y+160,p.Z+.185f*p.Y+48,p.Y);
                var low=Project(points[0]);var high=low;
                foreach(var v in points){var q=Project(v);low=low.Min(q);high=high.Max(q);}
                int x=Math.Max(0,(int)Floor(low.X)),z=Math.Max(0,(int)Floor(low.Y));
                int w=Math.Min(SunSize,(int)Ceiling(high.X)+1)-x;
                int h=Math.Min(SunSize,(int)Ceiling(high.Y)+1)-z;
                if(w<1||h<1)return new(0,0,0,Array.Empty<byte>());
                using var grid=new DepthGrid(w,h);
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
            public Rect2I Bounds=>Width==0?default:new(X,Z,Width,Height.Length/Width);
            public void Merge(byte[] map,int channel,Rect2I region){
                var slice=Bounds.Intersection(region);
                for(int z=slice.Position.Y;z<slice.End.Y;z++){
                    int src=(z-Z)*Width+slice.Position.X-X;
                    int offset=2*(z*SunSize+slice.Position.X)+channel;
                    for(int x=0;x<slice.Size.X;x++,offset+=2)
                        map[offset]=Math.Max(map[offset],Height[src+x]);
                }
            }
        }

        readonly byte[] heightsRG=new byte[SunSize*SunSize*2];
        byte[] permanent;
        ImageTexture sunDepth;
        bool sunDirty,newSun;
        void LoadSun(BinaryReader reader){
            if(reader.ReadUInt32()!=0x314E5553||reader.ReadInt32()!=SunSize)
                throw new InvalidDataException("Rebuild the ports to include SUN1 lighting");
            permanent=reader.ReadBytes(SunSize*SunSize);
            if(permanent.Length!=SunSize*SunSize)throw new EndOfStreamException();
            // R tracks the intact city. G is recomposed after impacts from
            // the surviving geometry, including other buildings on the ray.
            for(int i=0;i<permanent.Length;i++)heightsRG[2*i]=permanent[i];
            foreach(var s in sites.Values){
                s.LastSun=s.OriginalSun=SunTile.Bake(s.Points,s.Indices);
                s.OriginalSun.Merge(heightsRG,0,s.OriginalSun.Bounds);
            }
            for(int i=0;i<permanent.Length;i++)heightsRG[2*i+1]=heightsRG[2*i];
            sunDirty=newSun=true;
        }
        void UpdateSun(){
            if(!sunDirty||permanent==null)return;
            sunDirty=false;
            bool active=On(Option.BreachLight)&&port.Walls.Count>0;
            stone.SetShaderParameter("live_sun",active);
            sea.SetShaderParameter("live_sun",active);
            if(!active&&sunDepth!=null)return;
            // Track both the former and new footprints, including rays that
            // leave a collapsed roof. Tiles are immutable. A disabled light
            // pass can catch up with many strikes when turned on again.
            Rect2I dirty=default;
            void Include(SunTile tile){
                if(tile==null||tile.Width==0)return;
                dirty=dirty.HasArea()?dirty.Merge(tile.Bounds):tile.Bounds;
            }
            foreach(var s in sites.Values){
                var tile=s.Cleared?null:port.Walls.TryGetValue(s.Id,out var wall)?wall.Sun:s.OriginalSun;
                if(ReferenceEquals(tile,s.LastSun))continue;
                Include(s.LastSun);
                Include(tile);
                s.LastSun=tile;
            }
            if(dirty.HasArea()){
                for(int z=dirty.Position.Y;z<dirty.End.Y;z++){
                    int i=z*SunSize+dirty.Position.X;
                    for(int x=0;x<dirty.Size.X;x++,i++)heightsRG[2*i+1]=permanent[i];
                }
                foreach(var s in sites.Values)s.LastSun?.Merge(heightsRG,1,dirty);
            }else if(!newSun)return;
            newSun=false;
            if(verifySun){
                var check=new byte[heightsRG.Length];
                for(int i=0;i<permanent.Length;i++)check[2*i+1]=permanent[i];
                foreach(var s in sites.Values){
                    if(s.Cleared)continue;
                    var tile=port.Walls.TryGetValue(s.Id,out var wall)?wall.Sun:s.OriginalSun;
                    tile.Merge(check,1,tile.Bounds);
                }
                for(int i=1;i<check.Length;i+=2)if(check[i]!=heightsRG[i])
                    throw new InvalidOperationException($"Incorrect sunlight at ray {i/2}");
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
