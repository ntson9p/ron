shader_type spatial;
render_mode unshaded,cull_disabled;
void vertex(){
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    p.xz-=p.y*vec2(.98,-.185);
    p.y=-.31;
    POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(p,1.);
}
void fragment(){ALBEDO=vec3(.132,.176,.182);}
