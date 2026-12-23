shader_type spatial;
render_mode unshaded,cull_disabled;
uniform sampler2D lightmap:filter_linear,repeat_disable;
uniform float extent;
uniform vec2 center;
uniform float radius;
varying vec3 ground;
void vertex(){
    vec3 world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    ground=world;
}
void fragment(){
    vec2 p=ground.xz-center;
    float d=length(p)/radius;
    vec2 cell=abs(fract(p/22.+.5)-.5)/max(fwidth(p/22.),vec2(.001));
    float marks=1.-smoothstep(.1,.87,min(cell.x,cell.y));
    float speck=fract(52.982*fract(dot(FRAGCOORD.xy,vec2(.06711,.00584))))-.5;
    vec3 color=mix(vec3(.335,.384,.4),vec3(.042,.079,.103),smoothstep(.05,1.74,d));
    color+=(marks*.024+speck*.022)*max(.15,1.-.69*d);
    vec2 sky=texture(lightmap,p/extent+.5).rg;
    float exposure=1.-smoothstep(.43,.5,max(abs(p.x),abs(p.y))/extent);
    color*=mix(vec3(.52,.575,.638),vec3(1.),sky.r)*mix(.29,1.,sky.g);
    ALBEDO=mix(vec3(.042,.079,.103),color,exposure);
}
