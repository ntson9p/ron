shader_type spatial;
render_mode unshaded,cull_disabled;
uniform float elapsed;
varying vec3 paint;
void vertex(){
    float f=max(VERTEX.x,0.)/18.;
    float pulse=sin(elapsed*4.-4.6*f+MODEL_MATRIX[3].x);
    VERTEX.y+=f*1.7*pulse;
    VERTEX.z+=f*2.7*sin(elapsed*3.-5.*f);
    paint=COLOR.rgb*(1.-.18*f+.13*f*pulse);
}
void fragment(){ALBEDO=paint;}
