shader_type spatial;
render_mode unshaded, depth_draw_never, blend_add, cull_disabled;
varying vec4 spec;
void vertex(){spec=INSTANCE_CUSTOM;}
void fragment(){
    vec2 u=UV*2.-1.;
    float d=length(u);
    float v=exp(-d*d*6.)*.3+exp(-d*d*25.)*.87;
    if(spec.x>0.)v=1.-smoothstep(.04,1.,d);
    if(spec.x>1.)v=exp(-abs(d-.8)*25.)*.48;
    ALBEDO=COLOR.rgb;
    ALPHA=v*COLOR.a*(1.-smoothstep(.91,1.,d));
}
