shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix;
uniform sampler2D plumes : source_color, filter_linear_mipmap, repeat_disable;
varying float phase;
varying vec4 tint;
void vertex(){
    tint=COLOR;
    phase=INSTANCE_CUSTOM.x*7.;
}
vec4 frame(float f,vec2 uv){
    vec2 cell=vec2(mod(f,4.),floor(f/4.));
    return texture(plumes,(cell+uv)/vec2(4.,2.));
}
void fragment(){
    vec2 p=UV-.5;
    float mask=1.-smoothstep(.405,.494,length(p));
    vec4 a=frame(floor(phase),UV);
    vec4 b=frame(min(7.,floor(phase)+1.),UV);
    float blend=fract(phase);
    vec4 v=mix(a,b,blend);
    ALBEDO=v.rgb*tint.rgb;
    ALPHA=v.a*mask*tint.a;
}
