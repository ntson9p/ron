shader_type spatial;
render_mode unshaded,blend_mix,depth_draw_never,depth_test_disabled,cull_disabled;
uniform sampler2D field:filter_linear_mipmap,repeat_disable;
uniform sampler2D depth_tex:hint_depth_texture,filter_nearest,repeat_disable;
uniform vec2 center;
uniform vec2 field_size;
uniform float cover;
void fragment(){
    float z=textureLod(depth_tex,SCREEN_UV,0.).r;
    #if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    z=z*2.-1.;
    #endif
    vec4 p=INV_VIEW_MATRIX*INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,z,1.);
    // Also project onto elevated receivers, e.g. a ship or a tower.
    vec2 q=(p.xz-p.y*vec2(.98,-.185))/p.w;
    vec2 uv=(q-center)/field_size+.5;
    vec2 border=smoothstep(vec2(0.),vec2(.04),min(uv,1.-uv));
    float mask=textureLod(field,uv,1.15).b;
    ALBEDO=vec3(.024,.069,.135);
    ALPHA=mask*cover*border.x*border.y;
}
