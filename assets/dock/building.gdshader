shader_type spatial;
render_mode unshaded, cull_disabled;
uniform sampler2D lightmap:filter_linear,repeat_disable;
uniform sampler2D patina:filter_linear_mipmap,repeat_enable;
uniform float sweep;
varying vec3 pos;
varying vec3 n;

void vertex(){
    pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    n=mat3(MODEL_MATRIX)*NORMAL;
}
float grain(vec2 p){
    return texture(patina,p/256.).r-.5;
}
void fragment(){
    vec3 normal=normalize(n);
    vec3 wn=abs(normal);
    vec2 uv=wn.y>.72?pos.xz:vec2(wn.x>wn.z?pos.z:pos.x,pos.y);
    vec2 light=texture(lightmap,UV).rg;
    vec3 sun=normalize(vec3(.98,1.,-.185));
    vec3 eye=normalize(INV_VIEW_MATRIX[2].xyz);
    float direct=max(0.,dot(sun,normal))*light.r;
    float sky=light.g;
    float k=round(COLOR.a*255.);
    vec3 pigment=COLOR.rgb;
    float cracks=grain(uv*vec2(.72,.048));
    float wear=grain(uv*.1)+grain(uv*.39)*.64;
    float grit=grain(uv*1.32);
    float dust=grain(uv*3.7);
    float surface=.131*wear+.17*grit+cracks*.129*(1.-wn.y)+dust*.16;
    float base=1.-smoothstep(1.,9.,pos.y+wear*3.+cracks*1.87);
    vec3 tint=vec3(.764,.829,.937);
    vec3 shine=vec3(0.);
    float highlight=max(dot(normal,normalize(eye+sun)),0.);
    if(k==1.){
        vec3 view=reflect(-eye,normal);
        float horizon=clamp(view.y+.49+.003*pos.y+wear*.135,.0,1.);
        float f=pow(1.-abs(dot(normal,eye)),3.);
        float rooms=grain(floor(uv/vec2(5.8,9.87)));
        float reflection=grain(uv*vec2(.079,.034)+view.xy*1.9);
        pigment*=.637+rooms*.44;
        pigment+=vec3(.083,.095,.124)*reflection;
        if(rooms>.429)pigment+=vec3(.14,.093,.04);
        pigment+=mix(vec3(.005,.004,0.),vec3(.235,.272,.289),horizon);
        shine=(vec3(.053,.066,.075)+vec3(.28)*f)*(.32+.68*sky)+pow(highlight,50.)*.68;
        surface*=.19;
    }else if(k==2.){
        shine=vec3(1.,.94,.84)*light.r*pow(highlight,17.)*.22;
        surface*=.75;
        if(wn.y>.84){
            float rust=smoothstep(.28,.69,wear-cracks*.71);
            pigment=mix(pigment,vec3(.41,.262,.164),rust*.67);
        }
    }else if(k==8.){
        pigment*=.91+.95*grit+.72*wear;
        pigment+=.11*vec3(.81,.79,.32)*grain(pos.xz+pos.yy*.62);
    }else if(k==5.||k==6.){
        vec2 row=uv/vec2(3.6,1.5);
        row.x+=.5*mod(floor(row.y),2.);
        pigment+=grain(floor(row))*.10;
        if(min(fract(row.x),fract(row.y))<.083)pigment*=.82;
    }else if(k==0.){
        pigment*=1.-.23*smoothstep(.22,.52,cracks+.51*wear);
        float damp=grain(uv*vec2(.18,.053));
        pigment*=1.-smoothstep(.27,.56,damp+cracks*.34)*.15;
        pigment+=vec3(.031,.017,-.026)*wear;
        shine=vec3(.09,.081,.066)*light.r*pow(highlight,14.);
    }
    pigment*=1.+surface-.23*base;
    float bounce=.071*max(0.,normal.x)*sky;
    float lit=direct*(1.0+.33*max(0.,1.-wn.y));
    vec3 diffuse=tint*(.214+.464*sky+.09*normal.y+bounce)+vec3(.809,.748,.65)*lit;
    vec3 result=pigment*diffuse+shine;
    // Project the rotating open antenna onto the stepped roof below it.
    if(pos.x>1060.&&pos.y>40.&&pos.y<88.&&pos.z>900.&&pos.z<1105.){
        float a=.559+sweep;
        vec2 axis=vec2(cos(a),sin(a));
        vec2 side=vec2(-axis.y,axis.x);
        vec2 ray=vec2(.98,-.185);
        vec2 hit=pos.xz-vec2(1168.5,556.14/.556361)+(109.-pos.y)*ray;
        vec2 p=vec2(dot(hit,axis),dot(hit,side));
        float slope=dot(ray,side)+.28;
        float h=(.0134*p.x*p.x-4.8-p.y)/(slope<0.?min(-.002,slope):max(.002,slope));
        float x=p.x+h*dot(axis,ray);
        float blade=smoothstep(0.,1.4,13.8-abs(h))*smoothstep(0.,2.,31.-abs(x));
        result*=1.-blade*direct*.35;
    }
    ALBEDO=result+vec3(.013,.014,.013);
}
