shader_type spatial;
render_mode unshaded,cull_disabled;

uniform sampler2D paint : source_color,filter_linear_mipmap,repeat_disable;
uniform sampler2D height_map : filter_nearest,repeat_disable;
uniform vec2 slope;
uniform float lift;
uniform float peak;
varying vec4 state;
varying float width;
void vertex(){
    width=length(MODEL_MATRIX[0].xyz);
    state=INSTANCE_CUSTOM;
    if(state.z>.5){
        // Only rasterize the slice and the maximum irregular cut on each side.
        UV.x=clamp((state.z-1.+UV.x)/7.+.06*(UV.x-.5),0.,1.);
        VERTEX.x=UV.x-.5;
    }
}
void fragment(){
    vec4 tex=texture(paint,UV);
    if(tex.a<.47)discard;
    if(state.z>.5){
        float cut=clamp(UV.x+.018*sin(UV.y*67.)+.009*cos(UV.y*149.),0.,.999);
        if(floor(cut*7.)!=round(state.z)-1.)discard;
    }
    float h=textureLod(height_map,UV,0.).r;
    if(state.x<.999 && h>peak*state.x)discard;
    // At fixed screen Y, moving along the eye ray increases world height
    // by sin(tilt) per metre. Recover the original Cycles hit along that ray.
    float rise=(lift+.5-UV.y)*width;
    float delta=(max(h*width,.026)-slope.y*rise)/slope.x;
    // Compatibility uses an orthographic [-1,1] clip range and reversed Z.
    DEPTH=clamp(FRAGCOORD.z+delta*PROJECTION_MATRIX[2][2]*.5,0.,1.);
    vec3 rgb=tex.rgb;
    // Keep masonry and tile relief legible after minification. Don't sharpen
    // across a cutout edge or a window onto the sky.
    if(width*fwidth(UV.y)<.048){
        vec4 soft=texture(paint,UV,1.5);
        rgb+=clamp(tex.rgb-soft.rgb,vec3(-.093),vec3(.093))*.51*smoothstep(.90,1.,soft.a);
    }
    rgb*=.83+.17*smoothstep(.0,.060,h);
    float ivy=smoothstep(.055,.24,rgb.g-rgb.r)*smoothstep(.065,.26,rgb.g-rgb.b);
    rgb*=1.-ivy*.27;
    ALBEDO=rgb*COLOR.rgb;
}
