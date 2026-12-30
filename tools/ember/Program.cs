// Offline optical volume renderer. Units are fractions of the camera's
// square field, not physical measurements. Run from the project root.
using System.IO.Compression;
using System.Numerics;
using static System.MathF;

class Plume {
    const int W=512, D=304, N=128, S=104;
    const float view=.61f, up=.7924f;
    static readonly float[] field=new float[N*N*N];
    static float Mix(float a,float b,float t)=>a+(b-a)*t;
    static float Sat(float f)=>Math.Clamp(f,0,1);
    static float Curve(float f){f=Sat(f);return f*f*(3-2*f);}
    static void Noise(){
        var r=new Random(4321);
        for(int s=4;s<=N;s*=2){
            var v=new float[s*s*s];
            for(int i=0;i<v.Length;i++)v[i]=r.NextSingle()*2-1;
            int mask=s-1;
            Parallel.For(0,N,z=>{
                float Val(int i,int j,int k)=>v[((k&mask)*s+(j&mask))*s+(i&mask)];
                for(int y=0;y<N;y++)for(int x=0;x<N;x++){
                    float a=x*s/(float)N,b=y*s/(float)N,c=z*s/(float)N;
                    int i=(int)a,j=(int)b,k=(int)c;
                    a=Curve(a-i);b=Curve(b-j);c=Curve(c-k);
                    float Plane(int d)=>Mix(Mix(Val(i,j,d),Val(i+1,j,d),a),Mix(Val(i,j+1,d),Val(i+1,j+1,d),a),b);
                    float f=Mix(Plane(k),Plane(k+1),c);
                    field[(z*N+y)*N+x]+=(f*.63f+(.32f-Abs(f)))*Pow(4f/s,.49f);
                }
            });
        }
    }
    static float Noise(float x,float y,float z){
        x+=512;y+=512;z+=512;
        int i=(int)x,j=(int)y,k=(int)z;
        float a=x-i,b=y-j,c=z-k;
        int l=i&127,r=(i+1)&127,u=(j&127)*N,v=((j+1)&127)*N;
        int s=(k&127)*N*N,t=((k+1)&127)*N*N;
        return Mix(Mix(Mix(field[s+u+l],field[s+u+r],a),Mix(field[s+v+l],field[s+v+r],a),b),
                   Mix(Mix(field[t+u+l],field[t+u+r],a),Mix(field[t+v+l],field[t+v+r],a),b),c);
    }
    // A sheared grid, sorted by screen scanline and depth towards the eye.
    // Light travels down the scanlines. Only the active spans need marching.
    readonly float[] fog=new float[W*W*D],fuel=new float[W*W*D],sun=new float[W*D],next=new float[W*D];
    readonly int[] lo=new int[W*D],hi=new int[W*D];
    readonly float[] shade=new float[S*S];
    float t;
    int kind;
    Random rng;
    float R()=>rng.NextSingle();
    float J()=>R()*2-1;
    void Puff(Vector3 p,float r,float amount,float heat,float seed){
        if(r<.002f||amount<=.001f)return;
        float x=(.5f+p.X)*W, y=(.72f-p.Y*up+p.Z*view)*W, z=p.Z*W+D*.5f;
        float rr=r*W;
        float scale=1/(.46f+1.2f*r);
        // Advect detail locally. A shared sideways texture velocity makes
        // even a stationary plume seem to slide across the ground.
        float ox=seed*29+t*3*Cos(seed*37),oy=seed*97-t*8,oz=seed*64+t*2;
        float ir=1/(rr*rr);
        int z0=MaxI(1,(int)(z-rr)),z1=MinI(D-2,(int)(z+rr));
        for(int k=z0;k<=z1;k++){
            float dz=k-z;
            float a=1-dz*dz*ir;
            float dy0=y+view*dz,half=Sqrt(Max(0,a))*rr*up;
            for(int j=MaxI(1,(int)(dy0-half));j<=MinI(W-2,(int)(dy0+half));j++){
                float dy=(j-dy0)/up;
                float rest=a-dy*dy*ir;
                if(rest<.001f)continue;
                float span=rr*Sqrt(rest);
                int begin=MaxI(1,(int)(x-span)),end=MinI(W-2,(int)(x+span)),row=j*D+k;
                if(begin>end)continue;
                lo[row]=MinI(lo[row],begin);hi[row]=MaxI(hi[row],end);
                int addr=row*W;
                for(int i=begin;i<=end;i++){
                    float dx=i-x;
                    float m=rest-dx*dx*ir;
                    float f=Noise(dx*scale+ox,dy*scale+oy,dz*scale+oz);
                    float d=Sat((m+f*.98f-.51f)*2.55f)*Sat(5*m)*amount;
                    if(d<=0)continue;
                    int ix=addr+i;
                    fog[ix]+=d;
                    fuel[ix]+=d*(heat+f*.24f);
                }
            }
        }
    }
    static int MinI(int x,int y)=>x<y?x:y;
    static int MaxI(int x,int y)=>x>y?x:y;
    void Simulate(int style,int frame){
        kind=style;t=.021f*frame+.0009f*frame*frame;
        rng=new Random(13843+style*461);
        float force=1-Exp(-t*6),size=1-Exp(-t*11);
        // Integrated response to buoyancy and entrainment after the impulse.
        float carry=t-(1-Exp(-2.6f*t))/2.6f;
        float mixing=Log(1+1.25f*carry);
        float smoke=Exp(-t*.42f)*(1-Curve((t-2.55f)/2.33f));
        float fire=1-Curve((t-.16f)/.98f);
        // Dense, ascending jets with slow entrainment. A new seed is only
        // chosen per particle. Children stay attached as the column rolls.
        int count=style==0?19:style==1?14:22;
        for(int i=0;i<count;i++){
            float theta=Tau*(i+R())/count;
            float outward=style==0?.17f:style==1?.126f:.191f;
            float l=outward*(.24f+.88f*R());
            float h=(style==0?.54f:style==1?.34f:.41f)*(.43f+.58f*R());
            if(i==0){h=style==0?.56f:.42f;l=.015f;}
            var radial=new Vector3(Cos(theta),0,Sin(theta)*.82f);
            float speed=4+R()*4;
            float grow=1-Exp(-speed*t);
            float seed=R(),fat=.78f+R()*.52f;
            // One outward trajectory per stream. Never offset the axes by
            // a shared phase, which makes even opposite jets fold together.
            float reach=l*(grow+(.165f+.105f*seed)*mixing);
            var tip=radial*reach+Vector3.UnitY*(h*grow);
            float buoyancy=.060f+.019f*seed;
            int n=style==1?7:15;
            for(int j=0;j<n;j++){
                float q=(j+R())/n;
                // The foot stays at the blast site. The rising head pulls a
                // slower, thinning stem behind it, with no bulk translation.
                float lift=buoyancy*q*(1.65f-.65f*q)*carry;
                Vector3 p=tip*q+Vector3.UnitY*(lift+.012f*force);
                float width=style==0?.034f:style==1?.069f:.023f;
                float r=width*(.62f+R()*.60f)*fat*size*(1.14f-q*.45f)+.006f*t+.003f*mixing;
                p+=new Vector3(J(),J(),J())*(r*.53f);
                float temp=style==1?fire*(.28f+1.11f*R()):style==2?Max(0,1.07f-t*1.15f)*(.32f+R()):.35f*Max(0,1-3*t);
                float density=smoke*Exp(-.38f*(1-q)*carry);
                Puff(p,r,density*(.5f+.62f*R()),temp,seed+j*.119f);
                for(int b=0;b<(style==1?4:2);b++){
                    // Local, finite curls. Neighbouring lobes do not all
                    // orbit at one rate or reverse the parent stream.
                    float phase=R()*Tau,side=J();
                    float a=phase+side*2.9f*(1-Exp(-(.68f+seed)*t));
                    var o=radial*Cos(a)+Vector3.UnitY*Sin(a)+new Vector3(-radial.Z,0,radial.X)*side;
                    Puff(p+o*r*.77f,r*(.31f+.38f*R()),density*.76f,temp*(.5f+R()*.81f),R());
                }
            }
        }
        // Finer torn edges and tapering spurts.
        for(int i=0;i<44;i++){
            float a=R()*Tau,h=R()*.30f+.04f;
            float len=(.10f+.17f*R())*(kind==1?.68f:1);
            var head=new Vector3(len*Cos(a),h,len*Sin(a));
            for(int j=0;j<16;j++){
                float f=(j+.8f)/16;
                var p=head*f*(1-Exp(-t*9));
                p.Y-=.11f*t*t*f;
                float r=(.003f+.014f*(1-f))*(.6f+R()*.9f)*size+.004f*t;
                Puff(p+new Vector3(J(),J(),J())*r*.54f,r,.86f*(1-Curve((t-.24f)/.92f)),kind==1?fire*.72f:.05f,R());
            }
        }
        // Narrow streaks carry clumps of darker earth out of the core.
        if(style!=1)for(int i=0;i<35;i++){
            float angle=R()*Tau,h=.13f+.40f*R();
            float spread=.063f+.21f*R();
            var head=new Vector3(spread*Cos(angle),h,spread*Sin(angle)*.55f);
            float length=1-Exp(-t*7);
            for(int j=0;j<34;j++){
                float u=(j+R())/34;
                var p=head*length*u;
                p.Y-=.094f*t*t*u;
                float r=(.002f+.013f*(1-u))*size;
                p+=new Vector3(J(),J(),J())*.002f*size;
                Puff(p,r,1-Curve((t-.29f)/.76f),.14f,R());
            }
        }
        // Low rolling cloud where the blast meets the terrain.
        for(int i=0;i<45;i++){
            float a=Tau*R(),d=(.08f+.17f*R())*force;
            var p=new Vector3(d*Cos(a),R()*.047f*force+.026f*t,d*Sin(a)*.76f);
            Puff(p,(.025f+.043f*R())*size+.011f*t,.15f*smoke*Exp(-.8f*t),.36f*fire,R());
        }
    }
    static byte Byte(float f)=>(byte)(Sat(f)*255+.5f);
    void Render(int style,int frame,byte[] image,byte[] shadow,int cols){
        Array.Fill(lo,W);Array.Clear(hi);Array.Clear(shade);Array.Clear(sun);Array.Clear(next);
        Simulate(style,cols==2?new[]{5,11,18,31}[frame]:frame);
        float[] a=sun,b=next;
        var rgb=new Vector3[W];var alpha=new float[W];
        var warm=new Vector3(1,.84f,.61f);
        for(int j=0;j<W;j++){
            Array.Clear(rgb);Array.Clear(alpha);
            for(int k=1;k<D-1;k++){
                int offset=k*W;
                for(int i=1;i<W-1;i++){
                    int u=offset+i;
                    b[u]=Mix(Mix(a[u],a[u-1],.63f),Mix(a[u+W],a[u+W-1],.63f),.18f);
                }
                int row=j*D+k;
                float baseY=(.72f*W-j+(k-D*.5f)*view)/up;
                int sy=(int)(S*(.5f+((k-D*.5f)*view+baseY*.732f)/(W*1.6f)));
                int end=hi[row];
                for(int i=lo[row];i<=end;i++){
                    int u=row*W+i;
                    float d=fog[u];if(d==0)continue;
                    float flame=fuel[u]/d;fog[u]=0;fuel[u]=0;
                    d*=Sat((baseY+1)*.65f);
                    if(d<=0)continue;
                    float tau=Min(1.35f,d)*.163f;
                    int sx=(int)(S*(.5f+(i-W*.5f+baseY*.43f)/(W*1.6f)));
                    if((uint)sx<S&&(uint)sy<S)shade[sy*S+sx]+=tau*.012f;
                    float beam=Exp(-b[offset+i]-.4f*tau);
                    b[offset+i]+=tau*1.42f;
                    float density=1-Exp(-tau);
                    float height=Sat(baseY/(W*.42f));
                    float soft=.029f+.038f*height+.068f*Sat(t*.53f);
                    float direct=.97f*beam+.25f*Sqrt(beam);
                    var light=style==1?new Vector3(.036f,.033f,.032f)+warm*(soft*.6f+direct*.25f)
                        :new Vector3(soft+.055f,soft+.018f,soft)+warm*direct*(style==0?.93f:.84f);
                    float hot=Max(0,flame-.42f);
                    light+=new Vector3(hot*2.5f,hot*hot*2.1f,hot*hot*hot*1.45f);
                    rgb[i]=Vector3.Lerp(rgb[i],light,density);
                    alpha[i]+=(1-alpha[i])*density;
                }
            }
            (a,b)=(b,a);
            for(int i=0;i<W;i++){
                int ix=4*((frame/cols*W+j)*cols*W+frame%cols*W+i);
                float fade=Sat(Min(Min(i,W-1-i),Min(j,W-1-j))/18f);
                float opacity=alpha[i]*fade*(1-Curve((t-2.4f)/2.4f));
                if(opacity<.005f)continue;
                var color=rgb[i]/alpha[i];
                image[ix]=Byte(color.X);image[ix+1]=Byte(color.Y);image[ix+2]=Byte(color.Z);image[ix+3]=Byte(opacity);
            }
        }
        for(int i=0;i<S*S;i++){
            int ix=(frame/cols*S+i/S)*cols*S+frame%cols*S+i%S;
            shadow[ix]=Byte((1-Exp(-shade[i]*1.1f))*(1-Curve((t-2.4f)/2.4f)));
        }
    }
    // Measure the rendered cloud, including occlusion and fading. Centre
    // each scanline independently so leaning in the wind cannot hide a pinch.
    struct Profile {
        double mass,height,variance,xMoment,footMass,footMoment;
        public void AddRow(ReadOnlySpan<byte> row,int y){
            double m=0,x1=0,x2=0;
            for(int x=0;x<W;x++){
                double a=row[x*4+3];
                m+=a;x1+=a*x;x2+=a*x*x;
            }
            if(m==0)return;
            mass+=m;height+=m*y;xMoment+=x1;
            // Track the base separately in a fixed band around the .72 pivot.
            if(y>=333&&y<=393){footMass+=m;footMoment+=x1;}
            variance+=x2-x1*x1/m;
        }
        public double Width=>Math.Sqrt(variance/mass);
        public double X=>xMoment/mass;
        public double FootX=>footMoment/footMass;
        public double Y=>height/mass;
    }
    static void CheckMotion(int style,Profile[] frames){
        // After the initial impulse, before the soft tail loses opacity.
        double peak=0,contraction=0;
        double left=W,right=0,footLeft=W,footRight=0;
        for(int i=16;i<=48;i++){
            var f=frames[i];
            if(!(f.Width>0 && f.Y<frames[i-1].Y))
                throw new InvalidDataException($"Atlas {style} stopped rising at frame {i}");
            left=Math.Min(left,f.X);right=Math.Max(right,f.X);
            footLeft=Math.Min(footLeft,f.FootX);footRight=Math.Max(footRight,f.FootX);
            if(!(right-left<W*.02 && footRight-footLeft<W*.025 && Math.Abs(f.FootX-W*.5)<W*.04))
                throw new InvalidDataException($"Atlas {style} drifted away from its source at frame {i}");
            peak=Math.Max(peak,f.Width);
            contraction=Math.Max(contraction,1-f.Width/peak);
            if(contraction>.06)
                throw new InvalidDataException($"Atlas {style} pinched {contraction:P1} at frame {i}");
        }
        Console.WriteLine($"PASS {style} rising plume, maximum width loss {contraction:P1}, horizontal range {right-left:F1} texels, foot {footRight-footLeft:F1}");
    }
    // Check representative frames and shadows without overwriting the
    // shipped atlases. Mismatches include the exact row for diagnosis.
    static void Verify(int style,byte[] small,byte[] smallShadow){
        using var file=File.OpenRead($"assets/ember/vol{style}.dat");
        using var decoder=new BrotliStream(file,CompressionMode.Decompress);
        var profiles=new Profile[64];
        void Compare(byte[] sample,int width,int channels){
            var row=new byte[width*8*channels];
            int size=width*channels;
            int[] frames={5,11,18,31};
            for(int i=0;i<width*8;i++){
                decoder.ReadExactly(row);
                if(channels==4)for(int tile=0;tile<8;tile++)
                    profiles[i/W*8+tile].AddRow(row.AsSpan(tile*size,size),i%W);
                for(int k=0;k<frames.Length;k++){
                    int frame=frames[k];
                    if(i/width!=frame/8)continue;
                    int start=((k/2*width+i%width)*2+k%2)*size;
                    if(!sample.AsSpan(start,size).SequenceEqual(row.AsSpan((frame%8)*size,size)))
                        throw new InvalidDataException($"Atlas {style} frame {frame} row {i%width}, {channels} channels");
                }
            }
        }
        Compare(small,W,4);Compare(smallShadow,S,1);
        CheckMotion(style,profiles);
        if(decoder.ReadByte()!=-1)throw new InvalidDataException("Unexpected volume data");
        Console.WriteLine($"PASS {style} color, opacity and shadows");
    }
    static void Main(string[] args){
        Directory.CreateDirectory("assets/ember");
        Noise();
        bool verify=args.Length==1&&args[0]=="--verify";
        bool test=args.Length==0||verify;
        if(test)Directory.CreateDirectory("build/ember-cache");
        // Keep the large density fields bounded even if the thread pool
        // moves work between threads or the caller requests all variants.
        Plume[] workers={new(),new()};
        foreach(int style in test?new[]{0,1,2}:args.Select(int.Parse)){
            var watch=System.Diagnostics.Stopwatch.StartNew();
            int cols=test?2:8;
            var rgba=new byte[cols*cols*W*W*4];var sh=new byte[cols*cols*S*S];
            Parallel.For(0,workers.Length,worker=>{
                for(int f=worker;f<cols*cols;f+=workers.Length)
                    workers[worker].Render(style,f,rgba,sh,cols);
            });
            if(verify)Verify(style,rgba,sh);
            else if(test)File.WriteAllBytes($"build/ember-cache/{style}.raw",rgba);
            else{
                using var file=File.Create($"assets/ember/vol{style}.dat");
                using var encoder=new BrotliStream(file,CompressionLevel.Optimal);
                encoder.Write(rgba);encoder.Write(sh);
            }
            Console.WriteLine($"Volume {style} {watch.Elapsed.TotalSeconds:F1}s");
        }
    }
}
