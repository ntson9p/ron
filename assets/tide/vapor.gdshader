shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,blend_mix;
varying vec4 tint;
void vertex(){tint=COLOR;}
void fragment(){
    vec2 p=abs(UV*2.-1.);
    ALBEDO=tint.rgb;
    ALPHA=tint.a*(1.-smoothstep(.1,1.,p.y))*(1.-smoothstep(.79,1.,p.x));
}
