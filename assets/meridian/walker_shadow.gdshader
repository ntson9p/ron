shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never;
uniform sampler2D levels : filter_linear, repeat_disable;
varying vec3 state;
void vertex(){
    state=INSTANCE_CUSTOM.rgb;
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    vec2 uv=(p.xz/176.+.5)*184./185.+.5/185.;
    float y=textureLod(levels,uv,0.).r*9.;
    VERTEX.y+=max(y,p.y-.12)-p.y+.113;
}
float capsule(vec2 p, vec2 a, vec2 b, float r){
    vec2 v=b-a;
    return length(p-a-v*clamp(dot(p-a,v)/dot(v,v),0.,1.))-r;
}
void fragment(){
    vec2 p=(UV-.5)*10.+vec2(1.41,-1.08);
    vec2 sun=vec2(.66,-.52);
    vec2 F=state.xy,S=vec2(-F.y,F.x);
    float reach=state.z;
    vec2 chest=sun*3.59*reach;
    float d=capsule(p-chest,-S*1.49,S*1.49,.778);
    for(int j=-1;j<=1;j+=2){
        vec2 z=S*float(j);
        d=min(d,capsule(p,.709*z,z*.69+sun*2.77*reach,.341));
        d=min(d,capsule(p,chest+1.38*z-F*.56,chest+1.38*z+F*2.85,.273));
    }
    ALBEDO=vec3(.055,.075,.091);
    float contact=1.-smoothstep(.1,2.14,length(p*vec2(1.05,.8)));
    ALPHA=max(contact*.62,(1.-smoothstep(-.27,.392,d))*.68);
}
