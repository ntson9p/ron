using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;
internal partial class Battle
{
    sealed partial class Ember
    {
        readonly record struct Burst(Vector3 At,float Time,int Style,float Width,int Seed,bool Mirror);
        readonly List<Burst> bursts=new();
        readonly Batch[] clouds=new Batch[3],shadows=new Batch[3];
        readonly Vector4[] lights=new Vector4[5],scars=new Vector4[10];
        Batch glow,spray,chunks,smudges;
        static readonly Basis GroundPlane=new(Vector3.Right,Vector3.Forward,Vector3.Up);
        static readonly Color Coal=C("271d16"),Steel=C("242427"),Amber=C("ffab50"),Bone=C("fff5e3");
        static float Sat(float t)=>Math.Clamp(t,0,1);
        static Color Tint(Color color,float alpha)=>new(color,Sat(alpha));
        static Transform3D Sprite(Vector3 position,float w,float h,float turn=0){
            var face=Eye*new Basis(Vector3.Back,turn);
            return new(new Basis(face.X*w,face.Y*h,face.Z),position);
        }
        Batch Cards(string name,ShaderMaterial shader,int count,int priority){
            shader.RenderPriority=priority;
            return new Batch(app,new QuadMesh{Size=Vector2.One,Material=shader},count,name);
        }
        void Effects(){
            for(int i=0;i<3;i++){
                using var file=new CityStream($"res://assets/ember/vol{i}.dat");
                using var decoder=new BrotliStream(file,CompressionMode.Decompress);
                ImageTexture FrameSet(int size,int channels){
                    var pixels=new byte[size*size*64*channels];
                    decoder.ReadExactly(pixels);
                    return Layer(8*size,8*size,pixels,channels==4?Image.Format.Rgba8:Image.Format.R8);
                }
                var vol=Surface("volume");
                vol.SetShaderParameter("atlas",FrameSet(512,4));
                vol.SetShaderParameter("noise_tex",grain);
                vol.SetShaderParameter("masonry",i==2);
                // Ten impacts plus two fuel sources, each with up to
                // eleven overlapping parcels and nine small flames.
                int capacity=i==1?50:28;
                clouds[i]=Cards("Baked volume "+i,vol,capacity,i);
                var shadow=Surface("volume");
                shadow.SetShaderParameter("shade",true);
                shadow.SetShaderParameter("atlas",FrameSet(104,1));
                shadows[i]=Cards("Smoke shadow "+i,shadow,capacity,-6);
            }
            glow=Cards("Incandescence",Surface("glow"),840,5);
            var dust=Surface("particle");
            dust.SetShaderParameter("noise_tex",grain);
            spray=Cards("Dust and vapor",dust,6000,3);
            var dirt=Surface("particle");
            dirt.SetShaderParameter("noise_tex",grain);
            smudges=Cards("Contact shadows",dirt,1024,-5);
            var mesh=new Shape();mesh.Rock(Vector3.Zero,new(.78f,.44f,.52f),Colors.White,5);
            chunks=new(app,mesh.Mesh(Surface("chip")),3800,"Clods and shrapnel");
        }
        static float Cell(float age)=>Math.Clamp((Sqrt(.021f*.021f+.0036f*age)-.021f)/.0018f,0,63);
        // Mirrored volumes share one wind in map coordinates. Newly released
        // smoke takes a short time to pick it up, then moves at steady speed.
        static Vector3 Wind(float age)=>new Vector3(25,0,4)*(age-(1-Exp(-3*age))/3);
        void Volume(int kind,Vector3 origin,float age,float w,bool flip=false,float white=0,float alpha=1){
            if(age<0||age>4.85f||alpha<.005f)return;
            var v=new Color(Cell(age),flip?-1:1,white,alpha);
            var center=origin+Eye.Y*(.22f*w)+Eye.Z*(.081f*w);
            clouds[kind].Add(new(new(Eye.X*w,Eye.Y*w,Eye.Z*w),center),Colors.White,v);
            var foot=origin+new Vector3(origin.Y*.43f,.67f-origin.Y,origin.Y*1.2f);
            shadows[kind].Add(new(GroundPlane.Scaled(Vector3.One*(w*1.6f)),foot),Colors.White,v);
        }
        void Light(Vector3 p,float size,Color c,float strength){
            if(strength>0)glow.Add(Sprite(p+Eye.Z*(4+size*.69f),size,size),Tint(c,strength));
        }
        void Line(Vector3 a,Vector3 b,float w,Color c){
            var d=Map(b-a);
            if(d.Length()<.01f)return;
            glow.Add(Sprite((a+b)*.5f,d.Length(),w,-d.Angle()),c,new(1,0,0,0));
        }
        void Dust(Vector3 p,float w,float h,Color c,float a,float key,float variation=1,float angle=0){
            if(a>.008f)spray.Add(Sprite(p,w,h,angle),Tint(c,a),new(key,variation,0,0));
        }
        void Shadow(Vector3 p,float w,float a){
            var q=p+new Vector3(p.Y*.43f,.8f-p.Y,p.Y*1.2f);
            smudges.Add(new(new(Vector3.Right*w,Vector3.Forward*w,Vector3.Up),q),Tint(Coal,a));
        }
        // One deterministic set of flight paths per burst. Trails sample the
        // same path a fraction of a second in the past, even in slow motion.
        void Eject(Burst shot,float age){
            var rng=new Random(shot.Seed);
            float Rand()=>rng.NextSingle();
            Vector3 at=shot.At;
            float size=shot.Width/540f;
            for(int i=0;i<135;i++){
                float angle=Rand()*Tau;
                float speed=(90+Rand()*407)*size;
                float rise=(74+Rand()*393)*size;
                float scale=(.54f+Pow(Rand(),3)*6.1f)*size;
                float skew=Rand(),spin=Rand()*18-9,born=Rand()*.081f;
                var v=new Vector3(Cos(angle)*speed,rise,Sin(angle)*speed);
                var dir=new Vector3(1,spin,.47f).Normalized();
                float t=age-born;
                if(t<0)continue;
                bool bright=i<6,trail=i<12;
                if(i>=19&&i<55){scale*=.3f;v*=1.4f;}
                Vector3 Path(float u){
                    var p=at+v*((1-Exp(-1.57f*u))*.637f);
                    p.Y-=218*u*u;
                    return p;
                }
                var q=Path(t);
                if(trail&&t<1.85f){
                    for(int j=1;j<=28;j++){
                        float delay=.0025f*j+.00064f*j*j;
                        float u=t-delay;
                        if(u<=0)break;
                        var f=Path(u);
                        if(f.Y<0)continue;
                        float w=(2.6f+delay*37)*size*(.72f+.62f*Abs(Sin(i*18.7f+j*3.71f)));
                        f+=new Vector3(17*delay,delay*14+Sin(j*.83f+i)*w*.18f,0);
                        var c=i<3?Bone:i<6?C("cdb598"):Coal;
                        Dust(f,w*1.12f,w,c,(1-delay*1.7f)*Sat(1.43f-t)*.82f,skew+j*.015f);
                    }
                }
                if(q.Y<=0){
                    float low=0,high=t;
                    for(int j=0;j<9;j++){
                        float u=.5f*(low+high);
                        if(Path(u).Y<0)high=u;else low=u;
                    }
                    q=Path(low);
                    float settle=t-low;
                    q+=new Vector3(v.X,0,v.Z)*(.042f*(1-Exp(-settle*6)));
                    q.Y=scale*.3f+Abs(Sin(settle*17))*18*Exp(-settle*7);
                    if(scale>2&&settle<.6f){
                        float w=scale*(2+settle*11);
                        Dust(q+Vector3.Up*settle*19,w,w*.83f,C("c4a07d"),.59f*(1-settle/.6f),skew);
                    }
                    t=low+Min(.44f,settle);
                }else if(bright&&t<.59f){
                    Light(q,scale*8+10,Amber,(.64f-t)*2);
                    Line(q,Path(Max(0,t-.053f)),2.5f,Amber);
                }
                if(age>2.75f&&scale<2)continue;
                float fsize=scale*Sat((4.8f-age)*2);
                chunks.Add(new(new Basis(dir,t*spin+angle).Scaled(Vector3.One*fsize),q),i%5==0?Steel:i%3==0?C("956748"):Coal);
                if(scale>1.65f)Shadow(q,fsize*1.9f,.76f);
                if(i>=19&&i<55&&age<.35f)Line(q,Path(Max(0,t-.034f)),.8f,Tint(Bone,1-age*3));
            }
        }
        void Jets(Burst b,float age){
            if(age>1.26f)return;
            var rng=new Random(b.Seed*3);
            float Rnd()=>rng.NextSingle();
            float size=b.Width/590;
            int rays=b.Style==1?9:20;
            for(int i=0;i<rays;i++){
                float angle=Rnd()*Tau;
                float speed=75+Rnd()*116;
                float height=103+Rnd()*243;
                float fan=(b.Style==2?1.18f:.96f)*size;
                var velocity=new Vector3(Cos(angle)*speed,height,Sin(angle)*speed)*fan;
                float bias=Rnd()*.17f;
                var tint=i%6==0?C("f3e1b7"):i%3==0?C("965f38"):C("49311f");
                for(int j=0;j<31;j++){
                    float t=age*(1.72f+bias),u=(j+Rnd())/31;
                    float f=1-Exp(-4.7f*t);
                    float wide=3.5f+13*age;
                    var spread=new Vector3(Rnd()-.5f,Rnd()-.5f,Rnd()-.5f);
                    float r=Rnd();
                    var p=b.At+velocity*(u*f)+spread*wide*f;
                    p.Y-=171*t*t*(.26f+.4f*r);
                    if(p.Y<1)continue;
                    float s=size*(1.52f-u)*(1+3*r)*Sat(1.32f-age);
                    if(j%2==0){
                        var z=1.5f*s+2;
                        Dust(p,z,z*2,tint,Sat(1.45f-1.92f*age),u,.78f,Atan2(-velocity.X,velocity.Y));
                    }else{
                        var axis=velocity.Normalized();
                        var cross=Vector3.Up.Cross(axis).Normalized();
                        chunks.Add(new(new(cross*s*.37f,axis*s*(2.5f-2*Sat(age*2)),cross.Cross(axis)*s*.31f),p),tint);
                    }
                }
            }
        }
        void Ignite(Burst b,float age,int lamp){
            float w=b.Width;
            var p=b.At;
            float fire=b.Style==1?1:b.Style==2?.64f:.44f;
            float shine=Exp(-age*(b.Style==1?7:12));
            if(lamp<5)lights[lamp]=new(p.X,p.Y+40,p.Z,fire*(4.1f*shine+.58f*Exp(-age*3)));
            Volume(b.Style,p+Wind(age),age,w,b.Mirror);
            if(age<.82f){
                var heart=p+Vector3.Up*w*(.035f+.085f*(1-Exp(-age*8)))+Eye.Z*w*.14f;
                float bloom=w*(.41f+.46f*(1-Exp(-age*22)));
                Light(heart,bloom,Amber,shine*fire*1.3f);
                Light(heart,bloom*.57f,C("ffdb92"),shine*fire*2.9f);
                Light(heart,bloom*.37f,Bone,shine*fire*3.2f);
                Light(heart,bloom*.31f,Bone,shine*fire*2.4f);
                float d=w*.78f*(1-Exp(-age*6));
                glow.Add(new(GroundPlane.Scaled(Vector3.One*d),new(p.X,1,p.Z)),Tint(Amber,.6f*Exp(-age*7)),new(2,0,0,0));
            }
            if(age<.84f&&b.Style==1){
                // Short-lived incandescent pockets spread and cool at different rates.
                for(int j=0;j<13;j++){
                    float a=j*2.31f+b.Seed;
                    float radius=w*(.041f+.083f*Abs(Sin(32*a)))*(1-Exp(-age*14));
                    float f=1-Sat((age-.04f)/(.27f+.37f*Abs(Sin(9*a))));
                    var q=p+new Vector3(Cos(a)*radius,(.052f+.18f*age)*w+radius*(.38f+.58f*Sin(a)),Sin(a)*radius);
                    Light(q,radius*1.6f,Amber,f);
                    Light(q,radius*.81f,Bone,f*1.8f);
                }
            }
            if(age<1.95f){
                for(int j=0;j<24;j++){
                    float a=j*2.4f+b.Seed;
                    float u=.63f+.26f*Sin(2.25f*j),f=1-Exp(-age*4.5f);
                    var q=p+new Vector3(Cos(a),.11f,Sin(a))*(u*w*.38f*f)+Wind(age)*.5f;
                    float d=(.028f+age*.19f)*w;
                    Dust(q,d,d*.53f,C("d3b38a"),.31f*(1-age*.53f),u,.86f);
                }
            }
            Jets(b,age);
            Eject(b,age);
        }

