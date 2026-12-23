shader_type spatial;
render_mode unshaded, cull_disabled;
uniform sampler2D plate:source_color,filter_linear_mipmap,repeat_disable;
uniform sampler2D ruins:source_color,filter_linear_mipmap,repeat_disable;
uniform vec4 damage;
uniform float elapsed;
uniform vec2 projection;
varying vec2 map;
void vertex(){
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    map=vec2(p.x,dot(p.zy,projection));
}
float area(vec2 p,vec2 center,vec2 extent){
    vec2 d=abs(p-center)-extent;
    return 1.-smoothstep(-6.,4.,max(d.x,d.y));
}
float grain(vec2 p){
    vec3 q=fract(p.xyx*vec3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
void fragment(){
    vec2 uv=map/vec2(1344.,756.);
    vec3 c=texture(plate,uv).rgb;
    if(map.y>438. && c.b>c.r+.07 && c.g>c.r+.06){
        vec2 flow=vec2(sin(uv.y*375.+elapsed*2.3+cos(uv.x*115.)),sin(uv.x*172.+elapsed*1.66+sin(uv.y*277.)));
        vec3 ripple=texture(plate,uv+flow*vec2(.00116,.001)).rgb;
        c=mix(c,ripple,smoothstep(.07,.225,c.b-c.r)*.88);
        c+=.061*max(0.,flow.y*flow.x);
    }
    if(dot(damage,damage)>0.){
        vec4 mask=vec4(area(map,vec2(94.,83.),vec2(95.,86.)),
                       area(map,vec2(178.,328.),vec2(117.,99.)),
                       area(map,vec2(770.,344.),vec2(96.,56.)),
                       area(map,vec2(1167.,513.),vec2(95.,102.)));
        c=mix(c,texture(ruins,uv).rgb,clamp(dot(mask,damage),0.,1.));
    }
    // The field in the source is paler and more olive than the bare plate.
    float l=dot(c,vec3(.29,.59,.12));
    float field=smoothstep(.08,.22,c.g-c.b)*smoothstep(-.06,.09,c.g-c.r+.1);
    c=mix(vec3(l),c,.856-.18*field);
    c*=vec3(.966,1.008,1.016)-vec3(.128,.086,.058)*field;
    c+=.046*(grain(floor(map*1.48))-.5);
    ALBEDO=c;
}
