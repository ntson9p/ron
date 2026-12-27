shader_type spatial;
render_mode unshaded,cull_disabled;
uniform sampler2D atlas:source_color,filter_linear_mipmap,repeat_disable;
uniform sampler2D lightmap:filter_linear,repeat_disable;
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
uniform float clock;
uniform bool moving;
varying vec3 p;
varying vec3 pos;
varying vec3 n;
varying vec3 local_n;
void vertex(){
    p=VERTEX;
    if(abs(COLOR.a*255.-11.)<.35){
        VERTEX.z+=sin(clock*4.+VERTEX.x*.395)*.847;
        VERTEX.y+=cos(clock*4.+VERTEX.x*.435)*.626;
    }
    if(abs(COLOR.a*255.-16.)<.35)VERTEX.z+=.43*sin(clock*1.79+VERTEX.x*.13);
    pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    n=mat3(MODEL_MATRIX)*NORMAL;
    local_n=NORMAL;
}
float noise_at(vec2 coords){return texture(noise_tex,coords/256.).r-.5;}
vec3 tile(vec2 cell,vec2 uv){
    vec2 mirrored=1.-abs(fract(uv*.5)*2.-1.);
    return textureGrad(atlas,(cell+.027+mirrored*.946)/3.,dFdx(uv)*.314,dFdy(uv)*.314).rgb;
}
void fragment(){
    vec3 normal=normalize(n);
    vec3 wn=abs(normal);
    float k=round(COLOR.a*255.);
    vec2 uv=vec2(dot(p.xz,vec2(.758362,-.651834)),dot(p.xz,vec2(.651834,.758362)));
    vec2 grid=uv;
    if(wn.y<.72){
        uv=vec2(dot(p.xz,vec2(local_n.z,-local_n.x)),p.y);
    }else if(abs(dot(local_n.xz,vec2(.758362,-.651834)))>.2){
        uv=uv.yx;
    }
    vec3 sun=normalize(vec3(.98,1.,-.185));
    vec3 eye=normalize(INV_VIEW_MATRIX[2].xyz);
    vec2 baked=texture(lightmap,UV).rg;
    if(moving)baked=vec2(1.,.94);
    float lit=max(0.,dot(normal,sun))*baked.r;
    float sky=baked.g;
    float speck=noise_at(uv*1.41);
    float stain=noise_at(uv*vec2(.188,.061));
    float mark=noise_at(uv*.413);
    float shine=pow(max(0.,dot(normal,normalize(sun+eye))),21.);
    vec3 paint=COLOR.rgb;
    vec3 glow=vec3(0.);
    vec3 surf=vec3(1.);
    if(k==0.){
        vec3 stone=tile(vec2(1.,1.),uv/vec2(48.,26.));
        surf=vec3(.41)+vec3(.822,.93,1.16)*stone;
        surf*=1.-.196*smoothstep(.23,.56,stain+mark*.31);
    }else if(k==1.){
        float pane=noise_at(floor(uv/vec2(6.4,9.)));
        vec3 dir=reflect(-eye,normal);
        paint*=.6+pane*.32;
        paint+=vec3(.113,.19,.27)*clamp(dir.y+.77+p.y*.003+stain*.17,0.,1.);
        glow+=vec3(.069,.082,.09)*sky+pow(1.-abs(dot(normal,eye)),4.)*.22+shine*.31;
        if(pane>.418)paint+=vec3(.18,.125,.08);
    }else if(k==2.||k==10.){
        glow=vec3(1.,.868,.628)*shine*baked.r*(k==10.?.73:.31);
        if(k==10.)glow+=vec3(.123,.071,.012);
    }else if(k==4.){
        surf=vec3(.425)+tile(vec2(2.,1.),uv/vec2(83.,54.))*vec3(1.,1.35,1.64);
    }else if(k==5.){
        surf=vec3(.42)+tile(vec2(1.,2.),uv/vec2(61.,44.))*vec3(.876,1.27,1.42);
    }else if(k==6.||k==9.){
        float tiles=dot(tile(vec2(0.,2.),uv/vec2(49.,36.)),vec3(.4,.4,.2));
        surf=vec3(.261+1.64*tiles);
    }else if(k==8.){
        vec3 leaves=tile(vec2(2.,2.),(p.xz+vec2(p.y*.64))/55.);
        surf=vec3(.25)+leaves*vec3(2.1,2.,2.6);
        lit=.194+.81*lit;
        sky=max(.36,sky);
    }else if(k==15.){
        float mosaic=noise_at(floor(uv*.65));
        surf*=.97+mosaic*.44;
        glow=vec3(.227,.348,.425)*shine;
    }else if(k==17.){
        vec3 stalk=tile(vec2(0.,0.),grid/vec2(87.,52.));
        surf*=.62+.84*stalk.g+.29*mark+.18*speck;
        lit*=.66;
    }else if(k==16.||k==7.||k==11.){
        lit=.291+.472*abs(dot(sun,normal));
        surf*=.95+.037*sin(p.y*1.6+p.x*.73);
        if(k==16.){
            surf*=.964+.05*sin(p.y*.42+.39*p.x);
            surf*=1.-.14*smoothstep(.24,.55,stain+speck*.33);
        }
    }
    float dirt=1.-smoothstep(.1,7.,pos.y+mark*2.);
    surf*=1.+.109*mark+.137*speck+.082*stain-.221*dirt;
    vec3 ambient=vec3(.804,.846,.947)*(.25+.44*sky+.092*normal.y);
    vec3 direct=vec3(.799,.728,.632)*lit*(1.+.31*(1.-wn.y));
    vec3 color=paint*surf*(ambient+direct)+glow;
    ALBEDO=color+vec3(.011,.013,.013);
}
