shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,blend_add;
varying vec4 color;
void vertex(){color=COLOR;}
void fragment(){
    float d=length(UV-.5)*2.;
    ALBEDO=color.rgb;
    ALPHA=(1.-smoothstep(.0,1.,d))*color.a*(.26+.74*exp(-7.*d*d));
}
