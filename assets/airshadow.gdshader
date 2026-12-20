shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never;
varying float density;
void vertex(){density=COLOR.a;}
void fragment(){
    vec2 p=vec2((UV.x-.5)*7.,abs(UV.y-.5)*7.);
    // Projected plan of the wing, fuselage, twin engines and horizontal stabilizer.
    float hull=length(vec2(p.x*.18,p.y))-.52;
    float wing=max(abs(p.x-.21+.51*p.y)-max(.34,1.08-.21*p.y),p.y-3.16);
    float engine=max(abs(p.x+.4)-1.33,abs(p.y-.89)-.26);
    float tail=max(abs(p.x+1.86+.46*p.y)-.4,p.y-1.49);
    float field=min(min(hull,wing),min(engine,tail));
    float softness=.10+.45*(1.-density);
    ALBEDO=vec3(.03,.07,.08);
    ALPHA=density*(1.-smoothstep(-softness,softness,field))*.54;
}
