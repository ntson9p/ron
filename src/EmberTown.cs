using Godot;
using System;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;
internal partial class Battle
{
    sealed partial class Ember
    {
        const float S=.61f, U=.7924015f, Axis=-.748f;
        static readonly Basis Eye=new(Vector3.Right,-Asin(S));
        static Vector3 OnGround(float x,float y,float h=0)=>new(x,h,(y+U*h)/S);
        static Vector2 Map(Vector3 p)=>new(p.X,p.Z*S-p.Y*U);
        readonly Random rand=new(8272);
        float R()=>rand.NextSingle();
        float J()=>2*R()-1;
        Shape town;
        Basis basis;
        Vector3 origin;
        void Place(Vector3 p,float angle=Axis,float scale=1){
            basis=new Basis(Vector3.Up,angle).Scaled(Vector3.One*scale);
            origin=p;
        }
        Vector3 P(float x,float y,float z)=>origin+basis*new Vector3(x,y,z);
        void B(float x,float y,float z,float w,float h,float d,string color,float variation=0,int material=0){
            town.Joint=material;
            var c=C(color)*(1+J()*variation);c.A=1;
            town.Block(P(x,y,z),new(w,h,d),basis,c);
        }
        void T(Vector3 a,Vector3 b,float r,float t,string color,int sides=7){
            town.Joint=0;
            town.Tube(origin+basis*a,origin+basis*b,r*basis.X.Length(),t*basis.X.Length(),C(color),sides);
        }
        void Barrel(float x,float y,float z,float r,float h,string col){
            T(new(x,y,z),new(x,y+h,z),r,r,col,12);
            foreach(float a in new[]{.09f,.88f})
                T(new(x,y+h*a,z),new(x,y+h*a+.86f,z),r+.28f,r+.28f,"554c40",12);
            T(new(x+r*.5f,y+h,z),new(x+r*.5f,y+h+.65f,z),r*.14f,r*.14f,"252321");
        }
        void House(float x,float y,float w,float d,float height,int style){
            string clay=(style%3) switch{0=>"c28652",1=>"b88b64",_=>"d1aa78"};
            string trim=style%2==0?"e0b581":"c79b69";
            var foot=OnGround(x,y,height)-Vector3.Up*height;
            Place(foot);
            B(0,height*.5f,0,w-6,height,d-6,clay,.025f);
            B(0,2,0,w+1,5,d+1,"7b6146");
            // Separate piers, lintels and deep recesses on the two exposed walls.
            for(int side=0;side<4;side++){
                float width=side%2==0?w:d,deep=side%2==0?d:w;
                Place(foot,Axis+side*PI*.5f);
                float f=deep*.5f;
                int bays=(int)(width/49);
                B(0,height*.5f,f-4,width,height,7,clay,.018f);
                for(int i=0;i<bays;i++){
                    float mid=(i+.5f-bays*.5f)*width/bays;
                    bool door=i==(style+side)%bays;
                    float rw=door?26:23+R()*8,rh=door?44:20+R()*5,cy=door?rh*.5f:30;
                    B(mid,cy,f-.2f,rw+3,rh+2,1.7f,"231d1b");
                    B(mid,cy,f+.8f,rw-2,rh-2,.5f,door?"45342a":"10151a");
                    if(door){
                        for(int q=-2;q<=2;q++)B(mid+q*4.5f,cy,f+1.2f,4.2f,rh-3,.48f,"554130",.16f);
                        B(mid,1.5f,f+3,rw+8,3,9,"c1a079");
                        B(mid,cy-3,f+1.5f,rw-2,1.5f,1,"211d1a");
                    }else{
                        B(mid,cy-rh/2,f+1,rw+5,2,4,"dbc29e");
                        for(int q=-1;q<=1;q++)B(mid+q*rw*.27f,cy,f+1.6f,.75f,rh,.85f,"615241");
                        B(mid,cy,f+1.8f,rw,1,.8f,"544537");
                    }
                    if(height>91&&style!=3){
                        B(mid,74,f+.2f,25,19,1.4f,"151819");
                        B(mid,65,f+1,28,2,3.5f,trim);
                        B(mid,74,f+1.1f,1,18,1,"594638");
                    }
                }
                B(0,height-1,f,width+1,2,2,trim);
                float rail=style==3&&side<2?9:style==2?14:19;
                B(0,height+rail*.5f,f-3,width,rail,6,clay,.02f);
                B(0,height+rail,f-3,width+1,1.7f,7,trim);
                if(side<=1&&style%2!=0){
                    B(0,53,f+6,width*.77f,2.5f,13,"755536");
                    for(float a=-.34f;a<.37f;a+=.16f)
                        B(width*a,51,f+5,2,5,16,"422e1d");
                }
                for(int i=0;i<=bays;i+=2){
                    float px=width*((float)i/bays-.5f);
                    B(px,height+12,f-3,8,24,8,trim);
                }
                if(style%2==0&&side==0)
                    for(float i=-width*.4f;i<width*.45f;i+=16)
                        B(i,height-6,f+1,3,3,8,"4e3225");
            }
            Place(foot);
            B(0,height,0,w-7,1,d-7,style==3?"cbb18e":"d4c8b4",.03f,2);
            float k=style%2==0?-1:1;
            if(style==3||style==2)B(k*w*.23f,height+5,-d*.22f,w*.34f,9,10,"bf9469");
            if(style!=3){
                Barrel(-w*.29f,height,-d*.22f,9,23,"dad9c9");
                if(style==2){
                    for(int sign=-1;sign<=1;sign+=2){
                        B(sign*34,height+15,0,34,29,32,"595858");
                        B(sign*34,height+25,0,35,7,33,"868687");
                        B(sign*34,height+29,0,30,1,28,"56575a");
                        for(int j=-3;j<=3;j++)B(sign*34+4*j,height+30,0,2,1,26,"373637");
                    }
                }
                Barrel(w*.34f,height,d*.28f,6.5f,17,"272925");
                if(style%2==0)Barrel(w*.34f-14,height,d*.28f,6.5f,17,"3a3830");
                for(int i=0;i<2+style%3;i++){
                    float u=-w*.25f+15*i,v=style==2?-d*.32f:d*.24f;
                    B(u,height+6,v,14,12,13,"5a5144",.15f);
                    B(u,height+12,v,13,1,12,"9c9076",.08f);
                    town.Beam(P(u-6,height+13,v-5),P(u+6,height+13,v+5),1.25f,C("4e483e"));
                }
            }else{
                B(22,height+12,5,61,23,8,clay);
                B(-15,height+4,29,54,8,22,"765438");
                Barrel(-73,height,50,9,22,"dfdacd");
                for(int a=0;a<5;a++)Barrel(-61+14*(a%3),height,-31+a/3*14,6,16,"25241f");
                for(int a=0;a<2;a++)B(10+a*22,height+6,-40,17,13,23,"998464");
            }
            for(int i=0;i<5;i++){
                float u=J()*w*.48f;
                B(u,9,d/2+4,6,17,7,"736954",.18f);
            }
        }
        void Wall(float x,float y,float tx,float ty,float h=26,bool damaged=false){
            var a=OnGround(x,y);var end=OnGround(tx,ty);var line=end-a;
            float width=line.Length();
            int count=(int)Ceiling(width/12);
            Place((a+end)*.5f,Atan2(-line.Z,line.X));
            for(int i=0;i<count;i++){
                float length=width/count;
                float ht=h*(damaged?Min(1,Abs((float)i/count-.5f)*3.7f+R()*.18f):1);
                B(length*(i+.5f-count*.5f),ht/2,0,length+.01f,ht,8,"b89462",.073f,3);
                B(length*(i+.5f-count*.5f),ht,0,length-.33f,2,9,"d8b87d",.09f);
                if(damaged&&ht<h*.9f){
                    for(int j=0;j<8;j++)
                        B(length*(i+.5f-count*.5f)+J()*8,R()*2,J()*21,3+R()*5,2+R()*4,5,"a7805e",.21f);
                }
            }
            foreach(float dir in new[]{-.5f,.5f})B(dir*width,h*.55f,0,10,h*1.12f,11,"c79d68");
        }
        void Palm(float x,float y,float size=1){
            var g=OnGround(x,y);
            var lean=new Vector3(J()*12,90+R()*22,J()*8)*size;
            var top=g+lean;
            town.Joint=0;
            town.Tube(g,top,4*size,2.2f*size,C("68503a"));
            for(int i=0;i<33;i++){
                var p=g+lean*(i/33f);
                town.Tube(p,p+Vector3.Up*1.6f*size,(4.2f-i*.05f)*size,(4.8f-i*.05f)*size,C("936c46"));
            }
            for(int j=0;j<23;j++){
                float a=j*2.40f+J()*.17f;
                var dir=new Vector3(Cos(a),0,Sin(a));
                var across=dir.Cross(Vector3.Up);
                float d=(j<16?40+R()*25:20+R()*19)*size;
                float rise=(j<16?R()*23:30+R()*13)*size;
                Vector3 Spine(float t)=>top+dir*(d*t)+Vector3.Up*(t*rise+Sin(t*PI*.94f)*24*size-t*t*33*size);
                var olive=C(j<5?"66502a":j<15?"5a641f":"8f972a")*(.75f+.46f*R());
                for(int i=0;i<17;i++){
                    float u=i/17f;
                    var p=Spine(u);var q=Spine(u+1f/17);
                    town.Joint=4;
                    town.Tube(p,q,.88f*size,.78f*size,C("968234"),3);
                    for(int k=-1;k<=1;k+=2){
                        float width=(2+5*Sin(u*PI))*size;
                        var tip=p+(dir*.75f+across*k-Vector3.Up*(.55f+R()))*width;
                        var tint=olive*(.64f+.6f*R());tint.A=1;
                        town.Face(p,q,tip+dir*1.46f*size,tip,tint);
                    }
                }
            }
        }
        void Tank(float x,float y,float drive,float aim,float s=1,bool carrier=false){
            var p=OnGround(x,y);
            Place(p,drive,s);
            foreach(int k in new[]{-1,1}){
                float z=23*k;
                B(0,8,z,89,16,12,"372f25");
                for(int j=-3;j<=3;j++){
                    T(new(j*12,7,z),new(j*12,7,z+k*6.4f),6,6,"68614c",10);
                    T(new(j*12,7,z),new(j*12,7,z+k*7),3.2f,3.2f,"47412e");
                }
                B(0,16,z,93,2,14,"827658");
                for(int j=-9;j<=9;j++)B(j*4.75f,14,z+6.2f*k,3.95f,8,1.2f,"514a3e",.24f);
                for(int j=0;j<6;j++)B(-37+14*j,19,z,13.7f,8,12,"a79872",.08f);
            }
            B(0,13,0,89,18,45,"82795c");
            B(-3,22,0,83,8,47,"ab9e7d");
            B(-2,26,0,79,2,42,"bfb491");
            B(40,22,0,11,6,46,"968765");
            for(int i=-3;i<=3;i++)B(-32+i*1.94f,27.4f,0,1.27f,1,30,"36352e");
            for(int i=-1;i<=1;i+=2){
                B(36,26,i*18,5,4,5,"615940");
                B(39,26,i*18,1.5f,3,4,"ddd6b6");
                B(0,27,i*20,21,2,2,"5d5742");
            }
            Place(p,aim,s);
            if(!carrier){
                T(new(0,26,0),new(0,35,0),24,20,"786c50",10);
                T(new(0,35,0),new(0,41,0),23,19,"aa9c7a",10);
                B(-7,38,0,34,7,34,"a79677");
                B(-22,37,0,12,9,39,"918667");
                B(-23,42,0,10,1,38,"bfb08a");
                for(int j=-1;j<=1;j+=2)B(-6,37,j*19,22,9,4,"80755b");
                B(18,36,0,17,11,10,"6e654f");
                T(new(15,37,0),new(83,37,0),2.65f,1.38f,"82785e",9);
                T(new(78,37,0),new(87,37,0),1.84f,1.82f,"544d3d",8);
                T(new(41,37,0),new(51,37,0),2.71f,2.71f,"a89874",8);
            }else B(-1,28,0,68,5,44,"bcab86");
            float h=carrier?31:42;
            for(int j=-1;j<=1;j+=2){
                float a=j*9;
                T(new(-5,h,a),new(-5,h+2.7f,a),7.2f,7,"564f3e",10);
                T(new(-5,h+2,a),new(-5,h+3,a),6.5f,6.5f,"baa983",10);
                B(3,h+2,a,2,3,5,"293135");
                T(new(-16,h,a),new(-17,h+29,a),.45f,.23f,"342f29",4);
            }
            B(0,h+5,7,8,5,4,"403e32");
            T(new(0,h+6,7),new(20,h+6,7),.83f,.6f,"252a27",5);
            for(int j=0;j<18;j++)B(J()*17,h+.2f,J()*15,R()*5+1,.6f,R()*4+1,"766b52",.2f);
        }
        void Soldier(float x,float y,float h,float angle){
            Place(OnGround(x,y-h*U,h),angle);
            string cloth=R()<.5f?"656042":"514e38";
            foreach(int k in new[]{-1,1}){
                var p=new Vector3(2*k,1,k*2);
                T(p,new(0,9,k*1.5f),1.2f,1.65f,cloth);
                B(2*k,.9f,2*k,4,1.8f,2,"282620");
                T(new(0,15,2*k),new(4,12,3*k),1.2f,.95f,cloth);
                T(new(4,12,3*k),new(6+k,14,1),.92f,.9f,"81543a");
            }
            T(new(0,8,0),new(1,16,0),2.5f,3.3f,cloth);
            B(-2.5f,12,0,3,6,5,"403e2b");
            T(new(1,15,0),new(2,20,0),1.7f,2,"7d4e31");
            T(new(1.7f,18,0),new(1.7f,20.4f,0),2.7f,2,"41412f",8);
            B(5,14,2,10,1.65f,1.3f,"202222");
            T(new(5,14,2),new(14,15,2),.6f,.34f,"272321");
        }
        void Village(){
            town=new Shape();
            Place(Vector3.Zero,0);
            B(810,-1,731,3350,2,3150,"d3b183",0,1);
            House(1199,341,205,156,106,3);
            House(1519,435,165,148,88,1);
            House(1649,251,189,165,101,2);
            House(1303,39,194,159,110,0);
            House(1570,-71,179,171,120,1);
            House(432,578,208,166,108,0);
            House(275,797,202,174,106,1);
            House(813,813,188,168,98,0);
            Wall(909,0,1168,134,33);
            Wall(1151,223,1224,173,26,true);
            Wall(1423,268,1632,172,27,true);
            Wall(1192,538,1346,461,27,true);
            Wall(1383,10,1625,130,33);
            Wall(944,399,1189,520,34);Wall(944,399,1065,318,34);
            Wall(1346,461,1518,557,33);Wall(1518,557,1634,491,32);
            Wall(1515,564,1648,639,31);Wall(1502,681,1515,676,28);
            Wall(1515,676,1635,602,32);
            Wall(126,358,211,299,19,true);Wall(211,299,301,345,13,true);
            Wall(0,433,100,377,17,true);Wall(0,560,168,461,19,true);
            Wall(183,473,329,390,22,true);
            Wall(0,501,125,568,17,true);Wall(0,667,210,536,22,true);
            Wall(217,534,327,593,25);Wall(0,773,262,612,24,true);
            Wall(282,659,183,716,23);Wall(535,751,795,615,36);
            Wall(795,615,493,454,36);Wall(451,434,377,398,31,true);
            Wall(442,824,528,778,38);Wall(531,777,633,843,38);
            Wall(618,828,834,695,33);Wall(834,695,988,779,28,true);
            Place(OnGround(988,270));
            B(0,33,0,54,3,55,"c26f43");
            for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)B(a*24,17,b*24,2,34,2,"503025");
            Place(OnGround(717,661));
            for(int i=-5;i<6;i++)B(i*8,29,0,7.5f,2,74,"a97344",.19f);
            B(0,14,0,82,28,70,"966441");
            foreach(var (x,y) in new[]{(952,223),(1053,172)}){
                Place(OnGround(x,y));T(new(0,0,0),new(0,22,0),15,15,"a38e68",14);
                T(new(0,22,0),new(0,23,0),12,12,"ece5d8",14);
                B(0,43,0,34,3,21,"836343");
                for(int b=-1;b<=1;b+=2)B(b*14,29,0,1.5f,29,1.5f,"694732");
            }
            foreach(var (x,y) in new[]{(1220,553),(1265,536),(1192,649),(1162,735),(1220,707),(1096,306),(1097,362),(1578,552),(142,875),(57,773),(528,810),(609,649),(1093,42),(1446,96),(1637,473),(1341,785)})Palm(x,y,.69f+.49f*R());
            foreach(var (x,y) in new[]{(1290,842),(1355,736),(1409,679),(126,282),(908,752)}){
                Place(OnGround(x,y),0);
                B(0,45,0,2.4f,90,2.4f,"705339");B(0,83,0,15,2,2,"664b34");
                B(-6,86,0,2,4,2,"483e33");B(6,86,0,2,4,2,"483e33");
            }
            foreach(var (x,y) in new[]{(637,637),(597,589),(584,504),(1422,757),(121,569),(1580,434),(238,494),(736,348),(1079,379),(1499,629),(366,429)}){
                for(int i=0;i<54;i++){
                    var p=OnGround(x,y)+new Vector3(J(),R(),J())*(x==637?27:8);
                    town.Rock(p,Vector3.One*(x==637?16:4)*(.45f+R()*.5f),C(R()<.46f?"505229":"776e32"),6);
                }
            }
            Tank(88,132,-1.23f,-.14f);
            Tank(108,439,-1.18f,2.91f);
            Tank(229,247,-1.17f,-1.17f,.82f,true);
            Tank(418,167,-.21f,-.43f,.9f);
            Tank(927,136,1.86f,3.29f,.91f);
            Tank(1012,546,1.86f,3.25f,.94f);
            Tank(1201,758,1.94f,2.90f);
            Tank(1405,847,2.05f,3.13f);
            foreach(var (x,y) in new[]{(296,328),(241,574),(260,582),(295,565),(894,723),(699,388),(1369,236),(1309,127),(1139,288),(1115,312)})Soldier(x,y,0,-.7f+J());
            Soldier(514,582,108,1.36f);Soldier(390,625,108,2);Soldier(1177,369,106,3);Soldier(1285,316,106,3.4f);
            Soldier(1296,125,110,3.3f);Soldier(1561,463,88,3.4f);
            Place(Vector3.Zero,0);
            for(int i=0;i<1700;i++){
                float x=R()*1760,y=R()*980;
                var p=OnGround(x,y);
                float r=.48f+R()*R()*2;
                town.Tri(p+new Vector3(-r,0,-r),p+new Vector3(0,r,0),p+new Vector3(r,0,0),C(R()<.5f?"795b41":"b99770"));
            }
        }
    }
}
