shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
varying vec4 tint;
void vertex(){tint=COLOR;}
void fragment(){
    float d=abs(UV.y-.5)*2.;
    float core=1.-smoothstep(.065,.19,d);
    ALBEDO=mix(tint.rgb,vec3(1.),core*.85);
    ALPHA=(.55*pow(1.-d,2.)+.70*core)*tint.a;
}
