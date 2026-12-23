shader_type spatial;
render_mode unshaded,cull_disabled,blend_mix,depth_draw_never;
uniform sampler2D shade : filter_linear_mipmap,repeat_disable;
uniform float strength=1.;
uniform vec2 half_plan;
void fragment(){
    // The wall still occludes daylight along the dirt edge after demolition.
    vec2 edge=abs(UV2)-half_plan;
    float d=length(max(edge,vec2(0.)))+min(0.,max(edge.x,edge.y));
    float ground=.44*(1.-smoothstep(.0,.80,d))*smoothstep(-.024,.0,d);
    float seam=.41*(1.-smoothstep(-.25,.04,d))*strength;
    ALBEDO=vec3(.055,.074,.119);
    ALPHA=max(max(seam,ground),texture(shade,UV).r*strength);
}
