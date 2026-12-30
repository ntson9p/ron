shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
uniform sampler2D atlas : filter_linear, repeat_disable;
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform bool shade=false;
uniform bool masonry=false;
varying vec4 info;
varying vec4 earlier;
varying vec4 later;

// Match the impulse and mean buoyant rise in EmberBake. Map each
// in-between point back into BOTH neighbouring frames before mixing.
vec4 envelope(float frame){
    float age=frame*(.021+.0009*frame);
    float carry=age-(1.-exp(-2.6*age))/2.6;
    float growth=max(.025,1.-exp(-6.*age));
    float spread=.16*log(1.+1.25*carry);
    // Stretch the rising head about the impact point. Both the smoke
    // and its projected shadow retain a fixed pivot between samples.
    vec2 size=vec2(growth+spread,growth+.15*carry);
    vec2 base=shade?vec2(.5):vec2(.5,.72);
    return vec4(size,base);
}
vec4 frame_map(vec4 src,vec4 dst){
    vec2 scale=src.xy/dst.xy;
    return vec4(scale,src.zw-dst.zw*scale);
}
void vertex(){
    info=INSTANCE_CUSTOM;
    float i=min(62.,floor(info.x));
    vec4 current=envelope(info.x);
    earlier=frame_map(envelope(i),current);
    later=frame_map(envelope(i+1.),current);
    // Skip the empty margins of both atlases, retaining the original pivot.
    // Bounds include the neighbouring frame's motion and turbulent fringe.
    vec2 corner=shade?vec2(info.y<0. ? .12 : .26,.36):vec2(.14,0.);
    vec2 cropped=corner+UV*(shade?vec2(.62,.64):vec2(.72,.90));
    VERTEX.xy+=(cropped-UV)*vec2(1.,-1.);
    UV=cropped;
    if(!shade)VERTEX.z+=UV.y*.284*1.45;
}
vec4 sample_volume(float f,vec2 p){
    vec2 tile=vec2(mod(f,8.),floor(f*.125));
    vec4 v=texture(atlas,(tile+clamp(p,vec2(.005),vec2(.995)))*.125);
    return shade?vec4(0.,0.,0.,v.r):vec4(v.rgb*v.a,v.a);
}
vec4 interpolated(float i,vec2 p){
    return mix(sample_volume(i,p*earlier.xy+earlier.zw),
               sample_volume(i+1.,p*later.xy+later.zw),info.x-i);
}
void fragment(){
    vec2 p=UV;
    if(info.y<0.)p.x=1.-p.x;
    // Small turbulent scales ride up through the larger, simulated lobes.
    float age=info.x*(.021+.0009*info.x);
    vec2 flow=p+vec2(0.,.05*smoothstep(0.,.36,.72-p.y))*age;
    float contrast=0.;
    if(!shade){
        vec3 eddy=texture(noise_tex,flow*.087).rgb-.5;
        vec3 grit=texture(noise_tex,(flow+.004*eddy.xy)*.36).rgb-.5;
        vec3 fines=texture(noise_tex,(flow+.002*grit.yz)*1.07).rgb-.5;
        p+=.007*eddy.xy+.0046*grit.yz+.0025*fines.xz;
        contrast=dot(vec3(eddy.b,grit.r,fines.g),vec3(.33,.39,.33));
    }
    float i=min(62.,floor(info.x));
    vec4 v=interpolated(i,p);
    if(v.a<.004)discard;
    vec3 color=v.rgb/max(.001,v.a);
    if(shade){
        ALBEDO=vec3(.09,.047,.028);
        ALPHA=v.a*.62*info.w;
    }else{
        float m=dot(color,vec3(.29,.62,.09));
        vec2 gradient=vec2(.0029,.0024);
        vec4 near=interpolated(i,p-gradient);
        vec4 far_side=interpolated(i,p+gradient);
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
