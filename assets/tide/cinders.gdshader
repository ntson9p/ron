shader_type spatial;
render_mode unshaded,cull_disabled;
varying vec3 paint;
void vertex(){
    vec3 n=normalize(mat3(MODEL_MATRIX)*NORMAL);
    float sun=max(0.,dot(n,normalize(vec3(.98,1.,-.185))));
    float height=(MODEL_MATRIX*vec4(VERTEX,1.)).y;
    paint=COLOR.rgb*(.49+.76*sun+.16*n.y)*(.67+smoothstep(0.,9.,height)*.42);
}
void fragment(){
    ALBEDO=paint;
}
