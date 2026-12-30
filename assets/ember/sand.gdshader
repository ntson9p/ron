shader_type spatial;
render_mode unshaded, cull_disabled;
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D land : filter_linear, repeat_disable;
uniform vec4 lights[5];
uniform vec4 scars[10];
varying vec3 wp;
varying vec3 wn;
void vertex(){
    wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    wn=mat3(MODEL_MATRIX)*NORMAL;
}
float sunlight(vec2 p,float y){
    return step(texture(land,p/2048.).r*255.,y);
}
float occluder(vec2 p,float h,float r){
    float f=texture(land,p/2048.).g*255.-h;
    return smoothstep(0.,r,f)*(1.-.42*smoothstep(r*3.,r*16.,f));
}
float hsh(vec2 p){
    return texture(noise_tex,fract(p*vec2(.3713,.1363))).r;
}
void fragment(){
    float k=round(UV.x);
    vec3 n=normalize(wn);
    vec3 p=wp;
    vec2 r=p.xz+vec2(192.,220.);
    vec3 sun=normalize(vec3(-.43,1.,-1.2));
    vec2 q=r+p.y*vec2(.43,1.2)+n.xz*.81;
    float b=p.y+1.87;
    vec2 o=vec2(1.03,.66);
    float direct=(sunlight(q,b)*2.+sunlight(q+o,b)+sunlight(q-o,b)+sunlight(q+vec2(-o.y,o.x),b)+sunlight(q+vec2(o.y,-o.x),b))/6.;
    // A wider penumbra is only needed far below the casting surface.
    float sep=texture(land,q/2048.).r*255.-p.y;
    if(sep>24.){
        vec2 d=vec2(o.y,-o.x)*min(3.,sep/35.);
        direct=mix(direct,(sunlight(q+d,b)+sunlight(q-d,b)+sunlight(q+2.*o,b)+sunlight(q-2.*o,b))*.25,.47);
    }
    vec2 center=r+2.*n.xz;
    float ao=0.;
    for(int i=0;i<4;i++){
        vec2 dir=vec2(float(i==0)-float(i==1),float(i==2)-float(i==3));
        ao+=occluder(center+dir*4.,p.y+1.,6.)*.063+occluder(center+dir*17.,p.y+1.,27.)*.052;
    }
    vec2 coord=vec2(dot(p.xz,vec2(.7331,.6802)),dot(p.xz,vec2(-.6802,.7331)));
    vec2 uv=abs(n.y)>.55?coord:vec2(dot(p.xz,vec2(n.z,-n.x)),p.y);
    vec4 tiny=texture(noise_tex,uv/603.);
    vec4 small=texture(noise_tex,uv/2703.);
    vec4 pattern=texture(noise_tex,uv/15532.);
    vec4 big=texture(noise_tex,uv/48132.);
    vec3 col=COLOR.rgb;
    float m=1.+dot(vec4(tiny.r,small.g,pattern.b,big.a)-.5,vec4(.14,.072,.066,.072));
    float soot=0.;
    if(k==1.){
        vec2 tracks=texture(land,r/2048.).bg;
        m+=.086*(big.g-.5)+.083*(small.a-.5)+.09*(tiny.g-.5)-tracks.x*.52;
        col=mix(vec3(.639,.517,.412),vec3(.836,.753,.614),.2+.63*big.r+.11*small.b);
    }
    for(int i=0;i<10;i++){
        vec4 scar=scars[i];
        vec3 delta=p-scar.xyz;
        float t=dot(delta,delta);
        if(t<3.*scar.w*scar.w){
            float x=sqrt(t)/scar.w+dot(vec3(tiny.b,small.g,pattern.r)-.5,vec3(.14,.33,.41));
            float burn=1.-smoothstep(.38,1.30,x);
            soot=max(soot,burn);
            if(k==1.){
                float edge=dot(normalize(delta.xz+vec2(.001)),vec2(.53,.85));
                m+=(.28-.22*edge)*exp(-abs(x-.83)*11.)-.59*exp(-abs(x-.59)*15.);
            }
        }
    }
    if(k==2.){
        vec2 tile=uv/12.;
        vec2 d=abs(fract(tile)-.5);
        float line=smoothstep(.39,.5,max(d.x,d.y));
        m+=.15*(hsh(floor(tile))-.5)-.13*line;
    }
    if(k==3.){
        vec2 tile=uv/vec2(9.,5.);
        tile.x+=mod(floor(tile.y),2.)*.5;
        vec2 d=abs(fract(tile)-.5);
        m+=.19*(hsh(floor(tile))-.5)-.26*smoothstep(.35,.5,max(d.x,d.y));
    }
    float lambert=max(0.,dot(n,sun));
    if(k==4.)lambert=abs(dot(n,sun));
    vec3 sky=vec3(.51,.485,.515)*(.96+.04*max(n.y,0.));
    vec3 lit=sky+vec3(.99,.916,.77)*lambert*direct;
    if(abs(n.y)<.67)lit+=vec3(.44,.38,.26)*(.57-.57*n.x);
    if(k==4.)lit+=vec3(.08,.13,.04);
    if(k==1.)lit*=vec3(.98,.965,.965);
    lit*=1.-min(.59,ao*.99);
    col=mix(col,vec3(.091,.062,.045)+.18*(small.g-.39)+col*.068,soot);
    vec3 result=col*m*lit;
    for(int i=0;i<5;i++){
        vec3 delta=lights[i].xyz-p;
        float d=dot(delta,delta);
        float power=lights[i].w/(1.+d*.000143);
        result+=power*vec3(1.,.69,.38)*(.27+col)*(.32+.68*max(0.,dot(n,normalize(delta))));
    }
    ALBEDO=max(vec3(0.),result);
}
