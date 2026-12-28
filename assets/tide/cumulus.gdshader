shader_type spatial;
render_mode unshaded,blend_mix,depth_draw_never,cull_disabled;
uniform sampler2D cloud:filter_linear_mipmap,repeat_disable;
uniform sampler2D wind:filter_linear,repeat_enable;
uniform float clock;
uniform float opacity;
uniform float seed;
uniform vec3 keep_clear;
varying vec2 location;
void vertex(){
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    location=vec2(p.x,p.z*.556361-p.y*.830941);
}
void fragment(){
    vec2 cell=UV*vec2(4.,2.)+seed;
    vec2 curl=vec2(texture(wind,cell*.013+vec2(.002,.0003)*clock).r,texture(wind,cell*.019-vec2(.0016,.0004)*clock).r)-.5;
    vec3 sample_cloud=texture(cloud,UV+curl*vec2(.012,.021)).rgb;
    vec3 c=mix(vec3(.494,.619,.743),vec3(1.09,1.055,.995),pow(sample_cloud.x,.83));
    float fade=smoothstep(keep_clear.z*.36,keep_clear.z,distance(location,keep_clear.xy));
    ALBEDO=c;
    ALPHA=opacity*mix(.15,1.,fade)*sample_cloud.g;
}
