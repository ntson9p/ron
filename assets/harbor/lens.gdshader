shader_type canvas_item;
render_mode unshaded,blend_disabled;
uniform sampler2D scene:hint_screen_texture,filter_linear,repeat_disable;
void fragment(){
    vec2 uv=SCREEN_UV;
    vec2 delta=SCREEN_PIXEL_SIZE*.72;
    vec3 a=texture(scene,uv).rgb;
    vec3 left=texture(scene,uv-delta).rgb;
    vec3 right=texture(scene,uv+delta).rgb;
    vec3 near_right=texture(scene,uv+vec2(delta.x,-delta.y)).rgb;
    vec3 far_left=texture(scene,uv-vec2(delta.x,-delta.y)).rgb;
    float edge=length(left-right)+length(near_right-far_left);
    vec3 mean=(left+right+near_right+far_left)*.25;
    float lum=dot(a,vec3(.28,.59,.13));
    vec3 color=mix(a,mean,.127+.48*smoothstep(.184,.879,edge));
    color+=vec3(.025,.017,.009)*(1.-lum);
    color*=vec3(1.,.994,.974);
    color=mix(color,vec3(.93,.864,.741),.015*SCREEN_UV.y);
    COLOR=vec4(color,1.);
}