        void Smolder(Burst shot,float t,int lamp){
            var p=shot.At;
            float fade=Sat((t-.31f)*2)*Sat((6.85f-t)*.72f);
            if(fade<=0)return;
            float heat=fade*(.70f+Sin(t*24)*.07f+.12f*Sin(t*46));
            if(lamp<5&&t>.7f)lights[lamp]=new(p.X,p.Y+30,p.Z,.39f*heat);
            // Feed a single rising column from the hot wreck. Each parcel
            // starts small at the source and grows along the same streamline.
            for(int j=0;j<15;j++){
                float key=shot.Seed+j*19.37f;
                float a=t-(.32f+j*.405f+.054f*Sin(key*7));
                if(a<=0||a>=3.8f)continue;
                float lift=63*a-7*(1-Exp(-3*a));
                var from=p+Wind(a)+new Vector3(7*Sin(key),6+lift,6*Cos(key*3));
                float width=87+52*a+22*Log(1+2*a)+9*Sin(key*4);
                float alpha=.68f*Sat(a*2.2f)*Sat((3.8f-a)*.8f)*fade*Sat((15-j)*.32f);
                Volume(1,from,1.14f+.76f*a,width,shot.Mirror,-.23f,alpha);
            }
            for(int j=0;j<9;j++){
                float a=(t+.17f*j)%.76f;
                var from=p+new Vector3(29*Sin(shot.Seed+j*73),19+a*19,19*Cos(7*j));
                Volume(1,from+Wind(a),a,50+18*Sin(71*j),j%2==1,0,fade*Sat(2.28f-3*a));
                Light(from+Vector3.Up*14,51,Amber,.4f*heat);
            }
            for(int j=0;j<37;j++){
                float a=(t*1.21f+j*.173f)%1;
                var tip=p+new Vector3(24*Sin(j*17)+a*39,36+137*a,22*Cos(j*23)+a*27);
                Line(tip,tip-Vector3.Up*(4+4*Sin(j)),1.45f,Tint(Amber,fade*(1-a)));
            }
        }
        void DrawFx(){
            Array.Clear(lights);Array.Clear(scars);
            int lamp=0,active=0,burning=0;
            for(int i=bursts.Count-1;i>=0;i--){
                var b=bursts[i];float age=clock-b.Time;
                if(age<0)continue;
                int k=active++;
                if(k<10)scars[k]=new(b.At.X,b.At.Y,b.At.Z,b.Width*.159f*Sat(age*9));
                if(age<4.8f)Ignite(b,age,lamp);
                if(b.Style==1&&age<6.85f&&burning++<2)Smolder(b,age,lamp);
                lamp++;
            }
            if(demo){
                Muzzle(929,137,416,157,2.14f);
                Muzzle(83,128,541,392,1.57f);
                Muzzle(1012,548,544,379,2.49f);
                Muzzle(1210,758,1101,875,.39f);
                Muzzle(113,444,1181,260,1.94f);
                Muzzle(1407,853,493,481,3.92f);
                Muzzle(228,246,1181,260,2.54f);
                Muzzle(229,246,1016,542,4.89f);
                Muzzle(83,128,767,362,5.94f);
                if(clock>2.32f&&clock<4.1f){
                    float a=clock-2.32f;
                    Volume(2,OnGround(631,407)+Vector3.Up*18+Wind(a),a*1.62f,197,false,1,Sat(1.42f-a));
                }
            }
            foreach(var m in shadows)m.Flush();
            foreach(var m in clouds)m.Flush();
            spray.Flush();glow.Flush();chunks.Flush();smudges.Flush();
            sand.SetShaderParameter("lights",lights);
            sand.SetShaderParameter("scars",scars);
        }
        void Muzzle(float x,float y,float tx,float ty,float start){
            float t=clock-start;
            if(t<0||t>1.52f)return;
            var q=OnGround(x,y)+Vector3.Up*33;
            var target=OnGround(tx,ty);
            var p=q+(target-q).Normalized()*83;
            float u=t/.5f;
            if(u<1)Line(p.Lerp(target,u),p.Lerp(target,Max(0,u-.092f)),2.64f,Amber);
            if(x==929&&u<3.2f)for(int j=0;j<87;j++){
                float k=j/87f,spent=t-k*.5f;
                if(spent<0||spent>1.1f)continue;
                var pos=p.Lerp(target,k)+new Vector3(16*spent,spent*(17+6*Sin(j*6.39f)),3*Sin(2*j));
                float opacity=1-spent/1.1f;
                Dust(pos-Vector3.Up*3,9+20*spent,7+12*spent,C("938579"),.72f*opacity,k);
                Dust(pos,10+15*spent,6+12*spent,C("faf6ef"),opacity,k);
            }
            Light(p,107,Bone,1.43f*Exp(-13*t));
            Volume(2,p+Wind(t),t*2,x==228?292:194,false,.94f,.89f*Sat(1.26f-t));
        }
    }
}
