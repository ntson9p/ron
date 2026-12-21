shader_type spatial;
render_mode unshaded,cull_disabled,blend_mix,depth_draw_never;
uniform sampler2D levels : filter_linear, repeat_disable;
uniform sampler2D sheet : source_color, filter_linear_mipmap, repeat_disable;
varying vec2 tile;
varying float intensity;
void vertex(){
    float k=round(INSTANCE_CUSTOM.x*5.);
    tile=vec2(mod(k,3.),floor(k/3.));
    intensity=COLOR.a;
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    vec2 uv=(p.xz/176.+.5)*(184./185.)+.5/185.;
    VERTEX.z+=textureLod(levels,uv,0.).r*9.-p.y+.135;
}
void fragment(){
    vec2 uv=(tile+mix(vec2(.009),vec2(.991),UV))/vec2(3.,2.);
    vec4 alpha=textureLod(sheet,uv,4.45);
    ALBEDO=vec3(.054,.085,.144);
    ALPHA=alpha.a*intensity;
}
