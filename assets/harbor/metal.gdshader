shader_type spatial;
render_mode unshaded,cull_disabled;
uniform int role;
uniform bool shadow;
uniform sampler2D plate:source_color,filter_linear_mipmap,repeat_disable;
uniform float pitch;
uniform bool quay=false;
uniform sampler2D irradiance:filter_linear,repeat_disable;
varying vec3 light;
varying vec3 material_point;
varying vec2 projected;
vec2 turn(vec2 p,float a){
    float c=cos(a),s=sin(a);
    return mat2(vec2(c,s),vec2(-s,c))*p;
}
void vertex(){
    vec3 p=VERTEX;
    vec3 n=NORMAL;
    float k=UV.x;
    float phase=INSTANCE_CUSTOM.x*6.283185;
    float speed=INSTANCE_CUSTOM.y;
    float kick=INSTANCE_CUSTOM.z;
    if(role==0){
        float crouch=INSTANCE_CUSTOM.w*(1.-speed);
        float bob=.049*abs(sin(phase))*speed-.146*crouch;
        if(abs(k)>.48 && abs(k)<2.5){
            float cycle=phase+step(k,0.)*3.14159;
            float stride=.68*sin(cycle)*speed+.151*sign(k)*(1.-speed)+.49*crouch;
            float knee=-1.03*speed*pow(max(0.,cos(cycle)),2.)-.9*crouch;
            if(abs(k)>1.5){
                vec2 joint=vec2(.061,.444);
                p.xy=joint+turn(p.xy-joint,knee);
                n.xy=turn(n.xy,knee);
            }
            vec2 hip=vec2(0.,.796);
            p.xy=hip+turn(p.xy-hip,stride);
            p.y=max(.014,p.y+bob);
            n.xy=turn(n.xy,stride);
        }else{
            p.y+=bob+.023*sin(phase)*(1.-speed);
            p.x-=kick*.058;
            if(k>2.5 && k<3.5){
                p.xy=vec2(.15,1.28)+turn(p.xy-vec2(.15,1.28),-.25*speed+.04*sin(phase)+kick*.098);
                p.x-=kick*.113;
            }
        }
    }
    if(role==4){
        float cycle=phase+(abs(k)>1.5?.6:0.)+step(k,0.)*3.14159;
        if(abs(k)>.5){
            float swing=sin(cycle)*.62*speed;
            vec2 joint=vec2(.52*sign(abs(k)-1.5),.975);
            p.xy=joint+turn(p.xy-joint,swing);
            p.y+=speed*.14*max(0.,cos(cycle));
        }else p.y+=.057*speed*sin(2.*phase);
    }
    if(role==2 && p.x>1.08 && abs(p.z)<.2)p.x-=.26*kick;
    material_point=p;
    VERTEX=p;
    vec3 world=(MODEL_MATRIX*vec4(p,1.)).xyz;
    vec2 heading=quay?vec2(.98,-.185):vec2(.84,-.42);
    vec2 ground=world.xz-world.y*heading;
    projected=ground*vec2(1.,pitch)/vec2(1344.,756.);
    if(shadow){
        POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(ground.x,.11,ground.y,1.);
    }else{
        POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(world,1.);
        n=normalize(mat3(MODEL_MATRIX)*n);
        vec3 sun=normalize(vec3(heading.x,1.,heading.y));
        float lambert=max(0.,dot(n,sun));
        vec3 pigment=COLOR.rgb;
        if(role<3){
            if(pigment.b>pigment.r*1.4 || pigment.r>pigment.g*1.42 && pigment.r>.48 && pigment.g<.35)
                pigment=role==0?vec3(.326,.318,.194):vec3(.435,.417,.27);
            if(role==1 || role==2){
                float luma=dot(pigment,vec3(.31,.60,.09));
                pigment=vec3(1.015,.962,.699)*luma*.916;
            }
        }
        float gloss=pow(max(0.,dot(n,normalize(sun+vec3(0.,.556,.831)))),21.);
        vec3 amb=vec3(.448,.476,.515)+vec3(.124,.147,.16)*n.y;
        float ao=role==3?1.:.641+.359*smoothstep(.04,.85,p.y);
        if(role==2)ao=.85+.15*smoothstep(.0,.42,p.y);
        light=ao*(pigment*(amb+lambert*vec3(.925,.812,.652))+.081*gloss);
        light+=vec3(.069,.048,.027)*smoothstep(.89,.97,lambert);
    }
}
float hash(vec3 q){
    q=fract(q*.1031);
    q+=dot(q,q.zyx+31.32);
    return fract((q.x+q.y)*q.z);
}
void fragment(){
    if(shadow){
        vec3 base=texture(plate,projected).rgb;
        if(quay)base*=mix(.61,1.,texture(irradiance,projected).r);
        ALBEDO=mix(base,vec3(.08,.083,.091),role==3?.398:.55);
    }else{
        vec3 v=material_point;
        float grime=hash(floor(v*11.));
        float paint=hash(floor(v*3.3));
        ALBEDO=light*(.87+.105*grime+.15*paint);
        if(quay&&role!=3)ALBEDO*=mix(vec3(.64,.703,.8),vec3(1.),texture(irradiance,projected).r);
    }
}
