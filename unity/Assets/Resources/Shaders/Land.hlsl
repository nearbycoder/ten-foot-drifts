#ifndef TF_LAND_INCLUDED
#define TF_LAND_INCLUDED
// The floor of the county and the loose snow on it. Owner: LandView.cs. One surface, lifted in the vertex shader, painted per pixel.
#include "Tenfoot.hlsl"
float4 _LandC;                                   // xz where the detail is, z where a ring starts to melt into the next one, w where it has (in cells)
float4 _LandMark[12], _LandMarkK[12]; int _LandMarkN; // words on the road: xz, direction; what
float4 _LandLake;                                // middle and radii of the lake

// ---------------------------------------------------------------- shape
/// The hills beyond the edge of the map: nobody goes there, everybody sees them.
float Hills(float2 xz, out float far)
{
    float2 q = xz-clamp(xz, 0, TF_SIZE); far = length(q); if (far <= 0) return 0;
    float a = smoothstep(0, 620, far), n = Noise4L(xz*.00041+.13, 0).r, m = Noise4L(xz*.0013+.7, 0).b, f = Noise4L(xz*.0052, 0).g; return a*(28+330*smoothstep(.32, .78, n)+70*m*a)+(f-.5)*26*saturate(far*.01);
}
/// Snow a blade or an avalanche has moved lies in clods.
float Clods(float2 xz, float2 s) { float k = saturate(s.y*2.4)*saturate((s.x-.10)*2.2); if (k <= 0 || s.y > .52) return 0; float2 n = Noise4L(xz*.137, 0).gr, m = Noise4L(xz*.41+.37, 0).gb; return k*((n.x-.5)*.30+(m.x-.5)*.17); }
float LandH(float2 xz, out float3 info)
{
    float far, hills = Hills(xz, far); float2 g = GroundRaw(xz), s = SnowAt(xz); info = float3(g.y*_TF_Pack, far, s.x);
    // a cut wall is steeper than the grid is fine: between its corners it would stand in steps. Look at the neighbours and it runs straight
    [branch] if (s.x > .06) { const float o = .20; float m = (SnowAt(xz+float2(o, o)).x+SnowAt(xz+float2(-o, o)).x+SnowAt(xz+float2(o, -o)).x+SnowAt(xz-float2(o, o)).x)*.25; s.x = lerp(s.x, m, smoothstep(.06, .24, s.x)*.9); }
    return g.x+g.y*_TF_Pack+s.x+Clods(xz, s)+hills;
}
struct LandIn { float4 pos : POSITION; };
/// Where a corner of the grid stands. Towards the rim of its ring every second corner slides into its neighbour, so the rings meet without a crack or a jump.
float3 LandPos(float4 v, out float3 info)
{
    float s = UNITY_MATRIX_M._m00; float2 w = mul(UNITY_MATRIX_M, float4(v.x, 0, v.z, 1)).xz, d = abs(w-_LandC.xy)/s; float k = saturate((max(d.x, d.y)-_LandC.z)/max(_LandC.w-_LandC.z, 1)); w -= frac(v.xz*.5)*2*s*k; return float3(w.x, LandH(w, info), w.y);
}

// ---------------------------------------------------------------- reading the snow per pixel. k: 1 inside the near window, 0 outside
float NearK(float2 xz) { float2 e = min(xz-_TF_NearRect.xy, _TF_NearRect.zw-xz); return saturate(min(e.x, e.y)*.25); }
float2 Lying(float2 xz, float k)
{
    float2 s = 0; [branch] if (k < 1) s = SAMPLE_TEXTURE2D_LOD(_TF_SnowFar, sampler_TF_SnowFar, xz/TF_SIZE, 0).rg; [branch] if (k > 0) s = lerp(s, SAMPLE_TEXTURE2D_LOD(_TF_SnowNear, sampler_TF_SnowNear, xz/128.0, 0).rg, k); return s;
}
/// Slope of the snow, over a wider reach the further away it is, so nothing shimmers and no grid shows.
float2 Lean(float2 p, float k, float e)
{
    return float2(Lying(p+float2(e, 0), k).x-Lying(p-float2(e, 0), k).x, Lying(p+float2(0, e), k).x-Lying(p-float2(0, e), k).x)/(2*e);
}
float2 GroundLean(float2 xz) { half2 n = SAMPLE_TEXTURE2D_LOD(_TF_GroundN, sampler_TF_GroundN, xz/TF_SIZE, 0).rg*2-1; return -n/sqrt(max(1-dot(n, n), .02)); }
float2 HillLean(float2 xz) { float f, e = 14, h = Hills(xz, f); return float2(Hills(xz+float2(e, 0), f)-h, Hills(xz+float2(0, e), f)-h)/e; }

