shader_type canvas_item;
render_mode unshaded,blend_disabled;
// The UI is composited after this pass and keeps its exact colors.
uniform sampler2D scene : hint_screen_texture,filter_linear,repeat_disable;
uniform float clock_time;
uniform vec2 focus;
uniform vec2 field;
void fragment(){
    vec2 uv=SCREEN_UV;
    vec2 step_size=SCREEN_PIXEL_SIZE*.64;
    vec3 c=texture(scene,uv).rgb;
    vec3 a=texture(scene,uv+step_size).rgb;
    vec3 b=texture(scene,uv-step_size).rgb;
    vec3 d=texture(scene,uv+step_size*vec2(1.,-1.)).rgb;
    vec3 e=texture(scene,uv+step_size*vec2(-1.,1.)).rgb;
    vec3 mean=(a+b+d+e)*.25;
    float edge=length((a-b)+(d-e))+.5*length(a+b-d-e);
    c=mix(c,mean,smoothstep(.13,.81,edge)*.53);
    vec2 terrain=(uv-.5)*field+focus;
    float x=terrain.x-.61*terrain.y-clock_time*.79;
    float clouds=sin(x*.15+sin(terrain.y*.098+clock_time*.05))+sin(x*.268+terrain.x*.064)*.49;
    float rays=smoothstep(.04,.94,sin(x*.78+.69*cos(x*2.62))*.54+.45);
    vec3 ambient=mix(vec3(.788,.86,.944),vec3(1.035,1.013,.984),smoothstep(-1.43,.22,clouds));
    vec2 o=uv-.5;
    vec3 graded=(c-.38)*1.081+.385;
    graded*=1.022-.315*dot(o,o);
    graded=graded*ambient+vec3(.018,.029,.046)*(1.-c.g);
    float mist=pow(1.-uv.y,3.)*.073+.052*max(0.,1.-uv.x-uv.y);
    graded+=mist*vec3(.78,.811,.84)+vec3(.047,.036,.021)*rays*max(0.,.82-uv.y)*max(0.,clouds);
    COLOR=vec4(graded,1.);
}
