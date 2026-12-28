shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, fog_disabled;
uniform sampler2D frame_tex:hint_screen_texture,repeat_disable,filter_linear;
uniform sampler2D z_tex:hint_depth_texture,repeat_disable,filter_nearest;
uniform float plane;
uniform float extent;
void vertex(){POSITION=vec4(VERTEX.xy,1.,1.);}
void fragment(){
    vec2 uv=SCREEN_UV;
    float depth=texture(z_tex,uv).r;
    float z=depth;
    #if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    z=z*2.-1.;
    #endif
    vec4 pos=INV_PROJECTION_MATRIX*vec4(uv*2.-1.,z,1.);
    float delta=abs(-pos.z/pos.w-plane)/extent;
    float coc=smoothstep(.23,.72,delta);
    vec3 col=textureLod(frame_tex,uv,0.).rgb;
    if(coc>.02){
        vec2 d=vec2(1./VIEWPORT_SIZE.x,1./VIEWPORT_SIZE.y)*(coc*2.48+.33);
        for(int i=0;i<10;i++){
            float a=float(i)*2.39996;
            vec2 r=vec2(cos(a),sin(a))*sqrt((float(i)+.72)/10.);
            col+=textureLod(frame_tex,uv+r*d,0.).rgb;
        }
        col/=11.;
    }
    ALBEDO=col;
    ALPHA=1.;
}
