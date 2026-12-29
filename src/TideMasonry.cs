using Godot;
using System;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        // Give this building a distinct palette at import, so the untouched
        // portions are identical before and after the mesh swap.
        static Color CustomsPaint(Color c){
            int k=(int)Round(c.A*255);
            if(k==2&&c.G>c.R)c.A=20/255f;
            if(k is 0 or 12)c.A=21/255f;
            return c;
        }

        // All particles are evaluated against the port clock. Fast chips
        // leave the pile, heavy units tumble outward, loose material falls
        // later into the gap. A second impact does not replay earlier bursts.
        void EjectMasonry(FramePlan plan,Scar hit,float t){
            var src=hit.Chips;
            if(src==null||src.Count==0)return;
            var local=plan.LocalPoint(hit.Hit);
            bool roof=local.Y>=plan.Roof-.45f;
            var n=plan.Out(new(local.X,0,local.Z));
            if(n==Vector3.Zero)n=Vector3.Back;
            var across=Vector3.Up.Cross(n);
            float plane=n.X!=0?plan.X:plan.Z;
            float edge=n.Z>0&&plan.Customs?8.2f:1.8f;
            var foot=local+n*(plane+edge-local.Dot(n))-Vector3.Up*local.Y;
            int seed=(int)(Abs(local.X)*47+local.Y*61);
            var design=plan.Design;
            float factor=Min(1,plan.Radius/15);
            for(int i=0;i<(int)(156*factor);i++){
                int key=seed+i*23;
                float u=Hash01(key),v=Hash01(key+1),w=Hash01(key+2);
                var chip=src[i%src.Count];
                bool fast=i<48,late=i>112;
                float a=t-(fast?.078f*u:late?.38f+.76f*u:.09f+.36f*u);
                if(a<0||fast&&a>2.1f)continue;
                bool metal=roof&&(chip.Material==20&&i%3!=2||i%4==0);
                bool timber=chip.Material is 4 or 207||roof&&i%3==2;
                bool shard=chip.Material==1;
                bool brick=!metal&&!timber&&!shard&&i%5<2;
                bool block=!metal&&!timber&&!brick&&!shard&&i%9==4;
                bool tile=false;
                if(design!=null){
                    tile=roof&&(design.Cover is "clay" or "slate")&&i%3!=2;
                    metal=roof&&design.Cover=="zinc"&&i%3==0;
                    timber=!metal&&!tile&&(chip.Material is 4 or 207||design.Wall=="timber"&&i%3!=0||
                        design.Frame=="oak"&&i%5==1);
                    brick=tile||!timber&&!shard&&!metal&&design.Wall=="brick"&&i%5<2;
                    block=!metal&&!timber&&!brick&&!shard&&i%(design.Wall=="stone"?4:8)==0;
                }
                float radius=fast?.27f+.83f*w:brick?.64f+.53f*w:block?1.21f+1.18f*w:.47f+1.23f*w;
                radius*=factor;
                var from=chip.Position+new Vector3(2*u-1,v*2-1,w*2-1);
                if(roof)from.Y=Min(from.Y,local.Y+6);
                var delta=across*((v-.5f)*(fast?76:33))+n*(fast?15+w*32:2+w*w*16);
                delta*=factor;
                var end=foot+delta;
                float restHeight=radius*(brick||block?.6f:.48f);
                float stack=Max(0,1-(delta/factor-n*4).Length()/15);
                end.Y=restHeight+stack*stack*factor*(late?5.1f:3.65f)*(.53f+u*.59f);
                // Some roof fragments disappear back through the opening.
                bool inward=roof&&(!fast&&i%3!=0)||!roof&&i%8==1;
                if(inward){
                    end=local-n*(6+w*9)+across*((v-.5f)*17);
                    end.Y=1;
                }
                const float gravity=85;
                float lift=fast?21+u*46:late?3+8*v:8+30*w;
                float flight=(lift+Sqrt(lift*lift+4*gravity*Max(0,from.Y-end.Y)))/(2*gravity);
                float s=Min(a,flight),rest=Max(0,a-flight);
                if((fast||inward)&&rest>.3f)continue;
                float hop=fast?.23f:.11f+.08f*u;
                float bounce=Min(hop,rest);
                // Interpolating the chord already accounts for the net fall.
                // Add only the rise above it so contact is exactly at end.Y.
                var p=from.Lerp(end,s/flight)+Vector3.Up*gravity*(s*(flight-s)+bounce*(hop-bounce));
                if(rest>0)p+=n*(bounce*8*w);
                p=plan.World(p);
                float spin=(s+bounce)*(3+u*9);
                float roll=spin*(1-Ease(0,hop,rest))+(u-.5f)*(metal||timber?.31f:.96f);
                var basis=Yaw(spin+v*6.28f)*new Basis(Vector3.Back,roll);
                var scale=metal?new Vector3(1.04f,.68f,.83f):timber?new Vector3(2.65f,.65f,.69f):
                    block?new Vector3(1.42f,.98f,1.17f):Vector3.One;
                if(tile)scale=new Vector3(1,.41f,1.33f);
                if(fast)scale*=.71f;
                var color=metal?C("679086"):timber?C("815033"):brick?(u>.45f?C("ad5030"):C("cb8054")):
                    shard?C("698a92"):block?C("d6c3a0"):chip.Paint.Lerp(C("b89570"),.4f);
                if(design!=null){
                    if(tile)color=design.Cover=="slate"?C("54565a"):C("b45838");
                    else if(metal)color=C("788a94");
                    else if(!brick&&!timber&&!shard)color=design.Wall=="stone"?C("d9bd94"):C("b6aea2");
                }
                var pool=metal?sheets:timber||block||brick?blocks:splinters;
                pool.Add(new(basis*Basis.FromScale(scale*radius),p),color.Darkened(w*.31f));
                if(rest>0&&!inward){
                    var pad=Yaw(spin+v*6.28f)*Basis.FromScale(new Vector3(3.38f*radius*scale.X,1,2.52f*radius*scale.Z));
                    fallenShadow.Add(new(pad,new(p.X-.9f,.16f,p.Z+.3f)));
                    if(rest<.96f&&i%6==0)
                        Puff(p+Vector3.Up*rest*6-Vector3.Right*rest*4,6+rest*23,v,i,0,rest,
                            new(.74f,.59f,.46f,.64f*(1-rest/.96f)));
                }
                if(fast&&a<.42f&&i%3==0)
                    Spark(p,p-plan.Axes*(end-from)*.13f-Vector3.Up*(lift-2*gravity*s)*.071f,1.38f,pearl,1-a/.42f);
            }
        }
        sealed partial class WallCut
        {
            // A narrow roof or pole attachment cannot hang in mid-air.
            // Sample rings through each support. Cut off the portion above
            // a failed ring, leaving other roof and wall sections in place.
            float cutoff=float.MaxValue;
            float cupola,leftStack,rightStack,leftPole,rightPole;
            void CheckSupports(){
                float Limit(float x,float z,float lo,float hi,float radius,int required){
                    for(float h=lo;h<=hi;h+=1.2f){
                        int carried=0;
                        for(int i=0;i<12;i++){
                            var v=Vector2.FromAngle(i*Tau/12)*radius;
                            if(Sdf(new(x+v.X,h,z+v.Y),.6f)>0)carried++;
                        }
                        if(carried<required)return h;
                    }
                    return float.MaxValue;
                }
                cupola=Limit(0,4,53,69,9.5f,5);
                leftStack=Limit(-28,-6,49,55,3,4);
                rightStack=Limit(28,-6,49,55,3,4);
                leftPole=Limit(-35,42,1,38,.28f,3);
                rightPole=Limit(35,42,1,38,.28f,3);
            }
            float HeightLimit(Vector3 a,Vector3 b,Vector3 c){
                var lo=a.Min(b).Min(c);var hi=a.Max(b).Max(c);
                if(lo.Z>41&&hi.Y<=41)return lo.X<0?leftPole:rightPole;
                if(lo.Y>=47.9f&&lo.X>=-14&&hi.X<=14&&lo.Z>=-10&&hi.Z<=18)return cupola;
                if(lo.Y>=42.9f&&lo.Z>=-12&&hi.Z<=0&&hi.X-lo.X<10)
                    return lo.X<0?leftStack:rightStack;
                return float.MaxValue;
            }
            int chipCount;
            // Sample only fresh breaks. Reservoir sampling bounds storage even
            // when the impact intersects hundreds of trim and column faces.
            void SampleChip(Vector3 a,Vector3 b,Color paint){
                var p=(a+b)*.5f;
                float dist=p.DistanceSquaredTo(strikes[^1]);
                if(dist>24*24||a.DistanceSquaredTo(b)<.09f)return;
                for(int i=0;i<strikes.Length-1;i++)
                    if(p.DistanceSquaredTo(strikes[i])<dist)return;
                var chip=new Chip(impactSection.LocalPoint(frame.World(p)),(int)Round(paint.A*255),new Color(paint,1));
                chipCount++;
                if(chipCount<=128)result.Chips.Add(chip);
                else{
                    int index=(int)(Hash01(chipCount*37)*chipCount);
                    if(index<128)result.Chips[index]=chip;
                }
            }
            const int Brick=206,Timber=207,Stone=208,Metal=209;
            static readonly Color limestone=Tone("dec49b",Stone),brick=Tone("ad5f3d",Brick),
                oak=Tone("815338",Timber),copper=Tone("6f937f",Metal),mortar=Tone("78634e",Room);

            // The house is built from two overlapping solid facade models.
            // Open the finish a little wider than the internal bonded brickwork.
            float CustomsStrength(int k,Vector3 a,Vector3 b,Vector3 c){
                if(Max(a.Y,Max(b.Y,c.Y))<=2.5f)return 10;
                return k switch{
                    1=>-4, 2 or 20=>.4f, 4=>1, 5=>.6f, 11=>-2,
                    _ when Min(a.Y,Min(b.Y,c.Y))>=frame.Roof=>1,
                    _ when Min(a.Z,Min(b.Z,c.Z))>frame.Z+3=>.7f,
                    _=>-1.1f
                };
            }
            void MasonryStructure(){
                float w=frame.X-2,d=frame.Z-2;
                Block(new(0,1.7f,0),new(2*w,.65f,2*d),slab,12);
                // Floor plate, two cross walls with doorways, passage,
                // timber joists, and a clerks' counter facing the portico.
                Block(new(0,22.1f,0),new(2*w,1.72f,2*d),slab,4.5f);
                for(int side=-1;side<=1;side+=2){
                    for(int level=0;level<2;level++){
                        float y=level==0?2:23,h=level==0?19.3f:16.8f;
                        float x=side*17;
                        Block(new(x,y+h/2,-14),new(2,h,23),mortar,3.8f);
                        Block(new(x,y+h/2,16),new(2,h,20),wall,3.8f);
                        Block(new(x,y+h-2,1.8f),new(2.12f,4,9.5f),beam,3);
                        Block(new(side*29,y+h/2,-8),new(25,h,1.6f),wall,3.8f);
                        Block(new(side*27,y+3,10),new(12,6,4),dark,1);
                        Block(new(side*27,y+6.3f,10),new(13,.7f,5),oak,1);
                    }
                }
                for(int j=-4;j<=4;j++){
                    float z=j*5.85f;
                    Block(new(0,20.5f,z),new(2*w,1.67f,1.1f),oak,4);
                    Block(new(0,39.3f,z),new(2*w,1.42f,1.2f),oak,3);
                }
                Courses(Vector3.Left,frame.X,frame.Z);
                Courses(Vector3.Right,frame.X,frame.Z);
                Courses(Vector3.Back,frame.Z,frame.X);
                Courses(Vector3.Forward,frame.Z,frame.X);
                Rafters();
            }

            // Stagger the vertical joints every other row. Only the area near a
            // cut needs individual headers and stretchers. The inner wall is
            // continuous away from the breach. Hashes keep the courses fixed
            // across subsequent hits even when different rows become visible.
            void Courses(Vector3 n,float plane,float half){
                var along=Vector3.Up.Cross(n);
                var design=frame.Design;
                bool stone=design?.Wall=="stone";
                float thick=design?.Thickness??2.2f;
                float course=design?.Course??1.72f;
                float unit=design?.Unit??4.32f;
                var center=n*(plane-thick)+Vector3.Up*(frame.Roof/2);
                Block(center,new Vector3(Abs(n.X)*1.5f+Abs(n.Z)*2*(half-1.3f),frame.Roof-3,
                    Abs(n.Z)*1.5f+Abs(n.X)*2*(half-1.3f)),mortar,2.25f);
                int rows=design==null?22:(int)Floor((frame.Roof-2)/course);
                for(int row=0;row<rows;row++){
                    float y=design==null?2.86f+1.72f*row:2+(row+.5f)*course;
                    float size=row%4==3&&!stone?unit*.5625f:unit;
                    int count=(int)Ceiling(half/size)+1;
                    for(int i=-count;i<=count;i++){
                        float x=(i+.5f*(row%2))*size;
                        if(Abs(x)>half+.3f)continue;
                        int k=(row+1)*563+i*11;
                        var p=n*(plane-1.24f)+along*x+Vector3.Up*y;
                        float e=Sdf(p,2.9f);
                        if(losses.Length>0)e=Min(e,Fracture(p)+1.1f);
                        if(e>10||e< -1.8f+2.8f*Hash01(k))continue;
                        float len=Min(half-Abs(x),size*.5f-.07f);
                        if(len<.23f)continue;
                        float cover=Min(.17f,Sdf(p,0)*-.37f);
                        p+=n*Min(.24f,cover+.26f*Hash01(k+1));
                        var u=along*len;var v=Vector3.Up*(course*.5f-.07f);
                        var c=Hash01(k+2) switch{<.24f=>Tone("7f4734",Brick),<.49f=>Tone("c6764b",Brick),
                            <.69f=>Tone("9c5436",Brick),<.8f=>Tone("c3966c",Brick),_=>brick};
                        if(stone)c=Hash01(k+2) switch{<.32f=>Tone("bf996c",Stone),
                            <.72f=>limestone,_=>Tone("cfad88",Stone)};
                        // Stepped, chipped front edge and a deeper, dark return.
                        Vector3 Front(int j,float dx,float dy)=>p+u*dx+v*dy+n*(.75f+.51f*Hash01(k+j))
                            +along*((Hash01(k+j+1)-.5f)*.58f);
                        var a=Front(3,-1,-1);var b=Front(4,1,-1);var h=Front(5,1,1);var l=Front(6,-1,1);
                        var inset=n*(thick+.12f+Hash01(k+9));
                        void Side(Vector3 a,Vector3 b){
                            Raw(a,a-inset,b-inset,c);Raw(b-inset,b,a,c);
                        }
                        Raw(a,b,h,c);Raw(h,l,a,c);
                        Side(a,b);Side(b,h);Side(h,l);Side(l,a);
                        Raw(a-inset,h-inset,b-inset,wall);Raw(h-inset,a-inset,l-inset,wall);
                    }
                }
            }

            // Four sloping planes converge on a short ridge. Clip rafters
            // and ties against the same blast as the original copper sheets.
            void Rafters(){
                float ridge=21.6f;
                Block(new(0,53,0),new(44,1.74f,1.7f),oak,5);
                for(int side=-1;side<=1;side+=2){
                    for(int i=-7;i<=7;i++){
                        float x=i*6.12f;
                        float r=Math.Clamp(x,-ridge,ridge);
                        Rafter(new(x,41.25f,side*28.7f),new(r,53,0),.76f);
                    }
                    for(int i=-3;i<=3;i++)
                        Rafter(new(side*44,41.25f,i*6.8f),new(side*ridge,53,0),.74f);
                }
                for(int i=-2;i<=2;i++)
                    Block(new(i*9,46,0),new(1.1f,11,1.2f),oak,4);
            }
            void Rafter(Vector3 start,Vector3 end,float width,Color? material=null){
                var axis=(end-start).Normalized();
                var u=axis.Cross(Vector3.Up).Normalized()*width;var v=u.Cross(axis);
                for(int j=0;j<4;j++){
                    Point Sample(Vector3 p)=>new(p,default,Sdf(p,4));
                    Panel(Sample(start+u-v),Sample(start+u+v),Sample(end+u+v),Sample(end+u-v),
                        frame.Axes*u.Normalized(),material??oak,4,false);
                    (u,v)=(v,-u);
                }
            }
        }
    }
}
