shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
uniform sampler2D atlas : filter_linear, repeat_disable;
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform bool shade=false;
uniform bool masonry=false;
varying vec4 info;
void vertex(){
    info=INSTANCE_CUSTOM;
    if(!shade)VERTEX.z+=max(0.,UV.y-.716)*1.45;
}
vec4 sample_volume(float f,vec2 p){
    vec2 tile=vec2(mod(f,8.),floor(f*.125));
    vec4 v=texture(atlas,(tile+p)*.125);
    return shade?vec4(0.,0.,0.,v.r):vec4(v.rgb*v.a,v.a);
}
void fragment(){
    vec2 p=UV;
    if(info.y<0.)p.x=1.-p.x;
    // Small turbulent scales ride up through the larger, simulated lobes.
    vec2 flow=p+vec2(-.0017,.0036)*info.x;
    vec3 eddy=texture(noise_tex,flow*.087).rgb-.5;
    vec3 grit=texture(noise_tex,(flow+.004*eddy.xy)*.36).rgb-.5;
    vec3 fines=texture(noise_tex,(flow+.002*grit.yz)*1.07).rgb-.5;
    if(!shade)p+=.007*eddy.xy+.0046*grit.yz+.0025*fines.xz;
    p=clamp(p,vec2(.006),vec2(.994));
    float i=min(62.,floor(info.x));
    vec4 v=mix(sample_volume(i,p),sample_volume(i+1.,p),info.x-i);
    if(v.a<.004)discard;
    vec3 color=v.rgb/max(.001,v.a);
    if(shade){
        ALBEDO=vec3(.09,.047,.028);
        ALPHA=v.a*.62*info.w;
    }else{
        float m=dot(color,vec3(.29,.62,.09));
        float contrast=dot(vec3(eddy.b,grit.r,fines.g),vec3(.33,.39,.33));
        vec2 gradient=vec2(.0029,.0024);
        vec4 near=sample_volume(i,clamp(p-gradient,vec2(.006),vec2(.994)));
        vec4 far_side=sample_volume(i,clamp(p+gradient,vec2(.006),vec2(.994)));
        vec3 high=color-(near.rgb+far_side.rgb)/max(.001,near.a+far_side.a);
        color=max(color*(.88+contrast)+.46*high,vec3(.021));
        color+=vec3(1.,.86,.61)*max(0.,m-.35)*.39;
        color.gb=min(color.gb,color.rr);
        if(masonry)color*=vec3(.81,.71,.65);
        vec3 white=vec3(.68,.661,.628)+m*.64;
        color=mix(color,white,max(0.,info.z));
        if(info.z<0.)color*=1.+info.z;
        ALBEDO=color;
        ALPHA=clamp(v.a*(1.+(1.-v.a)*(.4+contrast*1.65)),0.,1.)*info.w;
    }
}
