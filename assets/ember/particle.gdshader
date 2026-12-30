shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled;
uniform sampler2D noise_tex:filter_linear_mipmap, repeat_enable;
varying vec4 spec;
void vertex(){spec=INSTANCE_CUSTOM;}
void fragment(){
    vec2 u=UV*2.-1.;
    vec2 q=u+spec.xx*203.;
    vec3 n=texture(noise_tex,q*.0063).rgb-.5;
    vec3 m=texture(noise_tex,(q.yx+n.xy*.055)*.023).rgb-.5;
    float d=length(u);
    float turb=n.r*.45+m.r*.29+(texture(noise_tex,q*.12).b-.5)*.15;
    float a=1.-smoothstep(.18,1.,d+turb);
    float k=n.b*.4+m.b*.34-u.y*.22-u.x*.18;
    ALBEDO=COLOR.rgb*(.91+k*spec.y);
    ALPHA=a*COLOR.a*(1.-smoothstep(.79,1.,d));
}
