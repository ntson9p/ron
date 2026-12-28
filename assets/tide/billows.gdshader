shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never;
uniform sampler2D fields:filter_linear_mipmap,repeat_disable;
uniform sampler2D noise_tex:filter_linear,repeat_enable;
varying vec4 shade;
varying vec4 gas;
void vertex(){
    shade=COLOR;
    gas=INSTANCE_CUSTOM;
}
void fragment(){
    vec2 p=UV;
    vec2 at=p*.23+gas.x*.178;
    float t=gas.z;
    vec2 shift=vec2(texture(noise_tex,at*.32+vec2(.0,t*.047)).r,texture(noise_tex,at*.41-vec2(.027*t,.0)).r)-.5;
    p+=shift*(.023+.009*gas.y);
    float detail=texture(noise_tex,p*.61+vec2(0.,t*.13)).r;
    vec4 field=texture(fields,vec2(p.x,(gas.x+clamp(p.y,.003,.997))/6.));
    vec3 soot=shade.rgb*(.48+field.x*.91+detail*.064);
    float heat=gas.y*(field.y*.72+.23*field.z+.106*detail);
    vec3 flame=mix(vec3(.18,.065,.028),vec3(.96,.245,.02),smoothstep(.32,.74,heat));
    flame=mix(flame,vec3(1.1,.61,.09),smoothstep(.74,.96,heat));
    flame=mix(flame,vec3(1.22,1.03,.65),smoothstep(.96,1.25,heat));
    ALBEDO=mix(soot,flame,smoothstep(.28,.67,heat));
    ALPHA=field.a*shade.a;
}
