shader_type spatial;
render_mode unshaded,cull_disabled;
varying vec3 diffuse;
vec2 turn(vec2 p,float a){
    float c=cos(a),s=sin(a);
    return mat2(vec2(c,s),vec2(-s,c))*p;
}
void vertex(){
    float k=UV.x;
    float phase=INSTANCE_CUSTOM.x*6.283185;
    float speed=INSTANCE_CUSTOM.y;
    float kick=INSTANCE_CUSTOM.z;
    float crouch=INSTANCE_CUSTOM.w*(1.-speed);
    vec3 p=VERTEX; vec3 n=NORMAL;
    float hop=.041*abs(sin(phase))*speed-.172*crouch;
    if(abs(k)>.48 && abs(k)<2.5){
        float cycle=phase+step(k,0.)*3.14159;
        float stride=.64*sin(cycle)*speed+.112*sign(k)*(1.-speed)+.51*crouch;
        float knee=-.975*speed*pow(max(0.,cos(cycle)),2.)-.9*crouch;
        vec2 hip=vec2(0.,.796);
        if(abs(k)>1.5){
            vec2 joint=vec2(.061,.444);
            p.xy=joint+turn(p.xy-joint,knee);
            n.xy=turn(n.xy,knee);
        }
        p.xy=hip+turn(p.xy-hip,stride);
        p.y+=hop;
        p.y=max(.015,p.y);
        n.xy=turn(n.xy,stride);
    }else{
        float breath=.018*sin(phase*1.17)*(1.-speed);
        p.y+=hop+breath;
        p.x-=kick*.046;
        if(k>2.5 && k<3.5){
            p.xy=vec2(.15,1.28)+turn(p.xy-vec2(.15,1.28),-.19*speed+.044*sin(phase)+kick*.092);
            p.x-=kick*.124;
        }else if(k>3.5){ p.x+=.019*cos(phase)-kick*.033; }
    }
    VERTEX=p;
    n=normalize(mat3(MODEL_MATRIX)*n);
    float sun=max(0.,dot(n,normalize(vec3(-.8,1.,.57))));
    float edge=pow(max(0.,dot(n,normalize(vec3(-.58,1.,1.17)))),8.);
    diffuse=COLOR.rgb*(vec3(.58,.64,.75)+sun*vec3(.77,.68,.55))+.141*edge;
    diffuse*=.63+.37*smoothstep(.0,.74,p.y);
}
void fragment(){ ALBEDO=diffuse; }
