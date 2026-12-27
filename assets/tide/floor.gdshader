shader_type spatial;
render_mode unshaded,cull_disabled;
uniform vec2 center;
uniform float radius;
varying vec2 p;
void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xz-center;}
void fragment(){
    vec2 d=abs(fract(p/20.+.5)-.5)/max(fwidth(p/20.),vec2(.001));
    float lines=1.-smoothstep(.1,.87,min(d.x,d.y));
    float r=length(p)/radius;
    vec3 base=mix(vec3(.394,.44,.428),vec3(.06,.107,.138),smoothstep(.0,1.4,r));
    ALBEDO=base+.019*lines;
}
