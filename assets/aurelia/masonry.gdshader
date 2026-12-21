shader_type spatial;
render_mode unshaded,cull_disabled;
uniform sampler2D atlas:source_color,filter_linear_mipmap,repeat_disable;
varying vec3 local;
varying vec3 norm;
void vertex(){local=VERTEX;norm=NORMAL;}
void fragment(){
    bool level=abs(norm.y)>.82;
    vec2 q=level?local.xz:vec2(abs(norm.x)>.6?local.z:local.x,local.y*1.28);
    q*=.135;
    vec2 uv=.025+.95*(1.-abs(fract(q*.5)*2.-1.));
    vec3 stone=texture(atlas,(vec2(2.,0.)+uv)/vec2(3.,2.)).rgb;
    vec3 tint=COLOR.rgb;
    vec3 material=stone*tint*1.47;
    float lit=level?1.13:(norm.z>0.?.92:.61);
    if(!level)material*=.63+.37*smoothstep(.15,1.9,local.y);
    ALBEDO=material*lit;
}
