using Godot;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;

internal static class Modern
{
    static readonly Color Rubber=C("242729"), Metal=C("9c9e91"), Carbon=C("3c4543"), Gold=C("edb959"),
        Glass=C("23415b"), Ivory=C("e4dfc9");
    static Color Paint(int team) => C(team==0?"197d9b":"b03624");
    static Color Cloth(int team) => C(team==0?"496360":"816347");
    static Color Signal(int team) => C(team==0?"37c8db":"ee6239");

    public static Shape Rifleman(int team)
    {
        Shape m=new();
        Color field=Cloth(team), webbing=C("605946"), accent=Paint(team);
        for(int k=-1;k<=1;k+=2)
        {
            m.Joint=k;
            m.Box(.055f,.103f,.115f*k,.32f,.182f,.188f,Rubber);
            m.Frustum(0,.16f,.115f*k,.11f,.118f,.54f,5,field.Darkened(.26f),.87f);
            m.Box(.09f,.388f,.115f*k,.092f,.127f,.156f,webbing);
        }
        m.Joint=0;
        m.Frustum(.01f,.648f,0,.207f,.248f,.58f,6,field,1.09f);
        m.Box(-.205f,1,0,.21f,.41f,.379f,webbing);
        m.Box(-.23f,1.14f,0,.196f,.15f,.397f,accent);
        m.Box(-.306f,.94f,0,.044f,.185f,.305f,field);
        m.Box(0,.795f,0,.424f,.111f,.5f,Rubber);
        m.Box(.208f,1,0,.118f,.306f,.44f,webbing);
        m.Frustum(.07f,1.22f,0,.142f,.18f,.32f,6,C("ae7953"));
        m.Box(.187f,1.423f,0,.167f,.119f,.357f,Rubber);
        m.Frustum(.048f,1.45f,0,.239f,.225f,.149f,8,accent);
        m.Frustum(.048f,1.59f,0,.226f,.12f,.08f,8,Signal(team));
        m.Joint=2;
        foreach(int s in new[]{1,-1})
        {
            float z=s*.281f;
            m.Beam(new(-.017f,1.166f,z),new(.11f,.93f,z),.168f,field);
            m.Box(.018f,1.149f,z,.253f,.137f,.176f,Signal(team));
            m.Beam(new(.11f,.946f,z),new(s==1?.363f:.61f,1.176f,.169f),.137f,field);
        }
        m.Box(.41f,1.202f,.185f,.748f,.127f,.101f,Rubber);
        m.Box(.942f,1.22f,.185f,.506f,.058f,.066f,Carbon);
        m.Box(.485f,1.306f,.185f,.196f,.093f,.082f,Rubber);
        m.Box(.514f,1.097f,.185f,.121f,.184f,.092f,Carbon,.24f);
        return m;
    }

