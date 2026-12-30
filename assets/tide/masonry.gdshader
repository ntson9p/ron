shader_type spatial;
render_mode unshaded,cull_disabled;
#include "res://assets/tide/sun.gdshaderinc"
uniform sampler2D atlas:source_color,filter_linear_mipmap,repeat_disable;
uniform sampler2D lightmap:filter_linear,repeat_disable;
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
uniform float clock;
uniform bool moving;
uniform bool breaking;
uniform float fell_at;
uniform vec3 contact;
uniform vec4 blast_light;
varying float scorch;
vec3 spin(vec3 p0,vec3 axis,float angle){
    float c=cos(angle);
    return p0*c+cross(axis,p0)*sin(angle)+axis*dot(axis,p0)*(1.-c);
}
varying vec3 p;
varying vec3 pos;
varying vec3 n;
varying vec3 local_n;
void vertex(){
    p=VERTEX;
    scorch=0.;
    if(breaking){
        // Decode the cell index. This is the inverse of TideFracture.Lattice.
        float row=floor((UV2.x+256.)/512.);
        vec3 cell=vec3(UV2.x-row*512.,row,UV2.y);
        mat3 grid=mat3(vec3(1.,.08,.12),vec3(.27,1.,-.25),vec3(-.16,.11,1.));
        vec3 hub=inverse(grid)*((cell+.5)*vec3(15.,12.,15.));
        vec3 off=hub-contact;
        float d=length(off);
        vec3 h=fract(sin(vec3(dot(cell,vec3(17.,41.,5.)),dot(cell,vec3(3.,14.,81.)),dot(cell,vec3(11.,9.,63.))))*1587.36);
        float kick=1.-smoothstep(11.,51.,d);
        float elapsed=clock-fell_at;
        float wait=mix(.74+min(d*.003,.39)+h.y*.19+.0012*hub.y,.0005*d,kick);
        float t=max(0.,elapsed-wait);
        vec3 axis=normalize(h-.498);
        vec3 direction=normalize(off+axis*12.+vec3(0.,7.,0.));
        vec3 vel=direction*(mix(9.,34.,h.x)+kick*123.);
        vel.y=kick*(36.+65.*h.z)-16.;
        float gravity=96.;
        float start=max(0.,hub.y-3.);
        float end_time=(vel.y+sqrt(vel.y*vel.y+4.*gravity*start))/(2.*gravity);
        float flight=min(end_time,t);
        float bounce=min(.3,max(0.,t-end_time));
        float rot=(1.3+2.1*h.x+kick*5.)*(flight+bounce);
        vec3 offset=vel*vec3(.82,1.,.82)*flight;
        offset.y+=-gravity*flight*flight+33.*bounce*(.3-bounce);
        vec3 frag=spin(VERTEX-hub,axis,rot);
        float crush=smoothstep(end_time,end_time+.52,t);
        frag.y*=1.-crush*.58;
        VERTEX=hub+offset+frag;
        // Keep cut edges inside the intact shell until this cell detaches.
        if(COLOR.a>.99)VERTEX=mix(hub,VERTEX,smoothstep(.0,.041,t));
        VERTEX.y=max(.2,VERTEX.y)-smoothstep(2.35,3.35,elapsed)*37.;
        NORMAL=spin(NORMAL,axis,rot);
        scorch=clamp(kick*.67+smoothstep(0.,.75,t)*(.46+.46*h.y),0.,.96);
    }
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
    vec2 pass_sun=vec2(0.);
    if(live_sun && !breaking && !moving){
        pass_sun=ray_sun(pos+normal*.34);
        baked.r=mix(baked.r,pass_sun.y,abs(pass_sun.y-pass_sun.x));
    }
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
    }else if(k==20.){
        // Oxidized standing-seam copper. Lines follow the fall of each hip.
        float across=abs(dot(local_n.xz,vec2(.758362,-.651834)))>.22?grid.y:grid.x;
        float down=grid.x+grid.y-across;
        float strip=across/4.8;
        float seam=fract(strip);
        float sheet=noise_at(vec2(floor(strip),3.));
        float streak=noise_at(vec2(across*1.65,down*.12));
        paint=mix(paint,vec3(.127,.244,.212),.49);
        surf*=.78+.17*sheet+.24*streak+.16*mark;
        surf*=1.-.42*(1.-smoothstep(.0,.064,seam));
        surf+=vec3(.26)*(1.-smoothstep(.0,.04,abs(seam-.936)));
        glow+=vec3(.082,.113,.093)*shine*baked.r;
    }else if(k==21.){
        vec2 course=uv/vec2(7.8,3.33);
        course.x+=.5*mod(floor(course.y),2.);
        vec2 mortar=abs(fract(course)-.5);
        float joint=smoothstep(.46,.5,max(mortar.x,mortar.y));
        surf=vec3(.92+.15*noise_at(floor(course))-.17*joint+.10*stain);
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
    if(!breaking && UV2.y>1.9){
        float burn=UV2.x;
        float grit=noise_at((pos.xy+vec2(pos.z*.72,pos.z*.54))*.83);
        float crust=noise_at((pos.xy+vec2(-pos.z*.79,pos.z*.11))*.32);
        if(k>200.){
            float key=clamp(dot(normal,sun)*.96+normal.y*.26,0.,1.);
            float exposure=k>203.?.64:.29+.34*burn;
            color=paint*exposure*(.54+key+.47*grit+.24*crust);
            if(live_sun){
                float beam=pass_sun.y*max(0.,dot(normal,sun));
                float ambient_open=pass_sun.y*(1.-pass_sun.x);
                // Indirect skylight near the torn edge keeps partitions
                // readable even on the side facing away from the sun.
                vec2 pixel=(pos.xz+vec2(-.98,.185)*pos.y+vec2(160.5,48.5))/1536.;
                vec2 over=texture(sun_height,pixel).rg*204.;
                float opening=smoothstep(1.,10.,over.r-over.g);
                float bounce=opening*(1.-smoothstep(1.,24.,over.g-pos.y));
                vec3 ash=vec3(.058,.052,.044)*(.81+.61*grit);
                color=color*(.84+.29*pass_sun.y)+ash*(.52+ambient_open)
                    +(paint+.044)*vec3(1.02,.89,.68)*(.2*ambient_open+.95*beam)
                    +vec3(.118,.131,.145)*bounce*(.72+.35*normal.y+.22*grit);
            }
            if(k==204.)color+=vec3(.084,.067,.038)*smoothstep(.21,.47,grit);
        }else{
            float soot=smoothstep(.05,.67,burn+burn*(crust*.82+grit*.57));
            if(k==21.||k==20.)soot*=.64+.39*grit+.19*crust;
            vec3 cinder=vec3(.066,.053,.047)+vec3(.084,.079,.072)*(grit+.42*crust+lit);
            color=mix(color,cinder+color*.14,soot*.94);
            color+=vec3(.17,.09,.028)*smoothstep(.68,.95,burn)*max(.0,grit);
            if(k==21.&&burn>.02){
                float crack=abs(sin(uv.x*.39+uv.y*.27+1.34*sin(uv.y*.41+uv.x*.12)+.8*crust+.51*grit));
                color*=1.-.62*(1.-smoothstep(.004,.10,crack))*smoothstep(.12,.55,burn);
                color*=1.-.35*smoothstep(.21,.78,burn)*(.83+crust+grit);
            }
            if(k==1.&&burn>.015){
                // Hairline cracks run out into the surviving glass.
                vec2 pane=uv*vec2(.175,.112);
                float split=abs(sin(2.9*pane.x+1.6*pane.y+.61*sin(4.3*pane.y)+.24*grit));
                color+=vec3(.26,.31,.34)*(1.-smoothstep(.018,.091,split))*smoothstep(.04,.46,burn);
            }
        }
    }
    color=mix(color,color*vec3(.25,.21,.19)+vec3(.121,.101,.08)*(.78+.37*mark+.42*normal.y),scorch);
    vec3 light_path=blast_light.xyz-pos;
    float intensity=blast_light.w*max(0.,1.-length(light_path)/172.);
    color+=vec3(1.,.45,.12)*intensity*intensity*(.28+.72*max(0.,dot(normal,normalize(light_path))));
    ALBEDO=color+vec3(.011,.013,.013);
}
