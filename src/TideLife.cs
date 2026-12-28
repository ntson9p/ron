using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        Batch citizens,wheels,contacts,fumes,trees,standards;
        int treeCount;
        void PlantTrees(System.IO.BinaryReader reader){
            treeCount=reader.ReadInt32();
            if(trees==null){
                var leaves=Mat("tide/trees");
                leaves.SetShaderParameter("orchard",GD.Load<Texture2D>("res://assets/tide/orchard.png"));
                trees=new(app,Card(leaves),640,"Orchard");
            }
            for(int i=0;i<treeCount;i++){
                var p=new Vector3(reader.ReadSingle(),0,reader.ReadSingle());
                float r=reader.ReadSingle();int type=reader.ReadInt32();
                float h=r*(type==3?3.04f:3.49f);
                float w=h*(type==3?.93f:1.02f+.139f*Cos(i*2.91f));
                var tint=type switch{
                    1=>new Color(.77f,.851f,.724f),
                    2=>new Color(.86f,.814f,.754f),
                    _=>new Color(.866f,.964f,.88f)
                };
                trees.Add(new Transform3D(ScreenPlane*Basis.FromScale(new(w,h,1)),p+Vector3.Up*h*.572f),
                    tint*(.945f+.136f*Sin(i*1.55f)),new Color(type,0,0,0));
            }
            trees.Flush();
        }
        void InitLife(){
            var pennant=new Shape();
            pennant.Frustum(0,0,0,1.81f,1.42f,2,7,C("98764b"));
            pennant.Frustum(0,2,0,.46f,.34f,25,6,C("61442a"));
            pennant.Frustum(0,27,0,.93f,.1f,1.7f,6,C("f4c351"));
            for(int i=0;i<10;i++){
                pennant.Box(i+1,23,Sin(i*.75f),1.15f,6,.38f,C("eaece6"));
                pennant.Box(i+1,20,Sin(i*.75f),1.15f,1.26f,.4f,C("fef2c7"));
            }
            standards=new(app,pennant.Mesh(Mat("tide/street")),32,"Civic standards");
            var m=new Shape();
            var skin=C("be8659");var leather=C("503528");
            var dye=C("ded5bd");
            for(int i=-1;i<=1;i+=2){
                m.Joint=i;
                m.Beam(new(0,6.3f,1.06f*i),new(.43f,.88f,1.31f*i),1.71f,leather);
                m.Box(.89f,.83f,i*1.31f,2.63f,1.43f,1.61f,leather);
                m.Joint=0;
                m.Beam(new(0,10.7f,i*2.12f),new(.91f,7.2f,i*2.73f),1.43f,dye);
                m.Rock(new(1.16f,7.02f,i*2.73f),Vector3.One*.9f,skin,5);
            }
            m.Frustum(0,5.13f,0,2.2f,1.77f,6.28f,6,dye);
            m.Frustum(0,7.33f,0,2.25f,2.14f,.85f,6,leather);
            m.Rock(new(0,12.94f,0),Vector3.One*1.97f,skin,6);
            m.Frustum(0,13.56f,0,2.63f,2.15f,.84f,7,leather);
            m.Frustum(0,14.22f,0,1.89f,1.32f,1.27f,6,dye);
            citizens=new(app,m.Mesh(Mat("tide/street")),110,"Citizens");
            var v=new Shape();
            v.Box(0,4,0,16,5,8,dye);
            v.Box(-2,7,0,9,4,8,leather);
            v.Box(-2,7.1f,0,8,3,8.1f,C("354753"));
            v.Box(-2,9.21f,0,9,1,8,dye);
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
                v.Tube(new(5*i,2,3*j),new(5*i,2,4.47f*j),2,2,C("292822"),8);
            wheels=new(app,v.Mesh(Mat("tide/street")),15,"Streetcars");
            contacts=new(app,Card(Mat("tide/contact"),true),120,"Contact");
            var mat=Mat("strait/flash");
            mat.SetShaderParameter("plumes",GD.Load<Texture2D>("res://assets/strait/plumes.png"));
            fumes=new(app,Card(mat),40,"Furnaces");
        }
        static readonly Color[] coats=[C("279dba"),C("335592"),C("d04a2c"),C("d58536"),C("f2e6ce"),C("7a5739")];
        void Animate(){
            var t=port.Clock;
            for(int i=0;i<anchors.Length;i++){
                if(port.Damage.ContainsKey(i))continue;
                var anchor=i==12&&age==2?new Vector2(0,-325):anchors[i];
                float front=i switch{0=>78,1=>41,2=>58,3=>47,4=>43,5=>42,6=>44,7=>54,8=>34,9=>27,10=>58,11=>31,_=>30};
                for(int j=1;j<port.Tier[i];j++){
                    var p=District(anchor+new Vector2((j==1?-1:1)*(i==0?36:21),front),i==7?6:0);
                    var c=coats[age];
                    standards.Add(At(p,Sin(t*2.2f)*.096f),White(),new Color(0,c.R,c.G,c.B));
                }
            }
            standards.Flush();
            for(int i=0;i<76;i++){
                bool car=age==2&&i%6==0;
                bool east=i%2==0;
                float cycle=t*(car?.103f:.037f)+i*.8917f;
                float back=i%4<=1?1:-1;
                float walk=Sin(cycle);
                float slot=(east?(i%3-1)*182+91:((i/2)%4-2)*180+99)+back*(car?5:13)+1.53f*Cos(i);
                var q=east?new Vector2(walk*361,slot):new Vector2(slot,walk*226-62);
                if(q.Y>226||q.X< -425)continue;
                if(!east&&slot<0&&q.Y< -245)continue;
                var pos=District(q);
                var tint=coats[i%5==0?age:(i*7+i/5)%coats.Length];
                float angle=(east?0:PI/2)-.71f+(Cos(cycle)<0?PI:0);
                var data=new Color(t*7.6f+i,tint.R,tint.G,tint.B);
                (car?wheels:citizens).Add(At(pos,angle,car?1.4f:1.02f),White(),data);
                contacts.Add(new Transform3D(Yaw(-.19f)*Basis.FromScale(new(car?34:21,1,car?15:6.7f)),pos+new Vector3(-4,.16f,1)));
            }
            citizens.Flush();wheels.Flush();contacts.Flush();
            if(!port.Damage.ContainsKey(4))for(int i=0;i<2;i++){
                var root=District(anchors[4]+new Vector2((i*2-1)*(age==2?31:29),age==2?-30:0),age==2?98:49);
                for(int j=0;j<12;j++){
                    float b=(t*.23f+j/12f+i*.54f)%1;
                    float size=13+37*b;
                    var at=root+new Vector3(-29*b+3*Sin(j*17.21f)*b,66*b,3*b);
                    fumes.Add(new Transform3D(ScreenPlane*Basis.FromScale(new(size,size,1)),at),
                        new Color(1.42f,1.395f,1.37f,.28f*(1-b)),new Color(.53f+.46f*b,0,0,1));
                }
            }
            fumes.Flush();
        }
    }
}
