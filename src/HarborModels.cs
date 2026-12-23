using Godot;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;

// Local X points towards the nose. Vehicle components share pivots with
// their animations, firing sockets and projected silhouettes.
internal static class HarborModels
{
    static readonly Color Olive=C("737145"), Dark=C("484932"), Sand=C("9d9465"), Tyre=C("25251f"),
        Glass=C("2e393a"), Silver=C("aea899"), Rail=C("565449"), Sky=C("a9c7d6"), White=C("e6dfca");

    public static Shape Launcher(bool rockets)
    {
        var m=new Shape();
        var paint=rockets?Olive:C("52768a");
        m.Box(0,.69f,0,5.51f,.37f,1.88f,Dark);
        m.Box(-.82f,.99f,0,3.8f,.207f,2.03f,paint);
        m.Box(1.46f,1.403f,0,1.56f,.96f,1.975f,paint);
        m.Box(1.48f,1.812f,0,1.24f,.587f,1.934f,Glass);
        m.Box(1.5f,2.118f,0,1.412f,.109f,2.059f,paint);
        m.Box(2.16f,1.243f,0,1.229f,.611f,1.757f,paint);
        m.Box(2.779f,1.234f,0,.072f,.484f,1.278f,Tyre);
        m.Box(2.813f,.868f,0,.147f,.207f,2.085f,Rail);
        for(int j=-3;j<=3;j++)m.Box(2.832f,1.24f,j*.16f,.037f,.39f,.038f,Olive);
        for(int k=-1;k<=1;k+=2)
        {
            m.Box(2.107f,1.798f,.957f*k,.066f,.64f,.083f,paint);
            m.Box(2.788f,1.21f,.768f*k,.069f,.185f,.213f,White);
            m.Box(1.509f,1.59f,k,.177f,.061f,.048f,Silver);
            m.Box(1.836f,1.462f,1.145f*k,.159f,.683f,.07f,Dark);
            m.Box(1.85f,1.799f,1.148f*k,.17f,.158f,.099f,Silver);
            foreach(float x in new[]{-2.086f,-1.021f,1.899f})
            {
                void Disk(float z,float r,float l,Color c)=>m.Tube(new(x,.516f,k*z),new(x,.516f,k*(z+l)),r,r,c,12);
                Disk(.758f,.509f,.378f,Tyre);Disk(1.135f,.317f,.038f,Olive);Disk(1.171f,.165f,.04f,Rail);
                m.Box(x,1.072f,.974f*k,1.068f,.082f,.502f,paint);
            }
        }
        if(rockets){
            m.Frustum(-.876f,1.041f,0,.81f,.732f,.437f,12,Dark);
            for(int k=-1;k<=1;k+=2)m.Beam(new(-1.394f,1.104f,k*.596f),new(-.951f,2.031f,k*.596f),.148f,Silver);
        }else{
            m.Box(-1.016f,1.812f,0,3.396f,1.479f,1.964f,paint);
            for(int i=-3;i<=3;i++)m.Box(-1+i*.466f,1.856f,0,.048f,1.49f,2.008f,C("405665"));
            m.Box(-1.21f,1.915f,1.02f,.543f,.335f,.023f,Sky);
        }
        return m;
    }

    public static Shape Rack()
    {
        var m=new Shape();
        m.Box(0,0,0,3.381f,1.04f,1.882f,Dark);
        for(int i=-2;i<=2;i++)
        for(int j=-1;j<=1;j++){
            m.Box(0,j*.357f,i*.374f,3.426f,.322f,.342f,Olive);
            m.Tube(new(1.716f,j*.357f,i*.374f),new(1.763f,j*.357f,i*.374f),.148f,.122f,Tyre,8);
            m.Box(-1.728f,j*.357f,i*.374f,.055f,.27f,.296f,C("804029"));
        }
        for(int k=-1;k<=1;k+=2)m.Box(k*1.14f,0,0,.148f,1.154f,1.968f,Rail);
        return m;
    }

    public static Shape Gunship()
    {
        var m=new Shape();
        var body=C("434739");
        void Hull(float x,float x2,float r,float d,Color c,float y=0,float t=0)=>
            m.Tube(new(x,y,0),new(x2,t,0),r,d,c,12,.792f);
        Hull(-2,-.794f,.188f,.603f,body,.19f);
        Hull(-.795f,.626f,.62f,.559f,body);
        Hull(.62f,1.561f,.552f,.45f,Glass,0,-.142f);
        Hull(1.54f,2.02f,.448f,.228f,body,-.143f,-.256f);
        Hull(1.99f,2.25f,.242f,.046f,Glass,-.257f,-.343f);
        Hull(-4.47f,-1.82f,.09f,.234f,body,.64f,.19f);
        m.Beam(new(-4.396f,.611f,0),new(-4.893f,1.481f,0),.251f,Dark,.079f);
        m.Box(-3.815f,.534f,0,.343f,.094f,1.74f,body);
        m.Tube(new(-.257f,.468f,0),new(-.257f,1.041f,0),.119f,.051f,Tyre,9);
        m.Frustum(-.257f,.976f,0,.28f,.104f,.175f,8,Rail);
        m.Tube(new(1.554f,-.56f,0),new(2.46f,-.592f,0),.095f,.042f,Tyre);
        for(int k=-1;k<=1;k+=2){
            m.Tube(new(-1.54f,.374f,k*.324f),new(.368f,.434f,k*.332f),.199f,.256f,Dark,9);
            m.Tube(new(.339f,.438f,k*.331f),new(.405f,.438f,k*.331f),.193f,.188f,Tyre,9);
            m.Box(.018f,-.04f,k*.974f,.717f,.093f,1.268f,body);
            m.Tube(new(-.478f,-.198f,k*1.36f),new(.629f,-.198f,k*1.36f),.156f,.134f,Olive,8);
            m.Beam(new(.913f,.429f,k*.178f),new(1.155f,-.212f,k*.395f),.052f,body);
            m.Beam(new(.574f,-.284f,k*.328f),new(.425f,-.774f,k*.661f),.055f,Rail);
            m.Tube(new(.425f,-.789f,k*.596f),new(.425f,-.789f,k*.726f),.169f,.17f,Tyre,7);
        }
        return m;
    }

