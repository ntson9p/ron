shader_type spatial;
render_mode unshaded,blend_mix,cull_disabled,depth_draw_never;
varying float t;
varying float seed;
void vertex(){t=INSTANCE_CUSTOM.x;seed=INSTANCE_CUSTOM.y;}
void fragment(){
    vec2 q=2.*(UV-.5);
    float r=length(q);
    float crest=sin(r*21.8-t*4.+.58*sin(q.y*16.+seed)+.3*cos(q.x*25.));
    float v=(1.-smoothstep(.65,1.,r))*smoothstep(.28,.51,r);
    float alpha=v*pow(1.-t,1.54)*smoothstep(.0,.07,t);
    ALBEDO=mix(vec3(.014,.19,.23),vec3(.706,.92,.97),smoothstep(.0,.67,crest));
    ALPHA=alpha*(.18+.36*abs(crest))*(.44+.56*abs(q.y))*(.83+.17*cos(13.*q.x+seed));
}
