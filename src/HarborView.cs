using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Farwater.Shape;
namespace Farwater;

internal partial class Battle
{
    internal partial class Harbor
    {
        readonly List<Batch> groups=new();
        Batch troops,tracks,turrets,carrier,carrierGun,trucks,supplyTrucks,battery,hinds,rotors,falcons,cutters,horses;
        Batch sparks,plume,marks;
        const int MaxForce=200;
        ShaderMaterial flagCloth;
        CanvasLayer filter;
        void FinishScene(){
            var m=new Shape();
            m.Box(0,15,0,.91f,30,.91f,C("726853"));
            m.Frustum(0,30,0,1.12f,.384f,1.48f,7,C("dedac8"));
            for(int i=0;i<9;i++)for(int j=0;j<2;j++){
                float y=21.5f+4*j;
                m.Box(1+2*i,y+.12f*i,0,2,4,.35f,j==0?C("619cb4"):C("f6f4e9"));
            }
            flagCloth=Mat("harbor/pennant");
            var banner=m.Mesh(flagCloth);
            if(models){
                foreach(var (x,y,h) in new[]{(336,322,92),(384,324,86),(803,264,92),(1141,322,86),(1243,365,86)})
                    app.Put(banner,"Standard",new(Basis.Identity,Point(new(x,y),h)));
            }else foreach(var pos in new Vector2[]{new(336,246),new(384,246),new(806,187),new(1142,250),new(1243,299)})
                app.Put(banner,"Standard",new(Basis.Identity,Point(pos+Vector2.Down*(99*T),99)));
            filter=new CanvasLayer{Layer=1,Visible=!cheap};
            app.AddChild(filter);
            var lens=new ColorRect{Material=Mat("harbor/lens"),MouseFilter=Control.MouseFilterEnum.Ignore};
            filter.AddChild(lens);lens.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        void CreateUnits(){
            Batch Model(Shape shape,int role,string name,bool shade=true){
                ShaderMaterial Paint(bool projected){
                    var mat=Mat("harbor/metal");
                    mat.SetShaderParameter("role",role);
                    mat.SetShaderParameter("shadow",projected);
                    mat.SetShaderParameter("plate",plate);
                    mat.SetShaderParameter("pitch",S);
                    if(models){
                        mat.SetShaderParameter("quay",true);
                        mat.SetShaderParameter("irradiance",groundLight);
                    }
                    return mat;
                }
                var b=new Batch(app,shape.Mesh(Paint(false)),MaxForce,name);
                groups.Add(b);
                if(shade){
                    var ground=new MultiMeshInstance3D{Multimesh=b.Node.Multimesh,Name=name+"Shade",ExtraCullMargin=250,
                        MaterialOverride=Paint(true),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                    app.AddChild(ground);
                }
                return b;
            }
            troops=Model(Guard.Infantry(0,false),0,"Rifles");
            tracks=Model(Modern.ArmourUnit(1,false),1,"Armor");
            turrets=Model(Modern.ArmourUnit(1,true),2,"Turrets");
            carrier=Model(Modern.ArmourUnit(0,false),1,"Personnel");
            carrierGun=Model(Modern.ArmourUnit(0,true),2,"MachineGuns");
            trucks=Model(HarborModels.Launcher(true),5,"SixWheel");
            supplyTrucks=Model(HarborModels.Launcher(false),5,"Logistics");
            battery=Model(HarborModels.Rack(),5,"Battery");
            hinds=Model(HarborModels.Gunship(),3,"Helicopters");
            rotors=Model(HarborModels.Blades(),3,"Rotors",false);
            falcons=Model(Modern.Falcon(0),3,"Fighters");
            cutters=Model(HarborModels.Cutter(),5,"RiverPatrol",false);
            horses=Model(HarborModels.Cavalry(),4,"Scouts");
            var fire=Mat("strait/flash");
            fire.SetShaderParameter("plumes",GD.Load<Texture2D>("res://assets/strait/plumes.png"));
            fire.RenderPriority=2;
            plume=new(app,Card(fire),600,"Plumes");
            var flare=Mat("harbor/halo");flare.RenderPriority=4;
            sparks=new(app,Card(flare),550,"Incandescent");
            var ray=Mat("tracer");ray.RenderPriority=3;
            app.streak=new(app,Card(ray),530,"Tracers");
            var dust=Mat("harbor/stain");dust.RenderPriority=-5;
            marks=new(app,Card(dust,true),610,"Footprints");
        }
        void Stain(Vector3 p,float w,float h,Color tint,float angle=0){
            marks.Add(new(Yaw(angle)*Basis.FromScale(new(w,1,h)),new(p.X,.29f,p.Z)),tint);
        }
        void Cloud(Vector3 p,int type,float w,float life,Vector3 v,float offset=0){
            if(particles.Count<590)particles.Add(new Puff(p,type,w,life,v,offset));
        }
        void Wake(Unit u){
            foreach(int k in new[]{-1,1})
                for(int i=0;i<9;i++){
                    var dir=Yaw(u.Heading)*new Vector3(-1,0,.22f*k);
                    Cloud(u.Pos+dir*(10+6*i)+new Vector3(0,1.1f,k*5),6,9+i*1.65f,1.93f,dir*8,i*.13f);
                }
        }
        void Impact(Vector3 p,float w){
            if(w>18){
                Cloud(p,5,w*1.42f,17,Vector3.Zero);
                Cloud(p,2,w*.9f,.79f,Vector3.Up*8,.275f);
                Cloud(p,0,w*1.15f,2.82f,new(-9,18,4),.21f);
                for(int j=0;j<6;j++){
                    float a=j*2.39f;
                    var dir=new Vector3(Cos(a)*.59f,.33f+.23f*Cos(a*4),Sin(a)*.61f)*w;
                    Cloud(p+dir*.35f,4,w*.58f,.823f,dir,.094f);
                    Cloud(p+dir*.16f,7,1.62f,.58f,dir*2.59f,.107f);
                }
                Sound(3,Map(p));
            }
            Cloud(p,3,w*.61f,.191f,Vector3.Zero);
            for(int j=0;j<(w>28?14:3);j++)Cloud(p,7,Rand(.48f,1.69f),.46f,
                new Vector3(Rand(-1,1),Rand(.12f,1.84f),Rand(-1,1))*w*1.6f);
        }
        void Demolish(int index){
            if(hp[index]<=0)return;
            hp[index]=0;
            var p=Point(sites[index],18);
            for(int i=-2;i<=2;i++){
                var at=p+new Vector3(i*20,Rand(0,29),Rand(-22,22));
                Impact(at,58);
                Cloud(at,4,108,1.96f,new(i*12,15,0));
            }
            Note(facilities[index]+" destroyed");
        }
        Vector3 Socket(Unit u){
            var f=Yaw(u.Heading);
            var turret=Yaw(u.Gun);
            return u.Pos+u.Size*(u.K switch{
                Kind.Tank=>turret*new Vector3(3.201f,1.38f,0),
                Kind.Carrier=>turret*new Vector3(1.92f,1.274f,0),
                Kind.Rifle=>f*new Vector3(1.18f,1.323f,.157f),
                Kind.Launcher=>f*new Vector3(-.86f,1.99f,0)+turret*new Vector3(1.55f,.737f,0),
                Kind.Jet=>f*new Vector3(2.03f,0,.776f),
                Kind.Helicopter=>f*new Vector3(2.06f,-.46f,0),
                Kind.Patrol=>f*new Vector3(2.38f,1,0),
                _=>f*new Vector3(.964f,2.138f,.146f)
            });
        }
        void Launch(Unit u,Vector3 end,Unit target,int site,bool rocket,float phase=0){
            var a=Socket(u);
            int k=(int)u.K;
            float range=a.DistanceTo(end);
            float life=rocket?Mathf.Clamp(range/394,.525f,2.47f):Max(.113f,range/755);
            var shot=new Round{A=a,B=end,Duration=life,T=life*phase,Force=power[k],Victim=target,Site=site,
                Team=u.Side,Rocket=rocket,Height=rocket?Min(93,range*.27f):0,R=rocket?48:u.Foot?4:26};
            shots.Add(shot);
            u.Kick=1;u.Reload=delay[k]*Rand(.8f,1.31f);
            float w=u.Foot?9:rocket?45:32;
            if(phase<.08f)Cloud(a,3,w*.83f,.149f,Vector3.Zero);
            if(!u.Foot&&phase<.08f)Cloud(a,1,w*.65f,1.04f,Vector3.Up*13);
            if(rocket)for(int i=1;i<53&&i*.008f<phase;i++)
                Cloud(shot.At(phase-i*.008f),1,14+i*.17f,.93f,new(-4,10,0),i*.01f);
            Sound(u.Foot?1:2,u.P);
        }
        void Events(float dt){
            for(int i=particles.Count-1;i>=0;i--){
                var f=particles[i];f.T+=dt;
                if(f.T>=f.Duration)particles.RemoveAt(i);
            }
            for(int i=shots.Count-1;i>=0;i--){
                var shot=shots[i];shot.T+=dt;
                if(shot.Victim is { Alive:true })shot.B=shot.Victim.Aim;
                if(shot.T<shot.Duration){
                    if(shot.Rocket){
                        for(int j=0;j<4;j++)Cloud(shot.At((shot.T-dt*j*.25f)/shot.Duration),1,16,.858f,new(-6,12,0));
                    }
                    continue;
                }
                shots.RemoveAt(i);
                Impact(shot.B,shot.Rocket?44:shot.Force<15?7:24);
                if(shot.Site>=0&&hp[shot.Site]>0){
                    if(hp[shot.Site]<=shot.Force)Demolish(shot.Site);
                    else hp[shot.Site]-=shot.Force;
                }
                foreach(var u in army){
                    if(!u.Alive||u.Side==shot.Team)continue;
                    float d=shot.B.DistanceTo(u.Aim);
                    if(u!=shot.Victim&&d>=shot.R)continue;
                    u.Health-=shot.Force*(u==shot.Victim?1:1-d/shot.R);
                    if(u.Alive)continue;
                    u.Selected=false;
                    if(u.Side==0)losses++;else kills++;
                    if(!u.Foot)Impact(u.Pos,54);
                }
            }
        }
        void DrawUnits(){
            float blend=Clamp01(carry/Step);
            float visualTime=clock+carry;
            flagCloth.SetShaderParameter("elapsed",visualTime);
            foreach(var u in army){
                if(!u.Alive&&u.Death>5)continue;
                float s=u.Size;
                Vector3 p=u.Previous.Lerp(u.Pos,blend);
                float bob=u.K==Kind.Patrol?.038f*Sin(visualTime*2.19f+u.ID):0;
                float bearing=Mathf.LerpAngle(u.OldHeading,u.Heading,blend);
                float gunAngle=Mathf.LerpAngle(u.OldGun,u.Gun,blend);
                var basis=Yaw(bearing)*new Basis(Vector3.Right,Mathf.Lerp(u.OldBank,u.Bank,blend)+bob);
                if(!u.Alive){
                    float t=Min(u.Death*2,1);
                    if(u.Flying)p.Y*=1-t;
                    basis*=new Basis(Vector3.Back,t*(u.Foot?1.5f:-.337f));
                    s*=1-.14f*t;
                }
                var body=new Transform3D(basis*Basis.FromScale(Vector3.One*s),p);
                var tint=u.Side==0?Colors.White:new Color(1.03f,.844f,.784f);
                if(u.K==Kind.Carrier)tint=new Color(.721f,.783f,.682f);
                if(u.K==Kind.Helicopter)tint=Colors.White.Lightened(.08f);
                if(!u.Alive)tint=new Color(.29f,.26f,.217f);
                var action=new Color(Mathf.Lerp(u.OldPhase,u.Phase+(u.Phase<u.OldPhase?1:0),blend),u.Speed,u.Kick,u.ID%7==0?.57f:0);
                switch(u.K){
                    case Kind.Rifle:troops.Add(body,tint,action);break;
                    case Kind.Rider:horses.Add(body,tint,action);break;
                    case Kind.Patrol:cutters.Add(body,tint);break;
                    case Kind.Tank:case Kind.Carrier:
                        bool car=u.K==Kind.Carrier;
                        (car?carrier:tracks).Add(body,tint);
                        var gun=Yaw(gunAngle)*Basis.FromScale(new Vector3(car?.57f:1,car?.76f:1,car?.67f:1)*s);
                        (car?carrierGun:turrets).Add(new(gun,p+Vector3.Up*s),tint,action);break;
                    case Kind.Launcher:
                        trucks.Add(body,tint);
                        var rack=Yaw(gunAngle)*new Basis(Vector3.Back,.429f)*Basis.FromScale(Vector3.One*s);
                        battery.Add(new(rack,body*new Vector3(-.86f,1.99f,0)),tint);break;
                    case Kind.Supply:supplyTrucks.Add(body,tint);break;
                    case Kind.Jet:falcons.Add(body,tint);break;
                    case Kind.Helicopter:
                        hinds.Add(body,tint);
                        rotors.Add(new(body.Basis*Yaw(visualTime*25.3f+u.Pitch),body*new Vector3(-.257f,1.035f,0)));
                        rotors.Add(new(body.Basis*new Basis(Vector3.Right,PI*.5f)*Yaw(visualTime*39)*
                            Basis.FromScale(Vector3.One*.181f),body*new Vector3(-4.535f,.834f,.122f)));
                        break;
                }
                if(!u.Flying)Stain(p,u.Radius*3.49f,u.Radius*2.08f,new Color(.048f,.033f,.021f,.68f),u.Heading);
                if(u.K==Kind.Patrol){
                    for(int k=-1;k<=1;k+=2)for(int i=0;i<8;i++){
                        var v=body*new Vector3(-1.4f-i*.62f,.1f,k*(.79f+.11f*i+.05f*Sin(i+clock*3)));
                        Stain(v,21,9+i,new Color(.86f,.94f,.93f,(1-i*.09f)*(.45f+.18f*Cos(i+clock*4))),u.Heading);
                    }
                }
                if(u.K==Kind.Jet&&u.Alive){
                    var back=body*new Vector3(-2.51f,0,0);
                    app.Beam(back,back-body.Basis.X*1.92f,2,new Color(1,.884f,.644f,.31f));
                }
            }
            foreach(var g in groups)g.Flush();
            foreach(var r in shots){
                float f=Min(1,(r.T+carry)/r.Duration);
                var end=r.At(f);
                var dir=(r.At(f+.006f)-end).Normalized();
                app.Beam(end-dir*(r.Rocket?37:21),end,r.Rocket?8:3,new Color(1,.537f,.128f,.79f));
                if(r.Rocket){
                    app.Beam(end-dir*14,end,3,new Color(1,.793f,.441f,.86f));
                    sparks.Add(Billboard(end-dir*4,23),new Color(1,.492f,.122f,.964f));
                }
                sparks.Add(Billboard(end,10),new Color(1,.758f,.441f,.927f));
            }
            foreach(var f in particles){
                float t=f.T/f.Duration;
                var p=f.P+f.V*f.T;
                float w=f.W;
                if(f.Type==5){Stain(p,w,w,new Color(.085f,.04f,.012f,.89f*(1-t)));continue;}
                if(f.Type==6){Stain(p,w,w,new Color(.952f,.98f,1,.4f*(1-t)));continue;}
                // Keep the lower half of every ground burst above the depth plane.
                if(f.Type!=7)p+=ScreenPlane.Z*w*.82f;
                if(f.Type==7){
                    p.Y-=224*f.T*f.T;
                    app.Beam(p,p-f.V*.076f,w*2,new Color(1,.649f,.243f,1-t));continue;
                }
                if(f.Type==3){
                    sparks.Add(Billboard(p,w*1.4f),new Color(1,.573f,.194f,.98f*(1-t)));
                    sparks.Add(Billboard(p,w*.61f),new Color(1,.918f,.656f,1-t));
                    continue;
                }
                bool fire=f.Type==2;
                float alpha=fire?1-Mathf.SmoothStep(.45f,1,t):(1-t)*.91f;
                float phase=fire?Min(1,t*1.3f):.89f+.11f*t;
                var color=f.Type switch{1=>new Color(2.18f,2.12f,1.99f,alpha*.39f),4=>new Color(1.64f,1.3f,.853f,alpha*.72f),
                    0=>new Color(.75f,.695f,.646f,alpha),_=>new Color(1,1,1,alpha)};
                plume.Add(Billboard(p,w*(fire?.51f+.89f*t:.51f+1.1f*t)),color,new Color(phase,0,0,1));
            }
            plume.Flush();marks.Flush();sparks.Flush();app.streak.Flush();
        }
    }
}
