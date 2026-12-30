// Heights in an orthographic view along the baked sunlight direction.
// R is the original surface, G is the surviving one. Compare heights
// before filtering to soften edges without blurring unrelated floors.
uniform bool live_sun = false;
uniform sampler2D sun_height : filter_nearest, repeat_disable;
vec2 ray_sun(vec3 p) {
    vec2 q = p.xz + vec2(-.98,.185) * p.y + vec2(160.,48.);
    vec2 base = floor(q);
    vec2 weight = fract(q);
    vec2 uv = (base + .5) / 1536.;
    vec2 dx = vec2(1./1536.,0.);
    vec2 z = vec2(p.y + 1.46);
    vec2 a = step(texture(sun_height,uv).rg * 204.,z);
    vec2 b = step(texture(sun_height,uv + dx).rg * 204.,z);
    vec2 c = step(texture(sun_height,uv + dx.yx).rg * 204.,z);
    vec2 d = step(texture(sun_height,uv + dx + dx.yx).rg * 204.,z);
    return mix(mix(a,b,weight.x),mix(c,d,weight.x),weight.y);
}
