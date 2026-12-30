shader_type spatial;
render_mode unshaded,cull_disabled;
varying vec3 n;
void vertex(){n=mat3(MODEL_MATRIX)*NORMAL;}
void fragment(){
    ALBEDO=COLOR.rgb*(.45+abs(dot(normalize(n),normalize(vec3(-.6,1.,-.87))))*.78);
}
