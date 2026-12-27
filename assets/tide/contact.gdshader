shader_type spatial;
render_mode unshaded,cull_disabled,blend_mix,depth_draw_never;
void fragment(){
    ALBEDO=vec3(.091,.064,.041);
    ALPHA=(1.-smoothstep(.28,.495,length(UV-.5)))*.55;
}
