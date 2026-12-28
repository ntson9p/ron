shader_type spatial;
render_mode unshaded,blend_mix,depth_draw_never,cull_disabled;
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
uniform float clock;
uniform float power;
void fragment(){
    vec2 p=(UV-.5)*vec2(1070.,540.);
    float behind=240.-p.x;
    float y=abs(p.y);
    float t=clock;
    float n=texture(noise_tex,vec2(p.x+t*63.,p.y+sin(p.x*.04-t)*6.)*.00084).r;
    float mist=texture(noise_tex,vec2(p.x+t*35.,p.y)*.0035).r;
    float rim=abs(y-7.-behind*.237+9.*n+3.*mist);
    float bow=smoothstep(12.,99.,behind)*(1.-smoothstep(224.,767.,behind))*(1.-smoothstep(1.,7.+behind*.032,rim));
    float blades=smoothstep(412.,473.,behind)*(1.-smoothstep(506.,759.,behind))*(1.-smoothstep(15.,72.+67.*n,y));
    float froth=clamp((bow+blades*1.18)*(.29+.59*n+.63*mist),0.,1.);
    ALBEDO=mix(vec3(.13,.57,.69),vec3(.81,.931,.957),smoothstep(.06,1.,froth));
    ALPHA=froth*.83*smoothstep(0.,.74,power);
}
