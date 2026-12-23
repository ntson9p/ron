shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,blend_mix;
varying vec4 tint;
void vertex(){tint=COLOR;}
void fragment(){
    float d=length(UV-.5)*2.;
    ALBEDO=tint.rgb;
    ALPHA=(1.-smoothstep(.16,1.,d))*tint.a;
}
