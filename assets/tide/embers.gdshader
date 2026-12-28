shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,blend_add;
varying vec4 tint;
varying vec4 params;
void vertex(){
    tint=COLOR;params=INSTANCE_CUSTOM;
}
void fragment(){
    vec2 p=UV*2.-1.;
    float r=length(p);
    float k=exp(-r*r*5.6)*.51+exp(-r*r*27.)*.9;
    if(params.x>.5){
        float t=UV.x;
        float w=abs(p.y)/(.48+.39*sin(t*3.14159));
        float diamond=.51+.49*cos(41.*t+params.y);
        float taper=(1.-smoothstep(.27,1.,t))*(.88+.24*diamond);
        k=taper*(exp(-w*w*9.)*.9+exp(-w*w*2.7)*.7)*(1.-smoothstep(.66,1.,abs(p.y)));
    }
    ALBEDO=tint.rgb;
    ALPHA=clamp(k*tint.a,0.,1.);
}
