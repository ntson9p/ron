shader_type spatial;
render_mode unshaded, cull_disabled;
uniform sampler2D materials : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D district : filter_linear, repeat_disable;
uniform float clock_time;
uniform bool economy=false;

// Mirroring avoids a jump between opposite edges of each photographed material.
vec3 tile(vec2 p,vec2 corner) {
    vec2 q=1.0-abs(fract(p*.5)*2.0-1.0);
    return texture(materials,corner+.007+q*.486).rgb;
}
float line(float x,float halfwidth,float aa){
    return 1.-smoothstep(halfwidth-aa,halfwidth+aa,abs(x));
}
void fragment(){
    vec2 p=UV*176.-88.;
    float t=clock_time;
    float bank=COLOR.g*1.30;
    vec3 mask=texture(district,UV).rgb;
    vec2 offset=vec2(mask.r,mask.g)*.14;
    vec3 grass=tile(p*.081+offset*.19,vec2(0.));
    vec3 earth=tile(p*.083-offset*.32,vec2(.5,0.));
    vec3 slab=tile(p*.105,vec2(.5));
    vec3 green=grass*vec3(.79,.88,.87)+vec3(.066,.108,.099);
    green=mix(green,vec3(.65,.60,.32),.33*mask.r);
    green*=.64+.62*mask.r;
    float worn=smoothstep(.4,.77,mask.g+.33*(.46-grass.g)+.27*(.6-earth.r));
    vec3 land=mix(green,earth*vec3(.96,.98,.98),worn);
    land=mix(land,slab*vec3(1.17,1.17,1.12),smoothstep(.13,.87,mask.b));
    float z=p.y-clamp(round(p.y/29.),-1.,1.)*29.;
    float dz=abs(z);
    float dx=abs(abs(p.x)-36.5);
    float reach=smoothstep(41.,48.,abs(p.y));
    float main=dz+smoothstep(54.,73.,abs(p.x))*13.;
    float crossroad=dx+reach*12.;
    float edge=min(main,crossroad);
    float aa=clamp(fwidth(p.y)*.65,.018,.14);
    if(edge<4.32){
        float along=main<crossroad?p.x:p.y;
        vec3 shoulder=slab*vec3(1.23,1.22,1.21);
        float seam=line(fract(along*.83)-.5,.025,aa);
        shoulder*=1.-.22*seam;
        vec3 road=slab*vec3(.59,.63,.69);
        road*=.97+.09*sin(edge*4.94);
        float cut=step(3.38,max(main,crossroad));
        float paint=line(edge-2.32,.055,aa)*cut;
        paint+=line(edge,.064,aa)*step(.48,fract(along*.34))*cut;
        paint+=line(max(main,crossroad)-3.83,.46,aa)*step(.5,fract(edge*1.71))*step(edge,2.32);
        road=mix(road,vec3(.97,.93,.80),.82*min(1.,paint)*(.35+.8*slab.r));
        vec3 paved=mix(road,shoulder,smoothstep(2.55-aa,2.55+aa,edge));
        paved*=1.-.38*line(edge-2.54,.072,aa);
        paved+=vec3(.13)*line(edge-2.68,.061,aa);
        land=mix(land,paved,1.-smoothstep(3.14,3.46+grass.g,edge));
    }
    land*=COLOR.r/.78;
    // Faint cool pools of shade across the suburbs.
    land*=mix(vec3(.83,.89,.96),vec3(1.04,1.035,1.),smoothstep(.03,.61,mask.r));
    if(bank<1.12){
        vec3 flow=tile(p*.092+vec2(t*.009,-t*.038),vec2(0.,.5));
        vec3 wave=economy?flow:tile(p.yx*vec2(.063,.11)+vec2(t*.031,flow.g*.043),vec2(0.,.5));
        float ripple=wave.g*.57+flow.g*.43;
        float coast=bank+.138*(ripple-.55);
        vec3 sea=mix(vec3(.025,.23,.36),vec3(.12,.65,.64),smoothstep(.04,.96,coast));
        sea+=vec3(.36,.65,.67)*(ripple-.48);
        sea+=smoothstep(.68,.87,ripple)*.57;
        sea=mix(sea,vec3(.71,.85,.70),smoothstep(.75,.997,coast)*.76);
        sea+=.29*line(coast-.94-.019*sin(3.*p.y+t),.014,.043);
        sea*=1.-.38*smoothstep(-5.,-2.,z)*(1.-smoothstep(2.7,3.6,z));
        land=mix(sea,land,smoothstep(.958,1.05,coast));
    }
    ALBEDO=land;
}
