shader_type spatial;
render_mode unshaded,cull_disabled;
uniform sampler2D atlas : source_color,filter_linear_mipmap,repeat_disable;
uniform sampler2D mask : filter_linear,repeat_disable;
uniform sampler2D sea : source_color,filter_linear_mipmap,repeat_disable;
uniform float clock_time;
uniform bool economy;
vec2 mirror_uv(vec2 p){return .016+.968*(1.-abs(fract(p*.5)*2.-1.));}
vec3 sample_tile(vec2 p,vec2 cell){return texture(atlas,(cell+mirror_uv(p))/vec2(3.,2.),-.42).rgb;}
float caustic(vec2 q){return texture(sea,vec2(0.,.5)+.5*mirror_uv(q)).g;}
void fragment(){
    vec2 p=UV*176.-88.;
    vec4 m=texture(mask,UV);
    float b=COLOR.g*1.30;
    vec2 q=mat2(vec2(.895,.446),vec2(-.446,.895))*p;
    vec3 grass=sample_tile(p*.106+vec2(m.x*.024),vec2(0.));
    vec3 clay=sample_tile(q*.123,vec2(1.,0.));
    float n=grass.g-.43+.5*(clay.r-.59);
    float road=smoothstep(.04,.82,m.y-.55*n);
    float plaza=smoothstep(.16,.86,m.z-.63*n);
    vec3 soil=clay*vec3(1.14,1.10,1.04);
    vec3 turf=grass*vec3(.94,1.07,1.034)+vec3(.083,.084,.049);
    turf*=mix(vec3(.55,.72,.79),vec3(1.19,1.14,.99),smoothstep(.07,.87,m.x));
    if(!economy){
        float patch=sample_tile(q*.052,vec2(1.,1.)).r;
        turf*=.86+patch*.40;
    }
    if(m.a>.001){
        vec3 wheat=sample_tile(q*.077,vec2(0.,1.));
        wheat*=1.+.115*sin(q.x*4.+.18*sin(q.y*.72));
        turf=mix(turf,wheat,smoothstep(.02,.9,m.a-.39*n));
    }
    vec3 land=mix(turf,soil,max(road,plaza));
    if(m.z>.01){
        vec3 stone=sample_tile(q*.121,vec2(2.,0.));
        land=mix(land,stone*vec3(1.,.94,.91),plaza*.81);
    }
    land*=1.-.18*smoothstep(.45,.98,m.z);
    float t=clock_time;
    if(b<1.298){
        vec3 stones=sample_tile(p*.174,vec2(2.,1.));
        vec3 shore=mix(stones*vec3(.91,.89,.84),clay,.35);
        land=mix(shore,land,smoothstep(1.025,1.29,b+.14*n));
        if(b<1.065) {
            float wave=caustic(p*.058+vec2(t*.012,-t*.025));
            float flow=economy?wave:caustic(p.yx*.097+vec2(t*.031,.078*wave+t*.009));
            float foam=sin(p.y*5.2+p.x*.92-t*2.+flow*6.5);
            float noise=(wave*.43+flow*.57-.54);
            float d=b+.115*noise+.008*foam;
            vec3 river=mix(vec3(.042,.205,.304),vec3(.088,.56,.57),smoothstep(.05,.92,d));
            river+=vec3(.25,.51,.57)*noise;
            river+=vec3(.38,.52,.54)*smoothstep(.145,.35,noise+.028*foam);
            river+=vec3(.79,.85,.88)*smoothstep(.14,.31,noise+.14*foam)*smoothstep(.34,1.,sin(p.x*.53-p.y*.246+.6*wave));
            river=mix(river,stones*vec3(.87,1.22,1.09),smoothstep(.66,1.03,d)*.94);
            river+=smoothstep(.86,1.,d)*(.12+.095*foam+.16*flow);
            float z=clamp(round(p.y/29.),-1.,1.)*29.;
            float x=-.415*z+2.38*sin(.13*z)-1.52*sin(.21*z);
            float a=z==0.?.455:(z<0.?.15:.224);
            float under=abs((p.y-z)*cos(a)-(p.x-x)*sin(a)+1.44);
            river*=.49+.51*smoothstep(2.92,4.19,under);
            float v=(p.y-z)*cos(a)-(p.x-x)*sin(a);
            float u=(p.x-x)*cos(a)+(p.y-z)*sin(a);
            float pier=abs(fract((u+.32*foam)/7.)-.5);
            float reflect_zone=(1.-smoothstep(5.,7.,v)) * smoothstep(2.,4.,v+3.4*pier+.38*foam);
            river=mix(river,vec3(.51,.48,.365)+noise,reflect_zone*.37);
            land=mix(river,land,smoothstep(.973,1.022,d));
        }
    }
    ALBEDO=land*mix(.92+.08*COLOR.r/.78,COLOR.r/.78,smoothstep(.98,1.3,b));
}