    public static Shape Blades()
    {
        var m=new Shape();
        for(int k=-1;k<=1;k+=2){
            m.Box(1.645f*k,0,0,3.29f,.034f,.119f,Tyre);
            m.Box(3.139f*k,0,0,.246f,.039f,.12f,Silver);
            m.Box(0,0,k*1.636f,.142f,.034f,3.28f,Tyre);
            m.Box(0,0,k*3.139f,.143f,.039f,.246f,Silver);
        }
        return m;
    }

    public static Shape Cutter()
    {
        var m=new Shape();
        var hull=C("424a53");
        Vector3[] deck=[new(-2.82f,.643f,-.901f),new(.711f,.643f,-.94f),new(2.214f,.68f,-.693f),
            new(3.136f,.763f,0),new(2.216f,.68f,.693f),new(.711f,.643f,.94f),new(-2.82f,.643f,.901f)];
        for(int i=0;i<deck.Length;i++){
            var a=deck[i];var b=deck[(i+1)%deck.Length];
            m.Tri(b,a,new(0,.647f,0),C("878983"));
            m.Face(a,b,new Vector3(b.X*.91f,0,b.Z*.74f),new Vector3(a.X*.91f,0,a.Z*.74f),hull);
            m.Beam(a,b,.052f,White);
            m.Beam(a,a+Vector3.Up*.243f,.027f,Silver);
            m.Beam(a+Vector3.Up*.243f,b+Vector3.Up*.243f,.023f,Silver);
        }
        m.Box(-.371f,.838f,0,2.546f,.526f,1.25f,C("828784"));
        m.Box(-.187f,1.241f,0,1.714f,.382f,1.129f,Glass);
        m.Box(-.221f,1.452f,0,1.894f,.102f,1.277f,Silver);
        m.Box(-.749f,1.945f,0,.057f,1.075f,.077f,Silver);
        m.Box(-.741f,2.151f,0,.084f,.053f,.828f,White);
        for(int j=-1;j<=1;j++)m.Box(-.174f+j*.454f,1.214f,0,.043f,.392f,1.168f,Silver);
        m.Frustum(1.558f,.675f,0,.447f,.275f,.32f,10,hull);
        m.Box(2.017f,.979f,0,.893f,.086f,.098f,Tyre);
        return m;
    }

    public static Shape Cavalry()
    {
        var m=new Shape();
        var hide=C("815333");var mane=C("37291b");
        m.Tube(new(-.642f,1.183f,0),new(.573f,1.163f,0),.397f,.388f,hide,10,.79f);
        m.Rock(new(-.543f,1.214f,0),new(.435f,.429f,.346f),hide,9);
        m.Tube(new(.538f,1.232f,0),new(.888f,1.998f,0),.33f,.157f,hide,9,.75f);
        m.Tube(new(.845f,1.982f,0),new(1.348f,1.659f,0),.197f,.121f,hide,9,.7f);
        m.Tube(new(.759f,1.927f,0),new(.22f,1.5f,0),.127f,.077f,mane);
        m.Tube(new(-.81f,1.366f,0),new(-1.219f,.495f,0),.073f,.119f,mane);
        m.Box(-.074f,1.494f,0,.721f,.195f,.732f,Dark);
        for(int k=-1;k<=1;k+=2){
            m.Tube(new(.83f,2.04f,k*.086f),new(.799f,2.292f,k*.157f),.067f,.01f,mane);
            m.Beam(new(1.252f,1.66f,k*.108f),new(.31f,1.864f,k*.162f),.034f,mane);
            m.Tube(new(-.018f,1.579f,k*.17f),new(.21f,1.338f,k*.401f),.143f,.097f,Dark);
            m.Tube(new(.21f,1.338f,k*.401f),new(.044f,.867f,k*.379f),.105f,.079f,Tyre);
            for(int s=-1;s<=1;s+=2){
                m.Joint=k*s*(s>0?2:1);
                Vector3 knee=new(s*.67f,.621f,k*.202f),hoof=new(s*.58f+k*.119f,.128f,k*.217f);
                m.Tube(new(s*.569f,1.211f,k*.212f),knee,.168f,.089f,hide);
                m.Tube(knee,hoof,.081f,.064f,hide);
                m.Tube(hoof,hoof+new Vector3(.031f,-.124f,0),.07f,.113f,mane);
            }
            m.Joint=0;
            m.Tube(new(.018f,2.141f,k*.189f),new(.341f,1.915f,k*.148f),.111f,.07f,Dark);
        }
        m.Tube(new(-.017f,1.505f,0),new(.04f,2.193f,0),.196f,.246f,Dark,9);
        m.Box(-.177f,1.947f,0,.241f,.418f,.399f,C("785833"));
        m.Frustum(.083f,2.2f,0,.146f,.14f,.194f,8,C("ae7746"));
        m.Frustum(.063f,2.366f,0,.213f,.115f,.144f,9,Olive);
        m.Beam(new(-.285f,1.884f,.2f),new(.947f,2.173f,.179f),.068f,Tyre);
        return m;
    }
}
