shader_type canvas_item;
render_mode unshaded,blend_disabled;
uniform sampler2D scene : hint_screen_texture,filter_linear,repeat_disable;
uniform float clock_time;
uniform vec2 focus;
uniform vec2 field;
uniform bool economy;
void fragment(){
    vec2 uv=SCREEN_UV;
    vec3 c=texture(scene,uv).rgb;
    if(!economy){
        vec2 s=SCREEN_PIXEL_SIZE*.63;
        vec3 a=texture(scene,uv+s).rgb;
        vec3 b=texture(scene,uv-s).rgb;
        vec3 d=texture(scene,uv+vec2(s.x,-s.y)).rgb;
        vec3 e=texture(scene,uv-vec2(s.x,-s.y)).rgb;
        vec3 m=(a+b+d+e)*.25;
        c=mix(c,m,.43*smoothstep(.31,1.23,length(a-b)+length(d-e)));
    }
    vec2 p=(uv-.5)*field+focus;
    float cloud=sin(p.x*.097+p.y*.092-clock_time*.21)+sin(p.y*.15-p.x*.18-clock_time*.13)*.49;
    float sun=smoothstep(-1.33,.82,cloud);
    float lum=dot(c,vec3(.245,.652,.103));
    float greens=smoothstep(.022,.149,c.g-c.b)*smoothstep(-.067,.13,c.g-c.r);
    float earth=smoothstep(.03,.18,c.r-c.b)*smoothstep(-.05,.21,c.g-c.b);
    float water=smoothstep(.032,.243,c.b-c.r)*smoothstep(.02,.29,c.g-c.r);
    // Restrained foliage and mineral hues under a cool sky.
    c=mix(vec3(lum),c,.82-.28*greens-.18*earth-.35*water);
    c*=1.-.15*greens-.12*earth-.14*water;
    c+=vec3(-.012,.007,.009)*greens;
    c*=mix(vec3(.827,.875,.953),vec3(1.055,1.032,.986),sun);
    vec2 o=uv-.5;
    c=(c-.42)*1.101+.413;
    c=mix(c,vec3(.49,.583,.645),(.062+.086*pow(1.-uv.y,3.))*(1.-.47*lum));
    c*=1.023-.41*dot(o,o);
    COLOR=vec4(c,1.);
}
