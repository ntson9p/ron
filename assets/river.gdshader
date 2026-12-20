shader_type spatial;
render_mode unshaded,cull_disabled;
uniform float clock_time;
uniform sampler2D turf : source_color,filter_linear_mipmap,repeat_disable;
void fragment(){
    vec3 land=texture(turf,UV).rgb*(COLOR.r/.78);
    float bank=COLOR.g*1.30;
    if(bank<1.10){
        vec2 p=UV*176.-88.;
        float t=clock_time;
        float w=sin(p.y*3.7-t*1.2+sin(p.x*2.2+t*.6))+.55*sin(p.x*3.6+p.y*12.-t*2.)+.4*sin(p.y*16.+p.x*2.+t);
        float shore=bank+.024*w;
        vec3 rgb=mix(vec3(.09,.33,.41),vec3(.26,.61,.61),smoothstep(.07,.93,shore));
        rgb=mix(rgb,vec3(.64,.79,.67),smoothstep(.81,1.,shore));
        rgb+=vec3(.04,.08,.08)*w*.44;
        rgb+=smoothstep(1.54,1.92,w)*vec3(.65,.67,.62);
        rgb+=smoothstep(.91,.955,shore)*(.5+.45*sin(p.y*4.+w-t))*.20;
        land=mix(rgb,land,smoothstep(.96,1.04,shore));
    }
    ALBEDO=land;
}
