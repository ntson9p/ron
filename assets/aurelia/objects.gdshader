shader_type spatial;
render_mode unshaded,cull_disabled;
uniform sampler2D sheet : source_color,filter_linear_mipmap,repeat_disable;
uniform bool plant=false;
uniform float clock_time;
varying vec4 tint;
varying vec2 tile;
varying float section;
varying float side;
void vertex(){
    float id=round(INSTANCE_CUSTOM.x*5.);
    tile=vec2(mod(id,3.),floor(id/3.));
    tint=COLOR;
    section=INSTANCE_CUSTOM.z;
    side=INSTANCE_CUSTOM.w;
    if(plant){
        float bend=sin(clock_time*1.67+MODEL_MATRIX[3].x*.569+MODEL_MATRIX[3].z*.17);
        if(id!=3.) VERTEX.x+=.008*bend*(1.-UV.y)*(1.-UV.y);
    }else{
        float back=abs(VERTEX.x)*.286;
        VERTEX.y-=back;
        VERTEX.z-=back;
    }
}
void fragment(){
    if(section>.001){
        float edge=UV.x+.018*sin(UV.y*67.)+.009*cos(UV.y*149.);
        if(floor(edge*7.)!=round(section*10.)-1.)discard;
    }
    vec2 inside=mix(vec2(.008),vec2(.992),UV);
    vec4 tex=texture(sheet,(tile+inside)/vec2(3.,2.));
    if(tex.a<(plant?.409:.49))discard;
    vec3 rgb=tex.rgb;
    if(side>.5 && !plant){
        float accent=smoothstep(.06,.24,rgb.b-rgb.r)*smoothstep(.02,.17,rgb.b-rgb.g);
        rgb=mix(rgb,vec3(rgb.b*1.32,rgb.g*.65,rgb.r*.73),accent);
    }
    rgb*=mix(1.,plant?.72:.84,smoothstep(.66,.968,UV.y));
    ALBEDO=rgb*tint.rgb;
}