// ---------------------------------------------------------------- patterns with the gradient given, so they can sit inside branches
Pattern Pat(int layer, float2 m, float2 dx, float2 dy)
{
    float k = 1/TF_TILE[layer]; float2 u = m*k; dx *= k; dy *= k; half4 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_TF_Surface, sampler_TF_Surface, u, layer, dx, dy), b = SAMPLE_TEXTURE2D_ARRAY_GRAD(_TF_Bump, sampler_TF_Bump, u, layer, dx, dy); half2 q = (b.xy*2-1)*TF_BUMP[layer]*TF_ON(2);
    Pattern o; o.mul = lerp(half3(1, 1, 1), a.rgb*2, TF_ON(1)); o.rough = lerp(.6, a.a, TF_ON(3)); o.ao = lerp(1, b.b, TF_ON(4)); o.height = b.a; o.bump = half3(q.x, 0, q.y); return o;
}
Pattern Mix2(Pattern a, Pattern b, half t) { a.mul = lerp(a.mul, b.mul, t); a.rough = lerp(a.rough, b.rough, t); a.ao = lerp(a.ao, b.ao, t); a.height = lerp(a.height, b.height, t); a.bump = lerp(a.bump, b.bump, t); return a; }
/// The same without the wallpaper look: the picture is shifted about by a slow noise, two shifts at a time.
Pattern PatWild(int layer, float2 m, float2 dx, float2 dy, half n)
{
    #if defined(_LOW)
    return Pat(layer, m, dx, dy);
    #else
    float l = n*9, i = floor(l); half f = (half)frac(l); float2 o1 = frac(sin(i*float2(127.1, 311.7))*43.5)*TF_TILE[layer], o2 = frac(sin((i+1)*float2(127.1, 311.7))*43.5)*TF_TILE[layer]; half t = smoothstep(.30, .70, f);
    [branch] if (t <= 0) return Pat(layer, m+o1, dx, dy); [branch] if (t >= 1) return Pat(layer, m+o2, dx, dy); Pattern a = Pat(layer, m+o1, dx, dy), b = Pat(layer, m+o2, dx, dy); t = saturate((t-.5+(b.height-a.height)*.6)*3+.5); return Mix2(a, b, t);
    #endif
}
/// On anything steep: along the two walls and from above.
Pattern PatTri(int layer, float3 p, half3 n, float3 dx, float3 dy)
{
    half3 w = abs(n); w *= w; w *= w; w = saturate(w/(w.x+w.y+w.z)-.08); w /= w.x+w.y+w.z; Pattern o = PatternZero(); o.mul = 0; o.rough = o.ao = o.height = 0;
    [branch] if (w.x > 0) { Pattern q = Pat(layer, p.zy, dx.zy, dy.zy); o.mul += q.mul*w.x; o.rough += q.rough*w.x; o.ao += q.ao*w.x; o.height += q.height*w.x; o.bump += half3(0, q.bump.z, q.bump.x)*w.x; }
    [branch] if (w.y > 0) { Pattern q = Pat(layer, p.xz, dx.xz, dy.xz); o.mul += q.mul*w.y; o.rough += q.rough*w.y; o.ao += q.ao*w.y; o.height += q.height*w.y; o.bump += half3(q.bump.x, 0, q.bump.z)*w.y; }
    [branch] if (w.z > 0) { Pattern q = Pat(layer, p.xy, dx.xy, dy.xy); o.mul += q.mul*w.z; o.rough += q.rough*w.z; o.ao += q.ao*w.z; o.height += q.height*w.z; o.bump += half3(q.bump.x, q.bump.z, 0)*w.z; }
    return o;
}

