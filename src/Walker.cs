using Godot;
using static System.MathF;
using static Farwater.Shape;

namespace Farwater;

// Local +X points downrange. Each part has its own pivot for the articulated rig.
internal sealed class Walker
{
    public enum Part { Body, Cannon, Thigh, Shin, Boot, Pelvis }
    readonly Shape s=new();
    readonly bool heavy,detail;
    static readonly Color dark=C("252a2c"), tire=C("191e21"), steel=C("858882"), trim=C("c3bdb0"),
        graphite=C("414949"), joint=C("353a39"), gold=C("af7944"), chrome=C("a9afab");
    static readonly Color team=C("0c00fc"), glass=C("0900f9"), lamp=C("0b00fb");
    readonly Color shell;
    Walker(bool heavy,bool detail)
    {
        this.heavy=heavy;this.detail=detail;
        shell=heavy?C("858376"):C("778078");
    }
    void Paint(Color c)
    {
        s.Joint=c==team?1:c==glass?2:c==lamp?3:c==chrome?4:0;
    }
    // Two bevel rings and cut corners catch the sun on the armour silhouette.
    void Plate(float x,float y,float z,float w,float h,float d,Color c,float cut=.06f,float lean=0,float taper=0)
    {
        Paint(c);
        if(cut<.009f || !detail && cut<.088f){s.Box(x,y,z,w,h,d,c);return;}
        float a=Min(cut,.411f*Min(w,d)),b=Min(h*.245f,a*.424f);
        var loop=new Vector3[32];
        for(int j=0;j<4;j++)
        {
            if(!detail && (j==1 || j==2))continue;
            float bevel=detail && (j==0||j==3)?b:0;
            float u=j switch{0=>0,1=>b,2=>h-b,_=>h};
            float width=w*.5f-bevel-taper*u/h, depth=d*.5f-bevel;
            var p=new Vector3(x+lean*(u/h-.5f),y+u-h*.5f,z);
            float r=Min(a-bevel*.71f,Min(width,depth)*.91f);
            int k=j*8;
            loop[k]=p+new Vector3(-width+r,0,-depth);
            loop[k+1]=p+new Vector3(width-r,0,-depth);
            loop[k+2]=p+new Vector3(width,0,-depth+r);
            loop[k+3]=p+new Vector3(width,0,depth-r);
            loop[k+4]=p+new Vector3(width-r,0,depth);
            loop[k+5]=p+new Vector3(-width+r,0,depth);
            loop[k+6]=p+new Vector3(-width,0,depth-r);
            loop[k+7]=p+new Vector3(-width,0,-depth+r);
        }
        for(int i=0;i<8;i++)
        {
            int j=(i+1)%8;
            int stride=detail?8:24;
            for(int k=0;k<24;k+=stride)s.Face(loop[k+i],loop[k+i+stride],loop[k+j+stride],loop[k+j],c);
            if(i>0 && i<7)
            {
                s.Tri(loop[0],loop[i],loop[j],c);
                s.Tri(loop[24],loop[j+24],loop[i+24],c);
            }
        }
    }
    void Rod(Vector3 a,Vector3 b,float r,Color c,float end=0,int count=10)
    {
        Paint(c);s.Tube(a,b,r,end==0?r:end,c,detail?count:6);
    }
    void Pin(float x,float y,float half,float r)
    {
        Rod(new(x,y,-half),new(x,y,half),r,tire);
        if(!detail)return;
        foreach(int k in new[]{-1,1})
        {
            Rod(new(x,y,k*half),new(x,y,k*(half+.047f)),r*.795f,steel);
            Rod(new(x,y,k*(half+.045f)),new(x,y,k*(half+.069f)),r*.548f,joint);
            Rod(new(x,y,k*(half+.071f)),new(x,y,k*(half+.099f)),r*.28f,gold,0,6);
        }
    }
    void Torso()
    {
        Plate(-.115f,.753f,0,1.785f,1.157f,1.839f,graphite,.29f,.115f);
        Plate(.27f,.521f,0,1.445f,.51f,1.641f,shell,.149f,.218f);
        Plate(-.283f,1.251f,0,1.692f,.636f,1.846f,shell,.203f,-.233f);
        Plate(-.105f,1.616f,0,1.137f,.148f,1.239f,dark);
        // Armoured optical head, narrow recessed visor and rangefinder.
        Plate(.708f,1.319f,0,1.134f,.686f,1.179f,dark,.257f,-.217f);
        Plate(.836f,1.631f,0,1.121f,.284f,1.18f,shell,.19f,-.257f,.139f);
        Plate(1.275f,1.393f,0,.164f,.217f,.811f,glass,.04f,-.119f);
        Plate(1.353f,1.392f,0,.081f,.061f,.54f,lamp,.012f);
        Plate(1.168f,1.127f,0,.46f,.271f,.666f,graphite,.072f,.078f);
        Plate(1.048f,.746f,0,.451f,.426f,1.474f,shell,.091f,-.176f);
        Plate(1.275f,.74f,0,.067f,.167f,.53f,dark,.016f);
        for(int k=-1;k<=1;k+=2)
        {
            float off=heavy?1.397f:1.206f;
            Plate(-.82f,.814f,k*.811f,.72f,1.312f,.71f,graphite,.09f);
            Rod(new(-1.225f,.518f,k*.778f),new(-1.225f,1.58f,k*.778f),.167f,steel);
            Rod(new(-1.225f,1.509f,k*.778f),new(-1.225f,1.713f,k*.778f),.178f,dark);
            Plate(-.107f,.873f,k*off,.842f,1.154f,.578f,dark,.16f);
            Plate(-.07f,1.376f,k*off,heavy?1.636f:1.098f,.557f,heavy?1.119f:.802f,team,.154f,-.189f);
            Plate(-.364f,1.703f,k*off,1.037f,.167f,heavy?.954f:.673f,shell,.082f);
            Plate(.416f,1.414f,k*.615f,.728f,.622f,.301f,team,.074f,-.219f);
            Plate(.779f,.291f,k*.629f,.266f,.303f,.31f,dark,.044f);
            if(heavy && k==1)
            {
                Plate(-.442f,1.945f,k*1.326f,1.519f,.677f,.95f,graphite,.173f,-.123f);
                Plate(-.382f,2.281f,k*1.326f,1.181f,.136f,.891f,shell,.116f,-.127f);
                if(detail)
                {
                    for(int j=0;j<3;j++)
                    {
                        Plate(-.842f+j*.414f,1.961f,1.799f,.305f,.446f,.068f,steel,.027f,-.06f);
                        for(int v=0;v<3;v++)Plate(-.862f+j*.414f,1.849f+.106f*v,1.839f,.246f,.041f,.024f,dark,0);
                    }
                    Plate(-.421f,2.356f,1.323f,.571f,.034f,.522f,dark,.022f);
                    for(int i=0;i<7;i++)Plate(-.656f+i*.078f,2.381f,1.323f,.039f,.031f,.471f,steel,0);
                    for(int i=0;i<2;i++)Plate(.055f,2.353f,1.128f+i*.366f,.151f,.028f,.194f,gold,.01f);
                }
                Plate(.342f,1.948f,k*1.326f,.141f,.584f,.859f,tire,.043f);
                if(detail)for(int i=0;i<3;i++)for(int v=0;v<2;v++)
                {
                    float z=k*1.326f+(i-1)*.258f,y=1.808f+.262f*v;
                    Rod(new(.399f,y,z),new(.445f,y,z),.113f,steel);
                    Rod(new(.438f,y,z),new(.459f,y,z),.085f,tire);
                    Rod(new(.456f,y,z),new(.47f,y,z),.052f,gold);
                }
            }
            else if(heavy)
            {
                Rod(new(-.281f,1.73f,-1.332f),new(-.281f,1.956f,-1.332f),.348f,dark,.324f,14);
                Plate(-.118f,2.029f,-1.332f,1.058f,.318f,.735f,shell,.096f,-.128f);
                Plate(.42f,2.03f,-1.332f,.093f,.248f,.536f,glass,.036f);
                Plate(.473f,2.071f,-1.348f,.062f,.069f,.355f,lamp,0);
                if(detail)
                {
                    for(int i=0;i<2;i++)
                    {
                        float z=-1.201f-i*.283f;
                        Rod(new(-.59f,2.149f,z),new(-.691f,2.751f+i*.195f,z),.031f,graphite,.012f,6);
                    }
                }
            }
            if(!detail)continue;
            for(int i=0;i<9;i++)
            {
                Plate(-.891f+i*.107f,1.704f,k*.417f,.058f,.045f,.351f,steel,0);
                Plate(-1.204f,.417f+i*.096f,k*.384f,.128f,.036f,.544f,dark,0);
            }
            for(int i=0;i<6;i++)Plate(1.411f,1.128f,(i-2.5f)*.084f,.016f,.164f,.044f,tire,0);
            for(int i=0;i<3;i++)Plate(-.51f+i*.129f,1.36f,k*(off+(heavy?.562f:.402f)),.063f,.279f,.021f,trim,0);
            Plate(.673f,1.314f,k*off,.214f,.146f,.409f,steel,.036f);
            Plate(.791f,1.31f,k*off,.047f,.078f,.22f,lamp,0);
            Rod(new(-.874f,1.55f,k*.527f),new(-1.002f,2.69f+k*.219f,k*.527f),.018f,steel,.009f,5);
            for(int j=0;j<3;j++)Rod(new(.633f,.441f,k*(.71f+.072f*j)),new(.153f,.145f,k*(.739f+.072f*j)),.033f,chrome,0,6);
        }
        if(detail)
        {
            Plate(.783f,1.786f,0,.489f,.04f,.309f,graphite,.024f);
            for(int i=0;i<5;i++)Plate(.617f+.081f*i,1.818f,0,.043f,.037f,.289f,steel,0);
            for(int i=0;i<2;i++)
            {
                float z=(i*2-1)*.452f;
                Rod(new(1.131f,.813f,z),new(1.289f,.813f,z),.089f,tire);
                Rod(new(1.286f,.813f,z),new(1.303f,.813f,z),.057f,lamp);
            }
        }
    }
    void Weapons()
    {
        for(int k=-1;k<=1;k+=2)
        {
            float z=k*(heavy?1.474f:1.261f);
            Plate(.632f,.61f,z,1.921f,.696f,.743f,graphite,.18f,.184f,.107f);
            Plate(.545f,.94f,z,1.413f,.263f,.824f,shell,.111f,.083f,.104f);
            Plate(.884f,.625f,z+k*.359f,.927f,.328f,.127f,team,.044f);
            if(!heavy && k<0)
            {
                Plate(1.28f,.571f,z,.79f,.792f,.736f,team,.136f,.123f);
                Plate(1.675f,.582f,z,.126f,.527f,.45f,dark);
                continue;
            }
            void Barrel(float a,float b,float radius,Color color)=>Rod(new(a,.61f,z),new(b,.61f,z),radius,color);
            Barrel(1.434f,1.796f,.329f,dark);
            Barrel(1.723f,2.249f,.249f,steel);
            Barrel(2.201f,3.061f,.146f,chrome);
            Barrel(2.801f,3.218f,.217f,dark);
            Barrel(3.185f,3.262f,.174f,steel);
            Barrel(3.236f,3.268f,.125f,tire);
            if(!detail)continue;
            for(int j=0;j<5;j++)
            {
                var a=new Vector3(.49f+.109f*j,.511f,z+k*.438f);
                Rod(a,a+new Vector3(.121f,.209f,0),.033f,j==0?gold:steel,0,5);
            }
            for(int j=0;j<3;j++)
            {
                float x=.047f+.087f*j;
                Rod(new(x,.447f,z+k*.424f),new(x,.697f,z+k*.443f),.027f,chrome,0,6);
            }
            Plate(1.239f,.941f,z,.335f,.069f,.181f,glass,.026f);
            for(int i=0;i<6;i++)Barrel(1.844f+.101f*i,1.91f+.101f*i,.263f,graphite);
            for(int j=-1;j<=1;j+=2)Rod(new(1.348f,.723f,z+j*.271f),new(2.266f,.723f,z+j*.271f),.049f,chrome);
            for(int i=0;i<6;i++)Plate(.617f+i*.102f,1.076f,z,.041f,.016f,.423f,dark,0);
        }
    }
    void Legs(Part part)
    {
        if(part==Part.Pelvis)
        {
            Plate(0,0,0,1.273f,.638f,1.709f,graphite,.153f);
            Rod(new(0,.14f,0),new(0,.516f,0),.573f,steel,0,14);
            Plate(.58f,.018f,0,.366f,.648f,.914f,shell,.114f,.127f);
            return;
        }
        if(part==Part.Boot)
        {
            Plate(.127f,.093f,0,1.491f,.186f,.864f,tire,.091f);
            Plate(.194f,.258f,0,1.232f,.187f,.844f,shell,.096f,-.117f);
            Plate(-.105f,.395f,0,.614f,.342f,.763f,graphite,.123f);
            if(detail)for(int i=-1;i<=1;i++)Plate(.729f,.233f,i*.298f,.429f,.229f,.246f,steel,.061f,-.134f);
            if(detail)for(int i=0;i<7;i++)Plate(-.478f+i*.188f,.072f,0,.104f,.137f,.902f,graphite,.029f);
            return;
        }
        // Both leg links run down local Y, one metre between pin centers.
        bool shin=part==Part.Shin;
        Pin(0,0,shin?.393f:.354f,shin?.29f:.26f);
        Plate(-.035f,-.517f,0,.523f,.806f,.493f,dark,.116f);
        Plate(.178f,-.489f,0,.487f,.725f,shin?.754f:.612f,shell,.082f,.112f);
        Plate(.226f,-.286f,0,.51f,.132f,shin?.77f:.659f,team,.035f);
        if(shin)Plate(.317f,.001f,0,.344f,.379f,.63f,team,.086f);
        if(!detail)return;
        for(int k=-1;k<=1;k+=2)
        {
            float z=k*.263f;
            Rod(new(-.21f,-.168f,z),new(-.36f,-.686f,z),.087f,steel);
            Rod(new(-.326f,-.571f,z),new(-.187f,-.949f,z),.052f,chrome);
            for(int i=0;i<3;i++)Plate(.157f,-.51f-i*.073f,k*(shin?.388f:.315f),.237f,.04f,.021f,graphite,0);
        }
    }
    public static Mesh Model(Part part,bool heavy,bool detail,ShaderMaterial mat)
    {
        var m=new Walker(heavy,detail);
        if(part==Part.Body)m.Torso();
        else if(part==Part.Cannon)m.Weapons();
        else m.Legs(part);
        return m.s.Mesh(mat);
    }
}
