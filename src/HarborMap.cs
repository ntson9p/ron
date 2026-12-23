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
        // Author in reference-image coordinates. Undo the vertical compression only
        // when placing geometry or measuring a distance on the horizontal plane.
        static readonly Vector2 ChartSize=new(1344,756);
        static readonly Vector2 CellStep=new(6,4);
        static readonly float S=Sin(Tilt), T=Cos(Tilt);
        static Vector3 Point(Vector2 p,float height=0)=>new(p.X,height,p.Y/S);
        static Vector2 Map(Vector3 p)=>new(p.X,p.Z*S-p.Y*T);
        static Vector2 OnMap(Vector2 delta)=>new(delta.X,delta.Y*S);
        static Vector2 Flat(Vector2 delta)=>new(delta.X,delta.Y/S);
        static float Angle(Vector2 delta)=>Flat(delta).Angle();
        static float Dist(Vector2 delta)=>Flat(delta).Length();
        Vector2 Screen(Vector2 point)=>screen*.5f+(point-focus)*Scale;
        Vector2 AtMap(Vector2 at)=>focus+(at-screen*.5f)/Scale;
        float Scale=>Max(screen.X/ChartSize.X,screen.Y/ChartSize.Y)*zoom;
        Vector2 screen=>app.screen;
        Vector2 focus=ChartSize*.5f;
        float zoom=1, goalZoom=1;
        Camera3D eye;
        Texture2D plate;
        ShaderMaterial yard;
        readonly Vector2[] sites=[new(88,113),new(175,371),new(765,355),new(1168,553)];
        readonly string[] facilities=["Enemy relay","Headquarters","Motor pool","Coastal radar"];
        readonly float[] integrity=[1680,2500,1050,930];
        readonly float[] hp=new float[4];
        readonly float[] broke=new float[4];
        readonly float[] damage=new float[4];
        readonly AStarGrid2D paths=new();
        readonly List<Vector2[]> blocks=new();
        readonly List<(MeshInstance3D node,int owner)> faces=new();
        static Vector2I Tile(Vector2 p)=>new(Math.Clamp((int)(p.X/6),0,223),Math.Clamp((int)(p.Y/4),0,188));
        static Vector2 Center(Vector2I c)=>((Vector2)c+Vector2.One*.5f)*CellStep;
        static Vector2[] Polygon(params float[] xy){
            var points=new Vector2[xy.Length/2];
            for(int i=0;i<points.Length;i++)points[i]=new(xy[2*i],xy[2*i+1]);
            return points;
        }
        static bool Sea(Vector2 p){
            float y=p.X<240?448+.51f*p.X:p.X<383?565+.237f*(p.X-240):599+.205f*(p.X-383);
            return p.Y>y && p.X<750;
        }
        static bool Bridge(Vector2 p)=>p.X<303 && Abs(p.Y-608+p.X*.462f)<28 ||
            p.X>694 && Abs(p.Y-1130+p.X*.494f)<26;
        bool ValidWater(Vector2 p)=>Sea(p)&&!Bridge(p)&&p.X>=7&&p.X<730&&p.Y<=750;
        bool Inside(Vector2 p)=>p.X>5&&p.Y>5&&p.X<1339&&p.Y<751;
        Vector2I ClearTile(Vector2 p){
            var c=Tile(p);
            if(!paths.IsPointSolid(c))return c;
            for(int r=1;r<50;r++)
            for(int x=-r;x<=r;x++)
            for(int y=-r;y<=r;y++){
                if(Abs(x)<r && Abs(y)<r)continue;
                var q=c+new Vector2I(x,y);
                if(paths.IsInBoundsv(q)&&!paths.IsPointSolid(q))return q;
            }
            return c;
        }

        void MapSetup(){
            eye=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Near=.5f,Far=5400,Current=true};
            app.AddChild(eye);
            plate=GD.Load<Texture2D>(models?"res://assets/dock/terrain.png":"res://assets/harbor/base.png");
            yard=Mat("harbor/yard");
            yard.SetShaderParameter("plate",plate);
            if(models)LoadQuay();
            else yard.SetShaderParameter("ruins",GD.Load<Texture2D>("res://assets/harbor/rubble.png"));
            yard.SetShaderParameter("projection",new Vector2(S,-T));
            var terrain=Card(yard,true);
            terrain.Size=new(1345,757/S);
            app.Put(terrain,"Harbor",new Transform3D(Basis.Identity,Point(ChartSize*.5f)));

            // Screen-aligned outlines stand in for front walls in the depth buffer.
            // Project the same material onto each surface to keep the bake continuous.
            void Outline(int owner,float baseY,params float[] xy){
                if(models)return;
                var edges=Polygon(xy);
                var points=new Vector3[edges.Length];
                for(int i=0;i<edges.Length;i++){
                    float h=Max(.15f,(baseY-edges[i].Y)/T);
                    points[i]=Point(edges[i]+Vector2.Down*(h*T),h);
                }
                var indices=Geometry2D.TriangulatePolygon(edges);
                if(indices.Length==0)throw new InvalidOperationException("Invalid wall outline at "+edges[0]);
                var array=new Godot.Collections.Array();
                array.Resize((int)Mesh.ArrayType.Max);
                array[(int)Mesh.ArrayType.Vertex]=points;
                array[(int)Mesh.ArrayType.Index]=indices;
                var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,array);
                mesh.SurfaceSetMaterial(0,yard);
                faces.Add((app.Put(mesh,"Occluder",Transform3D.Identity),owner));
            }
            void Block(params float[] xy)=>blocks.Add(Polygon(xy));
            void Wall(int x,int y,int a,int b){
                float slope=(float)(b-y)/(a-x);
                for(int u=x;u<a;u+=16){
                    int v=Math.Min(a,u+16);
                    float y1=y+(u-x)*slope,y2=y+(v-x)*slope;
                    Outline(-1,(y1+y2)/2,u,y1,u,y1-46,v,y2-46,v,y2);
                }
                Block(x,y-10,a,b-10,a,b+3,x,y+3);
            }
            Wall(262,356,333,326);Wall(335,326,404,326);Wall(491,328,663,328);
            Wall(666,331,800,268);Wall(801,267,905,313);Wall(908,309,1139,310);
            Wall(1240,366,1344,409);
            // Gate lintels have clear openings below for vehicles and infantry.
            Outline(-1,319,400,255,498,255,498,289,400,289);
            Outline(-1,331,1146,265,1231,300,1231,320,1146,288);
            foreach(var tower in new (int x,int y,int h)[]{(336,331,96),(384,332,91),(516,332,91),(669,337,100),
                (803,276,99),(903,321,100),(1106,322,98),(1141,332,93),(1242,379,99)}){
                var (x,y,h)=tower;
                Outline(-1,y,x-16,y,x-16,y-h+12,x,y-h,x+18,y-h+11,x+18,y-3,x+3,y+3);
                Block(x-17,y-20,x+18,y-20,x+18,y+3,x-17,y+3);
            }
            Outline(-1,281,553,282,553,239,545,219,550,205,570,198,588,209,584,231,578,240,578,282);
            Outline(0,150,0,126,0,91,39,80,41,57,73,43,95,61,99,76,128,67,165,89,165,128,58,163);
            Outline(1,427,57,374,96,351,96,326,157,299,161,265,198,259,219,290,279,312,279,347,341,381,338,407,193,464,58,412);
            Outline(2,371,698,353,705,322,779,293,838,324,837,359,757,393,700,375);
            Outline(3,592,1081,577,1081,539,1136,503,1142,470,1164,440,1194,446,1206,471,1204,525,1234,540,1224,591,1160,609,1093,598);
            Outline(-1,492,419,476,419,434,485,413,538,431,539,457,615,472,627,516,556,549,479,515);
            Outline(-1,483,680,431,682,409,749,396,808,393,852,389,897,417,896,467,797,505,748,488,743,464);
            Outline(-1,177,820,101,851,73,852,-2,1031,-2,1031,155,987,168,910,142,916,182,862,200);
            Outline(-1,225,989,214,989,181,1042,152,1042,113,1090,91,1135,126,1134,191,1067,224,1011,245);
            Outline(-1,658,729,659,729,630,776,607,777,589,819,574,845,586,845,646,783,679);
            Block(0,104,79,58,193,114,191,127,63,172,0,143);
            Block(53,375,211,301,347,377,347,414,192,469,55,415);
            Block(695,351,786,319,856,355,767,397,694,372);
            Block(992,558,1168,478,1320,551,1320,579,1153,671,991,594);
            Block(409,464,499,427,653,501,568,557,408,488);
            Block(650,429,707,399,920,474,810,517,644,442);
            Block(852,392,889,368,935,389,901,416,857,412);
            Block(734,639,800,589,935,650,831,713,726,669);
            Block(1240,414,1310,386,1344,410,1344,528,1313,518,1310,474);
            Block(813,85,872,52,1028,121,1036,168,983,178);
            Block(845,174,883,149,942,165,918,208,862,203);
            Block(970,218,1073,150,1140,155,1140,202,1011,253);
            Block(1042,72,1123,35,1222,86,1146,133);
            Block(1217,124,1322,78,1344,97,1344,189);
            Block(558,254,583,254,583,297,554,297);
            Block(446,565,495,587,607,582,621,597,504,605,445,580);
            Block(516,361,590,394,583,407,514,377);
            Block(353,393,387,347,399,357,371,406);
            Block(934,347,971,343,1009,387,989,398);
            Block(953,445,990,407,1010,411,969,461);
            paths.Region=new Rect2I(0,0,224,189);
            paths.DiagonalMode=AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles;
            paths.DefaultComputeHeuristic=AStarGrid2D.Heuristic.Octile;
            paths.DefaultEstimateHeuristic=AStarGrid2D.Heuristic.Octile;
            paths.Update();
            for(int x=0;x<224;x++)
            for(int y=0;y<189;y++){
                var cell=new Vector2I(x,y);
                var p=Center(cell);
                if(!Inside(p) || (Sea(p)&&!Bridge(p)) || blocks.Any(poly=>Geometry2D.IsPointInPolygon(p,poly)))
                    paths.SetPointSolid(cell,true);
            }
        }
        void Camera(){
            var half=screen/(2*Scale);
            focus=focus.Clamp(half,ChartSize-half);
            eye.Size=2*half.Y;
            eye.Transform=new(ScreenPlane,Point(focus)+ScreenPlane.Z*2500);
            yard.SetShaderParameter("damage",new Vector4(damage[0],damage[1],damage[2],damage[3]));
            yard.SetShaderParameter("elapsed",clock);
            if(models)UpdateQuay();
            foreach(var (node,owner) in faces)if(owner>=0)node.Visible=damage[owner]<.5f;
        }
    }
}
