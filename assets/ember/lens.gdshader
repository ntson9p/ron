shader_type canvas_item;
render_mode unshaded;
uniform sampler2D scene:hint_screen_texture,repeat_disable,filter_linear;
uniform sampler2D noise_tex:repeat_enable,filter_linear;
uniform vec4 pulse[4];
void fragment(){
    vec2 scale=SCREEN_PIXEL_SIZE;
    vec2 p=SCREEN_UV;
    vec2 shift=vec2(0.);
    for(int i=0;i<4;i++){
        vec4 hit=pulse[i];
        if(hit.z>0.){
            vec2 d=(p-hit.xy)/scale;
            float r=length(d)/hit.z;
            float t=hit.w;
            float edge=r-.44*(1.-exp(-7.*t));
            float ring=exp(-abs(edge)*85.)*exp(-7.*t);
            vec2 n=texture(noise_tex,(d+vec2(0.,t*54.))*.00019).xy-.5;
            shift+=normalize(d+vec2(.001))*ring*6.;
            shift+=n*exp(-r*r*26.)*exp(-t*1.75)*4.3;
        }
    }
    p+=shift*scale;
    vec3 c=texture(scene,p).rgb;
    vec2 u=vec2(2.,1.)*scale;
    vec2 v=vec2(-1.,2.)*scale;
    vec3 blur=(texture(scene,p+u).rgb+texture(scene,p-u).rgb+texture(scene,p+v).rgb+texture(scene,p-v).rgb)*.25;
    c=mix(c,blur,.07)+max(vec3(0.),blur-.82)*.25;
    float l=dot(c,vec3(.29,.61,.1));
    c=mix(c,vec3(l),.09);
    c=c*(1.03-.13*dot(SCREEN_UV-.5,SCREEN_UV-.5));
    c+=vec3(.016,.009,.017)*(1.-l);
    COLOR=vec4(c,1.);
}
