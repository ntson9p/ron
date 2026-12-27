shader_type spatial;
render_mode unshaded,cull_disabled;
varying vec3 pigment;
void vertex(){
    vec3 n=normalize(mat3(MODEL_MATRIX)*NORMAL);
    vec3 key=normalize(vec3(.98,1.,-.185));
    float phase=INSTANCE_CUSTOM.x;
    if(abs(UV.x)>.22)VERTEX.x+=UV.x*sin(phase)*clamp((6.6-VERTEX.y)/5.4,0.,1.)*2.84;
    vec3 tint=COLOR.r>COLOR.b*1.59?COLOR.rgb:COLOR.rgb*INSTANCE_CUSTOM.yzw;
    pigment=tint*(.49+.82*max(0.,dot(n,key))+.16*n.y);
}
void fragment(){ALBEDO=pigment;}