    static void Wheel(Shape m, float x,float y,float z,float r,float h,Color c)
    {
        var cap=new Vector3(x,y,z+h);
        for(int i=0;i<10;i++)
        {
            float a=i*Tau/10,b=a+Tau/10;
            var u=new Vector3(Cos(a)*r,Sin(a)*r,0);
            var v=new Vector3(Cos(b)*r,Sin(b)*r,0);
            m.Tri(cap,cap+u,cap+v,c);
            m.Face(cap+u,cap+u-Vector3.Back*h,cap+v-Vector3.Back*h,cap+v,c.Darkened(.32f));
        }
    }
    static void Armour(Shape m,float x,float y,float w,float d,float h,float cut,float slope,Color paint)
    {
        Vector3 Corner(int i,float s) {
            float a=w*.5f-s, b=d*.5f-s;
            Vector2[] points=[new(a,b-cut),new(a-cut,b),new(cut-a,b),new(-a,b-cut),
                new(-a,cut-b),new(cut-a,-b),new(a-cut,-b),new(a,cut-b)];
            Vector2 p=points[i%8];
            return new(x+p.X,y+(s>0?h:0),p.Y);
        }
        for(int i=0;i<8;i++)
        {
            var a=Corner(i,0); var b=Corner(i+1,0);
            var c=Corner(i+1,slope); var d0=Corner(i,slope);
            m.Face(a,d0,c,b,paint); m.Tri(d0,new Vector3(x,y+h,0),c,paint);
        }
    }
    public static Shape ArmourUnit(int team, bool turret)
    {
        var m=new Shape();
        var desert=team==0?C("74837b"):C("ae9165");
        var stripe=Paint(team);
        if(turret)
        {
            m.Frustum(-.12f,-.04f,0,.69f,.69f,.18f,12,Rubber);
            Armour(m,-.16f,.066f,2.19f,1.87f,.464f,.31f,.224f,desert);
            m.Box(-1.2f,.331f,0,.275f,.32f,1.31f,Carbon);
            m.Box(-1.27f,.513f,0,.22f,.144f,1.245f,desert);
            m.Box(-1.318f,.304f,0,.078f,.113f,1.36f,stripe);
            m.Box(.807f,.316f,0,.484f,.375f,.48f,desert.Darkened(.12f));
            m.Box(1.927f,.372f,0,2.613f,.119f,.12f,Carbon);
            m.Box(1.303f,.372f,0,.772f,.183f,.185f,desert);
            m.Box(1.93f,.372f,0,.415f,.172f,.17f,desert);
            m.Box(3.106f,.372f,0,.338f,.161f,.158f,Carbon);
            m.Box(2.876f,.372f,0,.075f,.145f,.146f,Ivory);
            m.Box(-.067f,.541f,0,.363f,.043f,1.45f,stripe);
            m.Box(.196f,.563f,0,.09f,.03f,1.41f,Ivory);
            foreach(int s in new[]{-1,1})
            {
                m.Frustum(-.439f,.538f,s*.384f,.282f,.276f,.086f,10,Carbon);
                m.Frustum(-.439f,.619f,s*.384f,.25f,.24f,.076f,10,desert);
                m.Box(-.92f,.832f,s*.612f,.027f,.97f,.027f,Rubber);
                for(int n=0;n<3;n++)
                    m.Box(-.774f+n*.397f,.273f,s*.881f,.352f,.279f,.18f,n==1?stripe:desert);
            }
            m.Box(-.41f,.735f,.41f,.219f,.21f,.181f,Glass);
            m.Box(.002f,.839f,.41f,.93f,.074f,.068f,Rubber);
            m.Box(.296f,.659f,-.33f,.233f,.187f,.286f,Carbon);
            m.Box(.413f,.692f,-.33f,.027f,.086f,.235f,Glass);
        }
        else
        {
            Armour(m,0,.251f,4.07f,2.25f,.713f,.35f,.208f,desert);
            for(int k=-1;k<=1;k+=2)
            {
                m.Box(0,.436f,k*.993f,3.76f,.68f,.452f,Rubber);
                for(int j=0;j<7;j++)
                {
                    float x=(j-3)*.524f, y=Abs(j-3)==3?.402f:.297f;
                    Wheel(m,x,y,k*1.222f,.249f,k*.027f,desert.Darkened(.24f));
                    Wheel(m,x,y,k*1.254f,.095f,k*.018f,Metal);
                }
                m.Box(0,.863f,k*1.015f,3.932f,.154f,.503f,desert);
                for(int j=0;j<7;j++)
                    m.Box((j-3)*.531f,.719f,k*1.258f,.496f,.44f,.102f,j==4?stripe:desert);
                m.Box(1.865f,.857f,k*.958f,.191f,.17f,.23f,Ivory);
                m.Box(1.331f,.956f,k*.935f,.242f,.037f,.548f,stripe);
            }
            m.Box(-1.503f,.977f,0,.76f,.045f,1.356f,Rubber);
            for(int j=0;j<7;j++) m.Box(-1.804f+j*.105f,1.016f,0,.041f,.04f,1.313f,Metal);
            m.Box(1.517f,.972f,0,.31f,.056f,1.519f,desert);
            m.Box(1.356f,.986f,0,.29f,.044f,1.775f,stripe);
        }
        return m;
    }
    // Profiles of revolution along X. Independent sections let the nose,
    // glass, nacelles and exhaust rings have different curvature and tint.
    static void Span(Shape m,Vector3 a,Vector3 b,float r,float s,float depth,Color color)
    {
        m.Tube(a,b,r,s,color,14,depth);
    }
    public static Shape Falcon(int team)
    {
        Shape m=new();
          Color sky=C(team==0?"828d94":"928b80"), trim=team==0?C("2e435a"):C("6e3b2f"), top=sky.Lightened(.12f);
        void F(float a,float b,float r,float s,Color color,float up=0,float depth=.83f)=>
            Span(m,new(a,up,0),new(b,up,0),r,s,depth,color);
        F(-2.46f,-1.26f,.269f,.544f,Carbon);
        F(-1.26f,.67f,.544f,.448f,sky);
        F(.67f,1.98f,.448f,.343f,top);
        F(1.98f,2.56f,.343f,.254f,sky);
        F(2.56f,3.45f,.254f,.007f,C("64717c"));
        F(.019f,.983f,.03f,.322f,Glass,.32f,1.2f);
        F(.983f,1.117f,.326f,.325f,Carbon,.32f,1.2f);
        F(1.117f,1.35f,.317f,.306f,Glass,.32f,1.2f);
        F(1.35f,1.793f,.306f,.04f,C("537783"),.32f,1.2f);
        m.Beam(new(.61f,.527f,.14f),new(1.279f,.614f,.09f),.048f,C("fbe4ad"));
        foreach(int k in new[]{-1,1})
        {
            Vector3 V(float x,float y,float z)=>new(x,y,z*k);
            void Wing(float z,float end,float left,float right,float rear,float tip,float y,Color c)
            {
                var a=V(left,y,z);var b=V(rear,y,end);var e=V(tip,y,end);var d=V(right,y,z);
                if(k==1) m.Face(a,b,e,d,c); else m.Face(d,e,b,a,c);
            }
            Wing(.33f,2.39f,-1.67f,1.87f,-1.967f,-.67f,.068f,sky);
            Wing(2.39f,2.51f,-1.967f,-.67f,-1.99f,-.816f,.068f,Ivory);
            Wing(2.51f,2.93f,-1.99f,-.816f,-2.04f,-1.333f,.068f,trim);
            Wing(.726f,2.19f,-1.667f,-1.37f,-1.91f,-1.61f,.08f,C("798890"));
            Wing(.67f,1.88f,-3.1f,-1.76f,-3.237f,-2.65f,.093f,sky);
            Wing(1.6f,1.88f,-3.19f,-2.464f,-3.237f,-2.65f,.102f,trim);
            Wing(.97f,1.095f,-1.446f,.82f,-1.446f,.69f,.087f,top);
            Wing(1.17f,1.36f,-1.587f,.785f,-1.633f,.533f,.085f,trim);
            Wing(1.36f,1.437f,-1.633f,.533f,-1.66f,.405f,.085f,Ivory);
            m.Beam(V(1.23f,.072f,.83f),V(-1.29f,.072f,2.87f),.049f,top);
            m.Beam(V(-1.53f,.092f,1.29f),V(-1.73f,.092f,2.46f),.046f,Carbon);
            m.Beam(V(-1.911f,.096f,2.63f),V(-1.053f,.096f,2.63f),.058f,trim);
            void Engine(float a,float b,float r,float s,Color c) => Span(m,V(a,0,.621f),V(b,0,.621f),r,s,.936f,c);
            Engine(-2.668f,-2.303f,.222f,.312f,Carbon);
            Engine(-2.303f,-2.188f,.312f,.32f,Metal);
            Engine(-2.188f,-1.764f,.32f,.343f,Carbon);
            Engine(-1.764f,.53f,.343f,.292f,sky);
            Engine(.53f,.753f,.292f,.279f,trim);
            Engine(.753f,.764f,.279f,0,Rubber);
            var a=V(-2.746f,.12f,.658f);
            var b=V(-3.136f,1.248f,1.054f);
            var c=V(-2.635f,1.248f,1.054f);
            var d=V(-1.05f,.14f,.658f);
            m.Face(a,b,c,d,trim);
            m.Beam(b,c,.075f,Ivory);
            m.Beam(a.Lerp(b,.615f),d.Lerp(c,.615f),.074f,Signal(team));
            m.Beam(V(-2.1f,.075f,2.92f),V(-.956f,.075f,2.92f),.093f,Carbon);
            m.Beam(V(-1.44f,-.047f,1.783f),V(.03f,-.047f,1.783f),.146f,Ivory);
        }
        return m;
    }
}
