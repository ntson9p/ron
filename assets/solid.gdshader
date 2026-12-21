shader_type spatial;
render_mode unshaded, cull_disabled;
uniform bool infantry=false;
uniform bool standard=false;
uniform bool facade=false;
uniform bool weathered=false;
uniform float clock_time=0.;
varying vec3 shade;
varying vec3 local;
varying vec3 side;
void vertex(){
    vec3 p=VERTEX;
    if(infantry){
        float joint=UV.x;
        float phase=INSTANCE_CUSTOM.x*6.28318;
        float walk=INSTANCE_CUSTOM.y;
        float recoil=INSTANCE_CUSTOM.z;
        float s=sin(phase)*walk;
        if(abs(joint)>0.5 && abs(joint)<1.5){
            float a=s*joint*.74;
            vec2 v=p.xy-vec2(0.,.69);
            p.xy=vec2(v.x*cos(a)-v.y*sin(a), v.y*cos(a)+v.x*sin(a))+vec2(0.,.69);
        }else{
            p.y+=.052*abs(s)+.015*sin(phase);
            p.x-=recoil*.07;
            if(joint>1.5){
                p.x-=recoil*.09;
                p.y+=.08*s+recoil*.05*p.x;
            }
        }
    }
    if(standard) p.z+=sin(clock_time*3.+p.x*3.+p.y)*.15*max(0.,p.x);
    VERTEX=p;local=p;side=abs(NORMAL);
    vec3 n=normalize(mat3(MODEL_MATRIX)*NORMAL);
    float light=max(dot(n,normalize(vec3(-.56,.85,.35))),0.);
    shade=COLOR.rgb*(vec3(.58,.62,.71)+light*vec3(.60,.55,.43)+max(n.y,0.)*.07);
}
void fragment(){
    vec3 rgb=shade;
    if(weathered){
        vec2 p=vec2(side.x>.6?local.z:local.x,side.y>.6?local.z:local.y);
        vec2 chip=floor(p*21.);
        float grain=fract(sin(dot(chip,vec2(11.97,17.69)))*4134.43);
        float camo=sin(p.x*14.+sin(23.*p.y))+sin(p.y*16.-cos(21.*p.x));
        rgb*=.93+.127*grain+.073*step(.4,camo);
        if(!infantry){
            vec2 plate=fract(p*vec2(1.57,2.45));
            float groove=1.-smoothstep(.01,.066,min(plate.x,plate.y));
            rgb*=1.-groove*.18;
        }
        rgb*=.68+.32*smoothstep(-.25,.87,local.y);
    }
    if(facade){
        float horizontal=side.x>side.z?local.z:local.x;
        bool slope=side.y>.37 && side.y<.995;
        vec2 course=slope?vec2(horizontal*3.,local.y*5.):vec2(horizontal*1.32,local.y*2.65);
        course.x+=mod(floor(course.y),2.)*.5;
        vec2 cell=fract(course);
        float varied=fract(sin(dot(floor(course),vec2(41.27,68.789)))*389.873);
        float edge=min(cell.x,cell.y);
        float joints=smoothstep(.0,.065,edge);
        float atten=clamp(1.0-length(fwidth(course))*.47,0.,1.);
        float strength=slope?.20:.105;
        rgb*=1.+strength*(varied-.46)-strength*(1.-joints)*atten;
        rgb*=.79+.21*smoothstep(.0,1.8,local.y);
    }
    ALBEDO=rgb;
}
