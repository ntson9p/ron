shader_type spatial;
render_mode unshaded,cull_disabled,blend_mix,depth_draw_never;
uniform sampler2D shade : filter_linear_mipmap,repeat_disable;
uniform float strength=1.;
void fragment(){
    ALBEDO=vec3(.055,.074,.119);
    ALPHA=texture(shade,UV).r*strength;
}
