shader_type spatial;
render_mode unshaded,cull_disabled,blend_mix,depth_draw_never;
uniform sampler2D sheet : source_color, filter_linear, repeat_disable;
uniform bool animated=false;
uniform bool glowing=false;
varying vec4 tint;
varying vec2 cell;
void vertex(){
    tint=COLOR;
    float frame=floor(INSTANCE_CUSTOM.x*63.+.5);
    cell=vec2(mod(frame,8.),floor(frame/8.));
}
void fragment(){
    vec2 p=animated?(cell+mix(vec2(.009),vec2(.991),UV))/8.:UV;
    vec4 pix=texture(sheet,p);
    ALBEDO=glowing?tint.rgb:pix.rgb*tint.rgb;
    ALPHA=pix.a*tint.a;
}
