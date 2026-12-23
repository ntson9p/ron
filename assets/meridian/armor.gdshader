shader_type spatial;
render_mode unshaded,cull_disabled;
varying vec3 local;
varying vec3 face;
varying vec3 surface;
varying vec3 paint;
varying float dead;
varying float glow;
varying float mirror;
varying float occlusion;
varying float wear;

void vertex(){
    local=VERTEX;
    face=abs(NORMAL);
    surface=normalize(mat3(MODEL_MATRIX)*NORMAL);
    float id=UV.x;
    float side=INSTANCE_CUSTOM.x;
    dead=INSTANCE_CUSTOM.y;
    paint=COLOR.rgb;
    if(id>.5)paint=mix(vec3(.145,.296,.413),vec3(.533,.206,.112),side);
    if(id>1.5)paint=vec3(.043,.122,.171);
    glow=step(2.5,id)*(1.-step(3.5,id));
    if(glow>.5)paint=mix(vec3(.39,1.,1.27),vec3(1.45,.482,.15),side);
    if(id>3.5)paint=vec3(.68,.694,.672);
    mirror=step(1.5,id);
    wear=INSTANCE_CUSTOM.z;
    float part=INSTANCE_CUSTOM.w;
    occlusion=1.;
    if(part<.5){
        occlusion=.62+.38*smoothstep(.14,1.75,local.y);
        occlusion*=1.-.24*smoothstep(.45,1.04,abs(local.z))*(1.-smoothstep(1.22,1.55,abs(local.z)));
    }else if(part<1.5){
        occlusion=.62+.38*smoothstep(.22,1.18,local.x);
    }else if(part<3.5){
        occlusion=.67+.33*smoothstep(-.94,-.61,local.y)*(1.-smoothstep(-.54,.01,local.y));
    }else if(part<4.5)occlusion=.31+.61*smoothstep(.06,.47,local.y);
    else occlusion=.52;
    paint*=.9+.029*wear;
}
float grain(vec2 p){
    vec3 x=fract(p.xyx*vec3(.1031,.103,.0973));
    x+=dot(x,x.yzx+33.33);
    return fract((x.x+x.y)*x.z);
}
void fragment(){
    vec3 n=normalize(surface);
    vec3 sun=normalize(vec3(-.66,1.,.52));
    vec3 eye=normalize(vec3(0.,.5564,.831));
    float nl=dot(n,sun);
    float sky=n.y*.5+.5;
    float gloss=pow(clamp(dot(n,normalize(sun+eye)),0.,1.),26.);
    float fresnel=pow(max(0.,1.-abs(dot(eye,n))),3.);
    float sheen=pow(clamp(dot(n,normalize(vec3(.64,.51,.49))),0.,1.),13.);
    vec3 diffuse=vec3(.292,.334,.398)+vec3(.336,.344,.351)*sky+vec3(.657,.613,.51)*max(0.,nl);
    vec2 p=face.y>.72?local.xz:(face.x>.68?local.zy:local.xy);
    float mask=1.-smoothstep(.017,.087,length(fwidth(p)));
    vec2 edge=abs(fract(p*vec2(1.6,2.4)+.5)-.5);
    float noise=mix(.5,grain(floor(107.*p)),1.-smoothstep(.007,.027,length(fwidth(p))));
    float chip=grain(floor(37.*p));
    float grit=.90+.104*noise+.099*chip;
    float scale=mix(.98,grit,mask);
    float blotch=sin(p.x*11.+wear+sin(p.y*23.))+sin(p.y*16.-cos(19.*p.x));
    scale*=.89+.117*smoothstep(-.76,.54,blotch)+.073*grain(floor(6.*p));
    float seam=1.-smoothstep(.003,.018,min(edge.x,edge.y));
    scale*=1.-.26*seam*mask;
    vec3 c=paint*diffuse*scale*occlusion;
    c+=vec3(.393,.377,.336)*(gloss+.35*sheen)*(.41+mirror);
    c+=vec3(.115,.161,.209)*fresnel*sky;
    float trim=1.-smoothstep(.002,.012,abs(min(edge.x,edge.y)-.027));
    c+=vec3(.17,.143,.11)*trim*mask*chip;
    c+=vec3(.134,.116,.097)*step(.905,chip)*step(.84,noise)*mask;
    c=mix(c,paint,glow);
    ALBEDO=mix(c,c*vec3(.27,.229,.205),dead);
}
