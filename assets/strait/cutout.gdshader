shader_type spatial;
render_mode unshaded, cull_disabled;
uniform sampler2D sheet : source_color, filter_linear_mipmap, repeat_disable;
uniform bool plant=false;
uniform bool street=false;
varying float eastern;
varying vec4 tint;
varying vec2 tile;
varying float slice;
void vertex(){
    float k=round(INSTANCE_CUSTOM.x*5.);
    tile=vec2(mod(k,3.),floor(k/3.));
    tint=COLOR;
    eastern=INSTANCE_CUSTOM.w;
    slice=INSTANCE_CUSTOM.z;
    // The sloping lower corners recede into the ground plane. Keep the
    // projected sprite height unchanged while writing proper scene depth.
    if(!plant && !street){
        float back=abs(VERTEX.x)*.30;
        VERTEX.y-=back;
        VERTEX.z-=back;
    }
}
void fragment(){
    if(slice>.001){
        float j=floor(slice*10.+.5)-1.;
        float crack=(sin(UV.y*52.)+.62*sin(UV.y*151.))*.008;
        if(floor((UV.x+crack)*7.)!=j) discard;
    }
    vec2 uv=(tile+mix(vec2(.005),vec2(.995),UV))/vec2(3.,2.);
    if(street){
        vec2 a=vec2(0.),b=vec2(0.);
        if(tile.y<.5){
            if(tile.x<.5){ a=vec2(0.,4.); b=vec2(502.,489.); }
            else if(tile.x<1.5){ a=vec2(475.,4.); b=vec2(975.,480.); }
            else { a=vec2(964.,4.); b=vec2(1512.,450.); }
        }else{
            if(tile.x<.5){ a=vec2(0.,490.); b=vec2(487.,1020.); }
            else if(tile.x<1.5){ a=vec2(495.,514.); b=vec2(961.,1005.); }
            else { a=vec2(974.,454.); b=vec2(1532.,1010.); }
        }
        uv=mix(a,b,UV)/vec2(1536.,1024.);
    }
    vec4 pix=texture(sheet,uv);
    if(plant){
        // The foliage sheet contains pale partially transparent border pixels.
        if(pix.a<.865 || min(min(pix.r,pix.g),pix.b)>.70) discard;
        pix.rgb=max(vec3(0.),pix.rgb-(1.-smoothstep(.843,.963,pix.a))*.58);
    }else if(pix.a<.48) discard;
    if(!plant && !street && eastern>.5){
        float blue=smoothstep(.07,.29,pix.b-pix.r)*smoothstep(.0,.12,pix.b-pix.g);
        pix.rgb=mix(pix.rgb,vec3(pix.b*1.1,pix.g*.72,pix.r*.74),blue*.87);
    }
    ALBEDO=pix.rgb*tint.rgb;
}
