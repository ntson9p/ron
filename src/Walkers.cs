using Godot;
using System;
using static System.MathF;
using Part=Farwater.Walker.Part;
namespace Farwater;

internal partial class Battle
{
    readonly Batch[,] rigs=new Batch[2,6];
    Batch walkerShadows;
    static float RigScale(Fighter u)=>u.Kind==1?1.06f:.543f;
    float HitHeight(Fighter u)=>u.Kind==2?0:aurelia?3.35f*RigScale(u):1;
    void MakeWalkers()
    {
        var paint=Mat("meridian/armor");
        for(int kind=0;kind<2;kind++)
        foreach(Part part in Enum.GetValues<Part>())
        {
            int count=units.FindAll(u=>u.Kind==kind).Count;
            var group=rigs[kind,(int)part]=new(this,Walker.Model(part,kind==1,true,paint),count*2,"Rig"+kind+part);
            Variant(group,Walker.Model(part,kind==1,false,paint));
        }
        var shade=Mat("meridian/walker_shadow");
        shade.SetShaderParameter("levels",levels);
        shade.RenderPriority=-6;
        var quad=Card(shade,true);quad.SubdivideWidth=6;quad.SubdivideDepth=6;
        walkerShadows=new(this,quad,units.Count,"WalkerShadows");
    }
    static Vector3 Muzzle(Fighter a)=>a.Pos+Yaw(a.Turret)*new Vector3(3.26f-.26f*a.Kick,3.49f,a.Kind==1?1.474f:1.261f)*RigScale(a);
    void Walk(Fighter a,Vector3 pos,Basis legs,float alpha)
    {
        if(!a.Alive && a.Death>6)return;
        float size=RigScale(a);
        float phase=Mathf.Lerp(a.LastPhase,a.Phase+(a.Phase<a.LastPhase?1:0),alpha);
        float walk=a.Alive?a.Travel:0;
        float collapse=a.Alive?0:Mathf.SmoothStep(.02f,1.14f,a.Death);
        float sway=Sin(phase*Tau)*walk;
        float bounce=(.034f*Sin(3.4f*time+a.Id)+.094f*Cos(phase*2*Tau)*walk);
        Vector3 pelvis=pos+(legs.Z*(sway*.087f)+Vector3.Up*(2.488f+bounce-1.638f*collapse))*size;
        var custom=new Color(a.Team,Clamp01(collapse*1.8f),a.Id%7,0);
        void PutLink(Part part,Basis basis,Vector3 center,float len=1)
        {
            basis.X*=size;basis.Y*=size*len;basis.Z*=size;
            var paint=custom;paint.A=(int)part;
            rigs[a.Kind,(int)part].Add(new(basis,center),White(),paint);
        }
        PutLink(Part.Pelvis,legs,pelvis);
        for(int k=-1;k<=1;k+=2)
        {
            // One half-cycle is planted. During swing lift the sole and move
            // it back into position. Endpoints follow the actual terrain.
            float cycle=(phase+(k>0?.5f:0))%1;
            float q=cycle*2;
            float step=q<1?.78f-1.56f*q:1.56f*Mathf.SmoothStep(1,2,q)-.78f;
            float lift=q<1?0:.446f*Sin(PI*(q-1))*walk;
            var boot=pos+legs*new Vector3(walk*step-.112f+k*(1-walk)*.194f,0,k*.774f)*size;
            var p=Xz(boot);var v=Xz(legs.X)*(.46f*size);
            boot.Y=Ground(p).Y+size*(.026f+lift);
            float slope=Mathf.Clamp(Atan2(Ground(p+v).Y-Ground(p-v).Y,.92f*size),-.39f,.39f);
            var sole=legs*new Basis(Vector3.Back,slope-.25f*lift);
            var ankle=boot+sole*new Vector3(-.094f,.406f,0)*size;
            var hip=pelvis+legs.Z*(k*.625f*size);
            var chord=ankle-hip;
            float extent=chord.Length();
            float offset=Sqrt(Max(.018f,1.301f*1.301f*size*size-.25f*extent*extent));
            var knee=(hip+ankle)*.5f+legs.Z.Cross(chord).Normalized()*offset;
            void Bone(Part part,Vector3 start,Vector3 end)
            {
                var y=(start-end).Normalized();
                var x=y.Cross(legs.Z).Normalized();
                PutLink(part,new(x,y,x.Cross(y)),start,start.DistanceTo(end)/size);
            }
            Bone(Part.Thigh,hip,knee);
            Bone(Part.Shin,knee,ankle);
            PutLink(Part.Boot,sole,boot);
            shadows.Add(Shadow(boot-Vector3.Up*lift*size,size*2.56f,size*2.01f),White(.99f-.89f*lift));
        }
        var gun=Yaw(Mathf.LerpAngle(a.LastGun,a.Turret,alpha))*new Basis(Vector3.Right,.045f*sway+collapse*.493f)
                *new Basis(Vector3.Back,.026f*walk*Sin(phase*Tau*2)+a.Kick*.079f-collapse*.702f);
        Vector3 pivot=pelvis+Vector3.Up*(.389f*size)-gun.X*(a.Kick*.087f*size);
        PutLink(Part.Body,gun,pivot);
        PutLink(Part.Cannon,gun,pivot-gun.X*(.323f*a.Kick*size));
        Vector3 origin=pos+new Vector3(1.41f,.092f,-1.08f)*size;
        var basis=Basis.FromScale(new(10*size,1,10*size));
        walkerShadows.Add(new(basis,origin),White(),new Color(gun.X.X,gun.X.Z,1-.646f*collapse,0));
    }
}