// ---------------------------------------------------------------- lines of paint
/// A stripe: 1 inside, soft by a pixel. d distance from its middle, h half its width, w size of a pixel there.
half Stripe(float d, float h, float w) { w = max(w, .004); return (half)(saturate((h-abs(d))/w+.5)*saturate(2*h/w+.15)); }
float Seg(float2 p, float2 a, float2 b) { float2 q = p-a, e = b-a; return length(q-e*saturate(dot(q, e)/dot(e, e))); }
/// 0: "20" in a ring. 1: SLOW. p in metres, x to the right as you drive, y ahead. Long, because it is read from low down.
half RoadWord(float2 p, float kind, float w)
{
    if (kind < .5)
    {
        p.y /= 1.75; float r = length(p); half ring = Stripe(r-.86, .085, w); float2 q = p-float2(.30, 0); float2 z = abs(q)-float2(.0, .17); float o = length(float2(q.x, max(z.y, 0)))-.20; half c = Stripe(o, .055, w);
        q = p+float2(.32, 0); float2 a = q-float2(0, .17); float arc = a.y > -.02 || a.x > .12 ? abs(length(a)-.20) : 9; float t = min(arc, min(Seg(q, float2(.17, .07), float2(-.20, -.37)), Seg(q, float2(-.20, -.37), float2(.22, -.37)))); return max(max(ring, c), Stripe(t, .055, w));
    }
    p.y /= 2.6; const float h = .055; float x = p.x+1.02; float s = 9;
    { float2 q = float2(x-.22, p.y); float up = abs(length(q-float2(0, .17))-.17), lo = abs(length(q+float2(0, .17))-.17); if (q.x > 0 && q.y < .19) up = 9; if (q.x < 0 && q.y > -.19) lo = 9; s = min(up, lo); }
    x -= .56; s = min(s, min(Seg(float2(x, p.y), float2(.06, .34), float2(.06, -.34)), Seg(float2(x, p.y), float2(.06, -.34), float2(.36, -.34)))); x -= .48;
    { float2 q = float2(x-.22, p.y); s = min(s, abs(length(float2(q.x, max(abs(q.y)-.14, 0)))-.20)); } x -= .54;
    s = min(s, min(min(Seg(float2(x, p.y), float2(0, .34), float2(.14, -.34)), Seg(float2(x, p.y), float2(.14, -.34), float2(.27, .20))), min(Seg(float2(x, p.y), float2(.27, .20), float2(.40, -.34)), Seg(float2(x, p.y), float2(.40, -.34), float2(.54, .34))))); return Stripe(s, h, w);
}

// ---------------------------------------------------------------- glints
/// Crystals that happen to face the right way: a grain of a given size every so often, lit only while the light, the grain and the eye agree.
half GlintLayer(float2 p, float size, half3 h)
{
    float2 q = p/size, c = floor(q); c -= floor(c/997)*997; float a = Hash12(c+.5), b = Hash12(c+37.7), d = Hash12(c+91.3); float2 f = frac(q)-.5-(float2(a, b)-.5)*.6; half disc = (half)saturate(1.25-length(f)*5); half3 g = half3(a*2-1, .55+.7*d, b*2-1); g *= rsqrt(max(dot(g, g), 1e-3)); half k = saturate(dot(g, h)); k *= k; k *= k; k *= k; k *= k; k *= k; k *= k; return disc*k*(.4+d);
}
half Glints(float2 p, half3 h, float px)
{
    float l = log2(max(px*2.6, .011)/.011), i = floor(l), s = .011*exp2(i); half f = (half)(l-i); half g = GlintLayer(p, s*2, h)*f;
    #if !defined(_LOW)
    g += GlintLayer(p, s, h)*(1-f);
    #endif
    return g;
}
#endif
