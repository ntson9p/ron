shader_type spatial;
render_mode unshaded,cull_disabled;
#include "res://assets/tide/sun.gdshaderinc"
uniform sampler2D atlas:source_color,filter_linear_mipmap,repeat_disable;
uniform sampler2D irradiance:filter_linear,repeat_disable;
uniform sampler2D cleared:filter_linear,repeat_disable;
uniform vec4 blast_light;
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
uniform float clock;
uniform sampler2D mirror:filter_linear,repeat_disable;
uniform vec4 mirror_rect;
uniform bool reflect_sea;
uniform bool sparkle;
uniform int era;
varying vec2 world;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;
}
float noise_at(vec2 p){return texture(noise_tex,p/256.).r;}
vec3 tile(vec2 cell,vec2 p){
    vec2 mirrored=1.-abs(fract(p*.5)*2.-1.);
    return textureGrad(atlas,(cell+.027+mirrored*.946)/3.,dFdx(p)*.314,dFdy(p)*.314).rgb;
}
float edge(float d,float w){return 1.-smoothstep(w-1.,w+1.,abs(d));}
void fragment(){
    vec2 p=world-vec2(504.,380./.556361);
    vec2 q=vec2(dot(p,vec2(.758362,-.651834)),dot(p,vec2(.651834,.758362)));
    float dust=noise_at(world*.12)-.5;
    float broad=noise_at(world*.011)-.5;
    float grain=noise_at(world*.442)-.5;
    float coast=270.+sin(q.x*.013+.26)*21.+sin(q.x*.033)*9.+max(0.,abs(q.x)-280.)*.26;
    float depth=q.y-coast+dust*6.+grain*2.;
    vec3 c;
    if(depth<0.){
        vec2 warp=vec2(dust*2.8+broad*13.,grain+dust*6.);
        vec3 grass=tile(vec2(0.,0.),(world+warp)/164.);
        vec3 dirt=tile(vec2(1.,0.),(world+warp)/200.);
        vec3 stone=tile(vec2(2.,0.),q/56.);
        vec2 streets=mod(q+vec2(-9.,0.),vec2(180.,182.))-vec2(90.,91.);
        vec2 lanes=abs(streets);
        float street=min(lanes.x,lanes.y);
        float district=max(abs(q.x-8.)-448.,abs(q.y+22.)-269.);
        float square=max(abs(q.x)-114.,abs(q.y-48.)-154.);
        float crossroad=abs(q.x-103.);
        float lane=min(min(street,district>0.?999.:abs(q.y-213.)),crossroad);
        float border=smoothstep(-8.,17.,district);
        float patch=smoothstep(-.26,.31,broad+.34*dust+.185*grain);
        float sidewalk=min(square,lane-14.);
        vec3 turf=grass*.76+vec3(.113,.096,.069)+broad*.091;
        if(era==1)turf=mix(turf,vec3(.719,.467,.147),.166+patch*.19);
        if(era==0)turf+=vec3(.073,.048,.006);
        vec3 earth=dirt*.779+vec3(.178,.17,.113);
        c=mix(turf,earth,smoothstep(.065,.524,broad*.94+dust*.31+grain*.17)*.8);
        float path=1.-smoothstep(5.,24.,lane+warp.x);
        c=mix(c,earth*(.879+.11*grain),path*(1.-border*.57));
        vec3 paving=mix(earth,stone*vec3(.87,.86,.875)+vec3(.066,.061,.07),.68+.19*grain);
        float wear=broad*16.+dust*9.+grain*9.;
        if(era==2){
            vec3 asphalt=vec3(.277,.271,.244)+.096*grain+.048*dust;
            asphalt+=vec3(.33,.298,.192)*edge(street,.72)*step(.5,fract((q.x+q.y)*.07));
            asphalt+=edge(street-12.,.55)*.36;
            asphalt+=.075*edge(street-14.,.9);
            float sidewalk_mask=1.-smoothstep(21.,23.,street);
            vec3 pathcolor=mix(paving*.94,asphalt,edge(street,14.21));
            c=mix(c, mix(dirt*.52+vec3(.35),pathcolor,sidewalk_mask),1.-border);
            c=mix(c,paving,1.-smoothstep(-40.,-32.,square));
        }else{
            float paving_mask=1.-smoothstep(-5.,8.,sidewalk+wear);
            c=mix(c,paving,paving_mask*(1.-border*.98)*.91);
            c+=.047*edge(lane+wear*.24-12.,.63)*(1.-border);
        }
        c=mix(c,earth*vec3(1.22,1.26,1.24),smoothstep(-39.,-7.,depth+broad*19.));
        c*=1.-.245*smoothstep(-8.,0.,depth);
    }else{
        vec2 a=world+vec2(-1.9,3.6)*clock;
        vec2 b=vec2(world.y,-world.x)+vec2(1.,3.2)*clock;
        float swell=noise_at(a*.046)-.5;
        float current=noise_at(world*.0033+vec2(.1,-.11)*clock)-.5;
        float trench=noise_at(world*.0018)-.5;
        vec2 drift=vec2(current,trench)*.16+swell*.012;
        vec3 t=tile(vec2(0.,1.),vec2(dot(a,vec2(.934,.357)),dot(a,vec2(-.357,.934)))/409.+drift);
        vec3 r=tile(vec2(0.,1.),b/265.-drift*.61);
        float shallows=1.-smoothstep(15.,293.,depth+55.*broad+swell*31.);
        c=mix(vec3(.041,.256,.366),vec3(.081,.548,.538),shallows);
        c+=t*vec3(.54,.57,.57)+r*.24-vec3(.041,.132,.124);
        c+=.071*swell+.088*broad;
        c+=vec3(.026,.12,.091)*current+vec3(.038,.151,.134)*trench;
        if(reflect_sea){
            // The second camera looks up through the water plane. Its vertical axis is reversed.
            float roll=noise_at(world*vec2(.043,.416)+vec2(.63,-.95)*clock)-.5;
            vec2 coord=(world*vec2(1.,.556361)-mirror_rect.xy)/mirror_rect.zw;
            coord+=vec2(5.5*roll+2.7*swell,2.3*roll+1.48*swell)/mirror_rect.zw;
            vec4 ref=texture(mirror,vec2(coord.x,1.-coord.y));
            vec3 glass=ref.rgb*vec3(.73,.79,.85)+vec3(.0,.067,.094);
            c=mix(c,glass,ref.a*clamp(.68+roll*.39+swell*.22,.28,.9)*step(0.,min(coord.x,coord.y))*step(max(coord.x,coord.y),1.));
        }
        if(sparkle){
            float glints=noise_at(world*vec2(.187,.78)+vec2(1.,-1.77)*clock);
            c+=vec3(.8,.76,.608)*smoothstep(.91,1.14,glints+swell*.57);
        }
        c=mix(c,vec3(.615,.792,.655),1.-smoothstep(2.,39.,depth+swell*11.));
        float wave=sin(depth*.34+clock*1.58+swell*1.46+q.x*.068);
        float foam=(smoothstep(.56,1.,wave)*.74+.12)*(1.-smoothstep(0.,46.,depth));
        c+=.24*(1.-smoothstep(0.,8.,depth));
        c=mix(c,vec3(.949,.989,.941),foam*(.63+grain));
    }
    vec2 uv=world*vec2(1./1344.,.556361/756.);
    vec2 l=texture(irradiance,uv).rg;
    l.r=mix(l.r,1.,texture(cleared,uv).r*.91);
    if(live_sun){
        vec2 pass=ray_sun(vec3(world.x,0.,world.y));
        l.r=mix(l.r,pass.y,abs(pass.y-pass.x));
        l.g=mix(l.g,max(.74,l.g),max(0.,pass.y-pass.x)*.7);
    }
    float fade=smoothstep(-.001,.01,min(min(uv.x,uv.y),min(1.-uv.x,1.-uv.y)));
    c*=mix(vec3(1.),mix(vec3(.481,.532,.63),vec3(1.),l.r)*mix(.42,1.,l.g),fade);
    float intensity=blast_light.w*max(0.,1.-distance(vec3(world.x,0.,world.y),blast_light.xyz)/188.);
    ALBEDO=c+vec3(1.,.46,.13)*intensity*intensity*.72;
}
