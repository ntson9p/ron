shader_type spatial;
render_mode unshaded,cull_disabled,blend_mix,depth_draw_never;
uniform sampler2D sheet : source_color, filter_linear_mipmap, repeat_disable;
uniform bool plant=false;
varying vec2 tile;
varying float intensity;
void vertex(){
    float k=round(INSTANCE_CUSTOM.x*5.);
    tile=vec2(mod(k,3.),floor(k/3.));
    intensity=COLOR.a;
}
void fragment(){
    vec2 uv=(tile+mix(vec2(.009),vec2(.991),UV))/vec2(3.,2.);
    vec4 tex=textureLod(sheet,uv,3.6);
    float mask=plant?smoothstep(.807,.93,tex.a):tex.a;
    ALBEDO=vec3(.055,.095,.153);
    ALPHA=mask*intensity;
}
