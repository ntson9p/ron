shader_type spatial;
render_mode unshaded,cull_disabled,blend_mix,depth_draw_never;
uniform sampler2D atlas:source_color,filter_linear_mipmap,repeat_disable;
varying float opacity;
void vertex(){opacity=COLOR.a;}
void fragment(){
    vec3 rubble=texture(atlas,(vec2(1.,1.)+.18+UV*.61)/vec2(3.,2.)).rgb;
    float r=length(UV-.5)+.21*(rubble.b-.29);
    ALBEDO=rubble*.41+vec3(.034,.022,.02);
    ALPHA=(1.-smoothstep(.11,.49,r))*.86*opacity;
}
