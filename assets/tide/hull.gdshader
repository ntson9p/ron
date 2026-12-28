shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,blend_mix;
void fragment(){
    vec2 p=UV*2.-1.;
    float v=abs(p.y+.03);
    float width=.52-.43*smoothstep(.48,1.,p.x);
    float r=max(v-width,abs(p.x)-.846);
    float shade=1.-smoothstep(-.01,.19,r);
    ALBEDO=vec3(.003,.041,.062);
    ALPHA=shade*.76;
}
