shader_type spatial;
render_mode unshaded,cull_disabled;
varying vec3 n;
varying vec3 local;
uniform bool adversary;
uniform bool fighter;
float seam(float d,float w){
    float aa=max(.002,fwidth(d));
    return (1.-smoothstep(w,w+aa,abs(d)))*min(1.,w*3./aa);
}
void vertex(){
    n=normalize(mat3(MODEL_MATRIX)*NORMAL);
    local=VERTEX;
}
void fragment(){
    vec3 sun=normalize(vec3(.98,1.,-.185));
    vec3 view=normalize(INV_VIEW_MATRIX[2].xyz);
    vec3 normal=normalize(n);
    float kind=round(COLOR.a*255.);
    float spec=max(0.,dot(normal,normalize(view+sun)));
    float rim=pow(1.-abs(dot(normal,view)),3.);
    vec3 paint=COLOR.rgb;
    if(adversary&&paint.b>paint.r+.04&&kind>1.5)paint=paint.bgr*vec3(1.09,.91,.87);
    vec3 rgb=paint*(mix(vec3(.34,.39,.49),vec3(.61,.66,.71),normal.y*.5+.5)+max(0.,dot(normal,sun))*vec3(.73,.62,.48));
    if(kind<1.5){
        rgb+=vec3(.17,.31,.39)*smoothstep(-.45,.7,reflect(-view,normal).y)+.4*rim+pow(spec,25.);
    }else if(kind<2.5){
        rgb+=pow(spec,23.)*.33+rim*.087;
    }else if(kind>10.)rgb=paint*1.95;
    else{
        float hash=fract(sin(dot(floor(local.xy*2.4),vec2(11.29,43.14)))*1726.153);
        rgb*=.932+.125*hash;
        if(local.y>37.99&&local.y<38.16){
            vec2 p=local.xz;
            rgb*=.75+.25*smoothstep(0.,14.,length((p-vec2(-28.,40.))*vec2(.36,1.))-9.);
            float skid=abs(abs(p.y+17.+p.x*.138)-3.8);
            rgb*=1.-.43*(1.-smoothstep(.21,2.8,skid))*(1.-smoothstep(28.,69.,abs(p.x+129.)));
            rgb*=.94+.06*smoothstep(.0,.35,mod(p.x+.42,12.));
        }
    }
    if(fighter&&kind>1.5&&kind<2.5){
        vec2 p=vec2(local.x,abs(local.z));
        float grain=fract(sin(dot(floor(p*54.),vec2(19.2,87.71)))*971.335);
        float joints=seam(fract((p.x+.16*p.y)/1.63)-.5,.006);
        float edges=seam(p.y-.875,.018)+seam(p.y-1.83,.019);
        float flap=seam(p.x-.41*p.y+6.22,.027)*step(2.56,p.y);
        float hatch=seam(length((p-vec2(-1.62,1.04))*vec2(.73,1.))-.41,.022);
        float rivets=seam(p.y-.956,.018)*step(.65,fract(p.x*6.));
        rgb*=.852+.071*grain-.108*joints-.144*edges-.29*flap-.22*hatch-.19*rivets;
        rgb+=.024*cos(p.x*1.56+sin(p.y*4.));
        if(p.y>3.65&&local.y>.08){
            float mark=length(p-vec2(-2.82,4.96));
            rgb=mix(rgb,vec3(.23,.31,.386),1.-smoothstep(.39,.42,mark));
            rgb=mix(rgb,vec3(.79,.84,.83),1.-smoothstep(.27,.29,mark));
            rgb=mix(rgb,adversary?vec3(.78,.24,.13):vec3(.22,.32,.45),1.-smoothstep(.16,.18,mark));
        }
    }
    ALBEDO=rgb;
}
