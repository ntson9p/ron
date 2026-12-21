using Godot;
using static Farwater.Shape;
namespace Farwater;

internal static class Guard
{
    public static Shape Infantry(int team,bool simple)
    {
        Shape m=new();
        Color boots=C("33291f"), leather=C("654c30"), gun=C("222830"), oak=C("976532");
        Color cotton=C(team==0?"586454":"8e7049"),cloth=C(team==0?"295490":"a83422");
        Color paint=C(team==0?"327ddd":"e24928"),skin=C("c49060"), pack=C("766745");
        int n=simple?5:7;
        for(int k=-1;k<=1;k+=2)
        {
            float z=k*.107f;
            m.Joint=k;
            m.Tube(new(.06f,.423f,z),new(0,.824f,z),.102f,.126f,cotton,n);
            m.Joint=k*2;
            m.Tube(new(-.043f,.141f,z),new(.062f,.46f,z),.077f,.098f,cotton.Darkened(.16f),n);
            m.Tube(new(-.048f,.031f,z),new(-.034f,.204f,z),.102f,.079f,boots,n,.85f);
            m.Box(.061f,.075f,z,.228f,.124f,.166f,boots);
            if(!simple)m.Tube(new(.078f,.397f,z),new(.101f,.499f,z),.09f,.086f,pack,5);
        }
        m.Joint=0;
        m.Tube(new(0,.73f,0),new(.097f,1.339f,0),.161f,.193f,cotton,n,1.29f);
        m.Tube(new(.01f,.783f,0),new(.021f,.863f,0),.186f,.194f,boots,n,1.27f);
        m.Box(-.129f,1.099f,0,.234f,.401f,.353f,pack,.18f);
        m.Box(-.159f,1.252f,0,.195f,.15f,.386f,cloth,.15f);
        if(!simple)
        {
            for(int k=-1;k<=1;k+=2){
                m.Box(-.226f,1.081f,k*.113f,.043f,.342f,.05f,leather,.16f);
                m.Box(.228f,1.02f,k*.116f,.119f,.225f,.163f,pack,.126f);
                m.Box(.137f,.81f,k*.211f,.189f,.145f,.113f,leather);
            }
        }
        m.Joint=4;
        m.Tube(new(.163f,1.3f,0),new(.152f,1.567f,0),.124f,.154f,skin,n,.951f);
        m.Tube(new(.196f,1.504f,0),new(.19f,1.581f,0),.159f,.168f,gun,n,.96f);
        m.Tube(new(.158f,1.551f,0),new(.139f,1.672f,0),.211f,.18f,cloth,n+1,.946f);
        m.Tube(new(.139f,1.671f,0),new(.135f,1.756f,0),.18f,.079f,paint,n+1,.95f);
        if(!simple)
        {
            m.Tube(new(.141f,1.754f,0),new(.141f,1.763f,0),.078f,.052f,paint,n);
            m.Tube(new(.167f,1.532f,0),new(.167f,1.567f,0),.228f,.219f,cloth.Darkened(.32f),9,.98f);
            m.Box(.294f,1.461f,0,.036f,.054f,.219f,gun);
            m.Box(.306f,1.415f,0,.057f,.072f,.063f,skin);
            for(int k=-1;k<=1;k+=2)
            {
                m.Box(.314f,1.475f,k*.065f,.012f,.022f,.064f,C("7f9e9d"));
                m.Box(.184f,1.438f,k*.121f,.048f,.166f,.021f,leather,-.25f);
            }
        }
        m.Joint=3;
        for(int k=-1;k<=1;k+=2)
        {
            float z=k*.237f;
            Vector3 elbow=k==1?new(.192f,1.036f,.341f):new(.321f,.989f,-.161f);
            m.Tube(elbow,new(.097f,1.307f,z),.082f,.109f,cotton,n);
            m.Tube(elbow.Lerp(new(.097f,1.307f,z),.52f),new(.095f,1.303f,z),.105f,.111f,paint,5);
            var hand=new Vector3(k==1?.413f:.684f,1.242f,.157f);
            m.Tube(elbow,hand,.082f,.064f,cotton,5);
            if(!simple)m.Tube(hand-Vector3.Right*.062f,hand+Vector3.Right*.05f,.067f,.067f,skin,5);
        }
        m.Box(.34f,1.285f,.168f,.343f,.134f,.088f,oak,.054f);
        m.Box(.638f,1.31f,.168f,.471f,.102f,.093f,gun);
        m.Box(1.002f,1.327f,.168f,.37f,.051f,.065f,C("414344"));
        if(!simple){
            m.Box(.515f,1.219f,.172f,.085f,.17f,.07f,gun,.21f);
            m.Box(.521f,1.4f,.17f,.19f,.063f,.062f,gun);
        }
        return m;
    }
}
