shader_type canvas_item;
render_mode unshaded,blend_disabled;
uniform sampler2D image:hint_screen_texture,repeat_disable,filter_linear;
uniform bool grade;
uniform bool bloom;
uniform bool vignette;
uniform bool sunset;
void fragment(){
    vec2 uv=SCREEN_UV;
    vec3 rgb=textureLod(image,uv,0.).rgb;
    if(bloom){
        vec3 falloff=vec3(0.);
        for(int i=0;i<9;i++){
            float a=float(i)*2.4;
            vec3 t=textureLod(image,uv+SCREEN_PIXEL_SIZE*vec2(cos(a),sin(a))*(1.2+float(i)*.81),0.).rgb;
            falloff+=t*smoothstep(.66,.98,dot(t,vec3(.48,.38,.14)));
        }
        rgb+=falloff*.046*(1.-rgb*.67);
    }
    if(grade){
        rgb=(rgb-.41)*1.046+.425;
        rgb+=vec3(.005,.02,.041)*(1.-smoothstep(.01,.37,rgb.r));
        rgb=mix(vec3(dot(rgb,vec3(.229,.67,.101))),rgb,1.045);
    }
    if(sunset){
        vec3 warm=rgb*vec3(1.19,.89,.68)+vec3(.048,-.015,.006);
        rgb=mix(rgb*vec3(.73,.774,1.)+vec3(.047,.024,.08),warm,smoothstep(.025,.65,rgb.g));
        rgb+=vec3(.137,.06,.019)*pow(uv.x*(1.-uv.y),2.);
    }
    if(vignette)rgb*=1.-.243*smoothstep(.13,.69,length(uv-.5));
    COLOR=vec4(rgb,1.);
}
