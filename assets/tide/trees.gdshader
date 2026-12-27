shader_type spatial;
render_mode unshaded,cull_disabled;
uniform sampler2D orchard:source_color,filter_linear_mipmap,repeat_disable;
varying vec2 offset;
varying vec3 tint;
void vertex(){
    float i=INSTANCE_CUSTOM.x;
    offset=.5*vec2(mod(i,2.),floor(i*.5));
    tint=COLOR.rgb;
}
void fragment(){
    vec4 v=texture(orchard,offset+vec2(.006)+UV*.488);
    if(v.a<.41)discard;
    ALBEDO=v.rgb*tint+vec3(.018,.021,.013);
}
