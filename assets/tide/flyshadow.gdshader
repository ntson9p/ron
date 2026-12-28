shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never;
uniform float floor_y;
void vertex(){
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    p.xz-=(p.y-floor_y)*vec2(.98,-.185);
    p.y=floor_y+.61;
    POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(p,1.);
}
void fragment(){ALBEDO=vec3(.04,.054,.061);ALPHA=.105;}
