shader_type spatial;
render_mode unshaded,cull_disabled,blend_mix,depth_draw_never;
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
uniform float clock;
uniform bool anchored;
void fragment(){
    vec2 p=(UV-.5)*vec2(2.61,.88);
    float along=.49-p.x;
    float b=abs(p.y);
    float wave=texture(noise_tex,vec2(p.x*1.1+clock*.088,p.y*1.1)).r;
    float ripple=texture(noise_tex,p*.37+vec2(.023*clock,.0)).r;
    float f=b+.023*wave+.026*ripple;
    float rim=1.-smoothstep(.008,.052,abs(f-.158*sqrt(max(.0,along))-.098*along));
    float trail=(1.-smoothstep(.011,.22,b))*smoothstep(.66,1.05,along)*wave;
    float wake=(rim*(.38+wave*.64)+trail)*smoothstep(.0,.11,along)*(1.-smoothstep(.77,1.78,along));
    if(anchored)wake*=.061;
    float dark=1.-smoothstep(.77,1.02,length((p-vec2(-.036,.017))*vec2(1.87,6.13)));
    float reflection=(1.-smoothstep(.24,1.,length((p-vec2(-.18,.022))*vec2(1.61,4.1))))*ripple;
    ALBEDO=mix(vec3(.007,.063,.078),vec3(.827,.964,.982),smoothstep(.0,.36,wake));
    ALPHA=clamp(wake*.83+dark*.71+reflection*.38,0.,.95);
}
