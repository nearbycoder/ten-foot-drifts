#ifndef TENFOOT_INCLUDED
#define TENFOOT_INCLUDED
// Shared by every shader in the game. Owner: the "look" agent. Names below are a contract: add, do not rename.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// ---------------------------------------------------------------- the county (set by LandView.cs)
Texture2D<float4> _TF_Ground;      // 1025 x 1025 RGFloat, point: R street level in metres, G metres of old packed snow. Texel (x,z) is the corner at x,z metres. Use GroundH.
TEXTURE2D(_TF_GroundN);            // 1024 x 1024 RGBA8 linear, bilinear, clamp: RG normal.xz*.5+.5 of the ground, B ambient occlusion baked from the terrain and buildings, A spare noise mask
Texture2D<float4> _TF_Surf;        // 1024 x 1024 RGBA8, point: R surface kind (County Surf, raw/255), G region, B road half width/16, A flags
TEXTURE2D(_TF_Road);               // 1024 x 1024 RGHalf bilinear: R signed metres across from the road's middle (99 = no road), G metres along
TEXTURE2D(_TF_SnowFar);            // 1024 x 1024 RGHalf bilinear, 1 m: R loose snow depth in metres, G state (0 virgin .. .5 churned, > .5 polished ice)
TEXTURE2D(_TF_SnowNear);           // 512 x 512 RGHalf bilinear, .25 m, wraps (toroidal): the same round the truck. Texel = world position / .25 mod 512
float4 _TF_NearRect;               // xz of the near window's low corner and high corner in metres (valid inside, blend out over the last 4 m)
TEXTURE2D(_TF_Climate);            // 128 x 128 RGBA8 bilinear over the county: R thaw 0..1, G life 0..1 (lights on, people home), B wetness, A spare
float _TF_Pack;                    // 1 the city is buried .. 0 it is not
SAMPLER(sampler_TF_GroundN); SAMPLER(sampler_TF_Road); SAMPLER(sampler_TF_SnowFar); SAMPLER(sampler_TF_SnowNear); SAMPLER(sampler_TF_Climate);
#define TF_SIZE 1024.0

// ---------------------------------------------------------------- light and air (set by Look.cs)
float4 _TF_SunDir;                 // to the sun or moon, w unused
half4 _TF_SunCol, _TF_SkyTop, _TF_SkyMid, _TF_SkyLow, _TF_GroundBounce, _TF_FogCol, _TF_ShadowTint, _TF_Glow; // Glow: the haze round the sun
float4 _TF_Fog;                    // x density, y height falloff, z base height, w start distance
float4 _TF_Lamp[24]; half4 _TF_LampCol[24]; int _TF_LampN; // nearest lamps, nearest first: xyz, range; rgb (flicker and fade already in it), w how much of a halo it has in the air
float4 _TF_Beam[4]; half4 _TF_BeamCol[2];  // headlights: [0] left lamp xyz,range [1] its direction, cos outer [2] right lamp [3] its direction, cos outer
float4 _TF_Wind;                   // xz direction * speed, w gust 0..1
float4 _TF_Time;                   // x seconds (keeps running in menus, stops with reduced motion where it should), y snowfall 0..1, z night 0..1, w aurora 0..1
float4 _TF_Truck;                  // xyz of the truck, w heading
float4 _TF_Lab;                    // reserved
half _TF_On[16];                   // graphics lab: 1 on, 0 off. 1 noise 2 normal 3 rough 4 ao 5 shadow 6 sss 7 mirror 8 caustic 9 rim 10 fog 11 bloom 12 aces
TEXTURE2D_ARRAY(_TF_Surface); TEXTURE2D_ARRAY(_TF_Bump); SAMPLER(sampler_TF_Surface); SAMPLER(sampler_TF_Bump); // 16 pattern layers, see models/MATERIALS.md
TEXTURE2D(_TF_Noise); SAMPLER(sampler_TF_Noise); TEXTURE2D(_TF_Sparkle); SAMPLER(sampler_TF_Sparkle);
TEXTURE2D(_TF_Mirror); SAMPLER(sampler_TF_Mirror); float4 _TF_MirrorOn; // planar reflection of the lake level: x on, y plane height

// ---------------------------------------------------------------- where the snow is
float2 GroundRaw(float2 xz)
{
    float2 p = clamp(xz, 0, TF_SIZE-.001); int2 i = int2(p); float2 f = p-i;
    float2 a = _TF_Ground.Load(int3(i, 0)).rg, b = _TF_Ground.Load(int3(i+int2(1, 0), 0)).rg, c = _TF_Ground.Load(int3(i+int2(0, 1), 0)).rg, d = _TF_Ground.Load(int3(i+int2(1, 1), 0)).rg;
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}
/// The floor in metres: street level plus the packed snow that is left.
float GroundH(float2 xz) { float2 g = GroundRaw(xz); return g.x+g.y*_TF_Pack; }
half4 ClimateAt(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_TF_Climate, sampler_TF_Climate, xz/TF_SIZE, 0); }
/// Loose snow: x depth in metres after the thaw has had its share, y state.
float2 SnowAt(float2 xz)
{
    float2 s = SAMPLE_TEXTURE2D_LOD(_TF_SnowFar, sampler_TF_SnowFar, xz/TF_SIZE, 0).rg; float2 e = min(xz-_TF_NearRect.xy, _TF_NearRect.zw-xz); float k = saturate(min(e.x, e.y)*.25);
    if (k > 0) s = lerp(s, SAMPLE_TEXTURE2D_LOD(_TF_SnowNear, sampler_TF_SnowNear, xz/128.0, 0).rg, k);
    s.x *= saturate(1-ClimateAt(xz).r*1.02); return s;
}

// ---------------------------------------------------------------- odds and ends
#define TF_ON(k) (_TF_On[k])
/// Noise picture, wraps: r broad fbm, g fine fbm, b ridges, a white. All 0..1 and .5 on average (b about .35). Half floats, so it can be stretched.
half4 Noise4(float2 uv) { return SAMPLE_TEXTURE2D(_TF_Noise, sampler_TF_Noise, uv); }
half4 Noise4L(float2 uv, float lod) { return SAMPLE_TEXTURE2D_LOD(_TF_Noise, sampler_TF_Noise, uv, lod); }
half3 ToLinear(half3 c) { return c*(c*(c*.305306011+.682171111)+.012522878); }
half Luma(half3 c) { return dot(c, half3(.2126, .7152, .0722)); }
half Hash12(float2 p) { float3 q = frac(p.xyx*.1031); q += dot(q, q.yzx+33.33); return frac((q.x+q.y)*q.z); }

// ---------------------------------------------------------------- sky and air
/// The rim of the sky: warm on the side of the sun, cool behind you. Without this one colour of haze lies over everything.
half3 Horizon(float2 d) { half k = (half)smoothstep(-.35, 1, dot(d, _TF_SunDir.xz)*rsqrt(max(dot(d, d)*dot(_TF_SunDir.xz, _TF_SunDir.xz), 1e-6))); return lerp(lerp(_TF_SkyMid.rgb, _TF_SkyLow.rgb, .30), _TF_SkyLow.rgb, k); }
/// The sky without clouds and discs: what reflections, haze and ambient light are made of.
half3 SkyColour(float3 d)
{
    float h = max(d.y, 0); half3 c = lerp(Horizon(d.xz), _TF_SkyMid.rgb, (half)(1-exp(-h*7))); c = lerp(c, _TF_SkyTop.rgb, (half)smoothstep(.06, .85, h)); float s = saturate(dot(d, _TF_SunDir.xyz)); float s2 = s*s, s8 = s2*s2; s8 *= s8;
    c += _TF_Glow.rgb*(half)(s8*.45*exp(-abs(d.y)*2.5)+pow(s, 48)*.6); return lerp(c, _TF_GroundBounce.rgb, (half)smoothstep(.02, -.30, d.y));
}
half Attn(float d2, float range) { float q = d2/(range*range); q = saturate(1-q*q); return (half)(q*q/(1+d2*.09)); }
/// Light that the air itself scatters towards the eye from lamps and headlights. o eye, d direction, len how far to the thing behind it.
half3 AirGlow(float3 o, float3 d, float len)
{
    half3 c = 0;
    #if defined(_LOW)
    int n = min(_TF_LampN, 4);
    #else
    int n = min(_TF_LampN, 10);
    #endif
    for (int i = 0; i < n; i++)
    {   // the integral of 1/r2 along the ray, exact
        float3 q = o-_TF_Lamp[i].xyz; float b = dot(q, d), s2 = max(dot(q, q)-b*b, .02), r = _TF_Lamp[i].w*.8, k = saturate(1-s2/(r*r)); if (k <= 0 || b > r) continue;
        float s = sqrt(s2+.12); c += _TF_LampCol[i].rgb*(half)(_TF_LampCol[i].w*k*k*(atan((b+len)/s)-atan(b/s))/s);
    }
    c *= .034;
    if (_TF_BeamCol[0].w+_TF_BeamCol[1].w+Luma(_TF_BeamCol[0].rgb) > .001) for (int j = 0; j < 2; j++)
    {   // where the ray passes closest to the middle of the beam, and how thick the beam is there
        float3 L = _TF_Beam[j*2].xyz, D = _TF_Beam[j*2+1].xyz, w = o-L; float range = _TF_Beam[j*2].w, b = dot(d, D), e = dot(d, w), f = dot(D, w), den = max(1-b*b, .02);
        float t = clamp((b*f-e)/den, 0, len), s = clamp(f+b*t, .15, range); t = clamp(dot(L+D*s-o, d), 0, len); float3 g = o+d*t-L-D*s; float r = .16+s*.26, h2 = dot(g, g)/(r*r);
        float path = r/sqrt(den+.03), fall = (1-s/range); c += _TF_BeamCol[j].rgb*(half)(exp(-h2*2.2)*path*fall*fall/(1+s*s*.035)*.055);
    }
    return c*(half)min(_TF_Fog.x*45+.25+_TF_Time.y*.25, .75);
}
/// How much haze there is between the eye and a place, 0..1.
half FogAmount(float3 o, float3 d, float len)
{
    float k = _TF_Fog.y, e = exp(-max(o.y-_TF_Fog.z, -20)*k), dy = d.y*k*len; float od = _TF_Fog.x*e*(abs(dy) > .001 ? (1-exp(-dy))/dy : 1-dy*.5)*max(len-_TF_Fog.w, 0); return (half)(1-exp(-max(od, 0)));
}
half3 FogColour(float3 d) { half3 c = lerp(SkyColour(normalize(float3(d.x, max(d.y, 0)*.5+.02, d.z))), _TF_FogCol.rgb, _TF_FogCol.a); float s = saturate(dot(d, _TF_SunDir.xyz)); return c+_TF_Glow.rgb*(half)(s*s*s*s*.35); }
half3 ApplyFog(half3 c, float3 ws)
{
    [branch] if (TF_ON(10) < .5) return c; float3 o = _WorldSpaceCameraPos, d = ws-o; float len = length(d); d /= max(len, 1e-4);
    c = lerp(c, FogColour(d), FogAmount(o, d, len)); return c+AirGlow(o, d, len);
}

// ---------------------------------------------------------------- light
/// GGX highlight times n.l, for light colour 1. rough is perceptual (1-smoothness).
half3 Spec(half3 n, half3 v, half3 l, half rough, half3 f0)
{
    float a = max(rough*rough, .003), a2 = a*a; float3 h = normalize(float3(v)+float3(l)); float nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), nl = saturate(dot(n, l)); float d = nh*nh*(a2-1)+1.00001; float s = a2/(d*d*max(.1, lh*lh)*(a*4+2)); return f0*(half)(min(s, 40)*nl);
}
/// What the lamps put on a surface, diffuse and gloss together.
half3 LampLight(float3 ws, half3 n, half3 v, half3 albedo, half rough)
{
    half3 c = 0;
    #if defined(_LOW)
    int m = min(_TF_LampN, 12);
    #else
    int m = min(_TF_LampN, 24);
    #endif
    half gloss = (1-rough)*(1-rough);
    for (int i = 0; i < m; i++)
    {
        float3 q = _TF_Lamp[i].xyz-ws; float d2 = dot(q, q), r = _TF_Lamp[i].w; if (d2 > r*r) continue; half3 l = (half3)(q*rsqrt(max(d2, 1e-4))); half a = Attn(d2, r); half nl = saturate(dot(n, l)*.8+.2); half3 k = albedo*nl;
        #if !defined(_LOW)
        half3 h = normalize(v+l); k += pow(saturate(dot(n, h)), 4+gloss*220)*gloss*(.25+gloss*2)*nl;
        #endif
        c += _TF_LampCol[i].rgb*(k*a);
    }
    return c;
}
/// The two headlights: a wide flat pool with a hot middle, ribs from the glass, a soft top edge.
half3 BeamLight(float3 ws, half3 n, half3 v, half3 albedo, half rough)
{
    half3 c = 0; half gloss = (1-rough)*(1-rough);
    for (int j = 0; j < 2; j++)
    {
        float3 q = ws-_TF_Beam[j*2].xyz, D = _TF_Beam[j*2+1].xyz; float z = dot(q, D), range = _TF_Beam[j*2].w; if (z < .05 || z > range) continue;
        float3 R = normalize(float3(D.z, 0, -D.x)+1e-5), U = cross(D, R); float2 p = float2(dot(q, R), dot(q, U))/z; float wide = max(.18, sqrt(saturate(1-_TF_Beam[j*2+1].w*_TF_Beam[j*2+1].w))/max(_TF_Beam[j*2+1].w, .2));
        p /= wide; float e = dot(p*float2(.85, 1.35), p*float2(.85, 1.35)); half cone = (half)saturate(1-e); cone *= cone; half hot = (half)exp(-dot(p*float2(1.9, 3.4), p*float2(1.9, 3.4))*2.0); half rib = (half)(.86+.14*sin(p.x*34+sin(p.y*9)*.6)); half ring = (half)(1+.22*smoothstep(.5, .72, e)*smoothstep(.98, .74, e));
        float d2 = dot(q, q); half a = (half)(saturate(1-z/range)*1.6/(1+d2*.012)); half3 l = (half3)(-q*rsqrt(max(d2, 1e-4))); half nl = saturate(dot(n, l)*.75+.25); half3 h = normalize(v+l);
        c += _TF_BeamCol[j].rgb*((cone*.7+hot*1.5)*rib*ring*a)*(albedo*nl+pow(saturate(dot(n, h)), 4+gloss*220)*gloss*(.25+gloss*2)*nl);
    }
    return c;
}
/// Light from everywhere: zenith from above, the horizon from the side (warmer towards the sun), the ground from below.
half3 Ambient(half3 n)
{
    half2 s = (half2)normalize(_TF_SunDir.xz+1e-4); half to = saturate(dot(n.xz, s)*.5+.5); to *= to; half3 side = lerp(_TF_SkyMid.rgb, _TF_SkyLow.rgb, .10+.42*to)+_TF_Glow.rgb*(.18*to); half u = n.y; half3 up = lerp(_TF_SkyTop.rgb, _TF_SkyMid.rgb, .42);
    half3 c = u > 0 ? lerp(side, up, u*(.6+.4*u)) : lerp(side, _TF_GroundBounce.rgb, sqrt(max(-u, 1e-4))); return c*_TF_ShadowTint.rgb;
}
/// Sunlight that comes through a thin or cloudy thing. thick 0 (tissue) .. 1 (solid); tint what colour it has when it comes out.
half3 Transmit(half3 n, half3 v, half3 sun, half3 tint, half thick)
{
    if (TF_ON(6) < .5) return 0; half3 l = (half3)_TF_SunDir.xyz; half back = saturate(dot(v, -normalize(l+n*.45))); back = back*back*back; half wrap = saturate((.55-dot(n, l))*.5); return tint*sun*((back*1.6+wrap*.45)*(1-thick*.85));
}
/// Edge light: the sky and the sun creep round the outline of things.
half3 Rim(half3 n, half3 v, half3 sun, half occ)
{
    if (TF_ON(9) < .5) return 0; half e = 1-saturate(dot(n, v)); e = e*e*(.30+.70*e); half s = saturate(dot(n, (half3)_TF_SunDir.xyz)*.6+.45), b = saturate(.35-dot(v, (half3)_TF_SunDir.xyz)*.65); return e*occ*(sun*(s*(.22+1.70*b))+lerp(_TF_SkyMid.rgb, _TF_SkyLow.rgb, .4)*(.80*saturate(n.y*.5+.6)));
}
/// 0 in shadow .. 1 in the sun, with the shadows of the clouds. Needs the _MAIN_LIGHT_SHADOWS keywords in the pass.
half SunShadow(float3 ws)
{
    half s = 1;
    #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    if (TF_ON(5) > .5) { s = MainLightRealtimeShadow(TransformWorldToShadowCoord(ws)); s = lerp(s, 1, GetMainLightShadowFade(ws)); }
    #endif
    half cl = Noise4L(ws.xz*.0019+_TF_Time.x*float2(.0011, .0006), 0).r; return s*(1-.38*smoothstep(.50, .66, cl)*(1-_TF_Time.z*.5));
}
/// Screen-space occlusion: x for ambient light, y for the sun. cs is SV_POSITION.
half2 ScreenOcc(float4 cs)
{
    #if defined(_SCREEN_SPACE_OCCLUSION)
    if (TF_ON(4) > .5) { AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(cs)); return half2(f.indirectAmbientOcclusion, f.directAmbientOcclusion); }
    #endif
    return 1;
}

// ---------------------------------------------------------------- pattern layers (Surface: rgb colour factor with .5 = unchanged, a roughness; Bump: rg normal, b occlusion, a height)
/// Metres that one picture covers, per layer.
//                             snow asph ice  grass rock brick wood paint plast slate cobb iron fabr bark grav ashl
static const float TF_TILE[16] = { 5.0, 3.2, 7.0, 1.9, 5.2, 2.1, 1.9, 2.4, 2.8, 2.2, 1.9, 1.7, .36, 1.3, 1.7, 2.6 };
static const half TF_BUMP[16] = { .75, .8, .7, .9, 1.2, 1.1, .8, .45, .7, 1.0, 1.25, .5, .5, 1.1, 1.1, 1.0 };
struct Pattern { half3 mul; half rough, ao, height; half3 bump; /* add to the normal, in the space of p */ };
Pattern PatternZero() { Pattern o; o.mul = 1; o.rough = .5; o.ao = 1; o.height = .5; o.bump = 0; return o; }
/// Flat ground: one look from above. uv in metres.
Pattern PatternFlat(int layer, float2 xz)
{
    Pattern o; float2 u = xz/TF_TILE[layer]; half4 a = SAMPLE_TEXTURE2D_ARRAY(_TF_Surface, sampler_TF_Surface, u, layer), b = SAMPLE_TEXTURE2D_ARRAY(_TF_Bump, sampler_TF_Bump, u, layer); half2 q = (b.xy*2-1)*TF_BUMP[layer]*TF_ON(2);
    o.mul = lerp(1, a.rgb*2, TF_ON(1)); o.rough = lerp(.6, a.a, TF_ON(3)); o.ao = lerp(1, b.b, TF_ON(4)); o.height = b.a; o.bump = half3(q.x, 0, q.y); return o;
}
/// Any shape: three looks along the axes, only those that count. p in metres, n the smooth normal in the same space, dx dy its screen derivatives.
Pattern PatternTri(int layer, float3 p, half3 n, float3 dx, float3 dy)
{
    half3 w = abs(n); w *= w; w *= w;
    #if defined(_LOW)
    w *= w; w *= w;
    #endif
    w = saturate(w/(w.x+w.y+w.z)-.06); w /= w.x+w.y+w.z; float k = 1/TF_TILE[layer]; p *= k; dx *= k; dy *= k; half4 a = 0, b = 0; half3 bn = 0;
    [branch] if (w.x > 0) { half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_TF_Bump, sampler_TF_Bump, p.zy, layer, dx.zy, dy.zy); a += w.x*SAMPLE_TEXTURE2D_ARRAY_GRAD(_TF_Surface, sampler_TF_Surface, p.zy, layer, dx.zy, dy.zy); b += w.x*q; q.xy = q.xy*2-1; bn += w.x*half3(0, q.y, q.x); }
    [branch] if (w.y > 0) { half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_TF_Bump, sampler_TF_Bump, p.xz, layer, dx.xz, dy.xz); a += w.y*SAMPLE_TEXTURE2D_ARRAY_GRAD(_TF_Surface, sampler_TF_Surface, p.xz, layer, dx.xz, dy.xz); b += w.y*q; q.xy = q.xy*2-1; bn += w.y*half3(q.x, 0, q.y); }
    [branch] if (w.z > 0) { half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_TF_Bump, sampler_TF_Bump, p.xy, layer, dx.xy, dy.xy); a += w.z*SAMPLE_TEXTURE2D_ARRAY_GRAD(_TF_Surface, sampler_TF_Surface, p.xy, layer, dx.xy, dy.xy); b += w.z*q; q.xy = q.xy*2-1; bn += w.z*half3(q.x, q.y, 0); }
    Pattern o; o.mul = lerp(1, a.rgb*2, TF_ON(1)); o.rough = lerp(.6, a.a, TF_ON(3)); o.ao = lerp(1, b.b, TF_ON(4)); o.height = b.a; o.bump = bn*TF_BUMP[layer]*TF_ON(2); return o;
}
/// Colour factor (1 = unchanged) and roughness of a layer at p, triplanar.
half4 PatternAlbedo(int layer, float3 p, half3 n) { Pattern q = PatternTri(layer, p, n, ddx(p), ddy(p)); return half4(q.mul, q.rough); }
/// The bumps of a layer at p: add to the normal and normalise.
half3 PatternBump(int layer, float3 p, half3 n) { return PatternTri(layer, p, n, ddx(p), ddy(p)).bump; }

// ---------------------------------------------------------------- all of it at once
struct Skin { half3 albedo, n, through; half rough, metal, occ, shadow, thick, rim; };
Skin SkinZero() { Skin s; s.albedo = .5; s.n = half3(0, 1, 0); s.through = 0; s.rough = .8; s.metal = 0; s.occ = 1; s.shadow = 1; s.thick = 1; s.rim = 1; return s; }
/// Sun, sky, reflections of the sky, lamps, headlights, rim and transmission. occ and shadow already contain what they should. No fog: call ApplyFog after it.
half3 Shade(Skin s, float3 ws, half3 v)
{
    half3 l = (half3)_TF_SunDir.xyz, sun = _TF_SunCol.rgb*s.shadow, dif = s.albedo*(1-s.metal), f0 = lerp(half3(.04, .04, .04), s.albedo, s.metal); half nl = dot(s.n, l), nv = saturate(dot(s.n, v)); half3 c = dif*sun*saturate(nl);
    c += Transmit(s.n, v, sun, s.through*dif, s.thick); c += Spec(s.n, v, l, max(s.rough, .06), f0)*sun; half3 amb = Ambient(s.n); c += dif*amb*s.occ;
    half3 r = reflect(-v, s.n); half g = 1-s.rough; half fr = 1-nv; fr *= fr; fr *= fr; half3 env = lerp(amb, SkyColour(r), saturate(g*1.5-.15)); c += env*(f0*(.35+.65*g)+(1-f0)*(fr*g*g*.75))*s.occ;
    half3 la = dif+f0*s.metal*.35; { half3 lit = LampLight(ws, s.n, v, la, s.rough)+BeamLight(ws, s.n, v, la, s.rough); half dull = 1-(1-s.rough)*(1-s.rough); lit /= 1+Luma(lit)*2.2*dull; /* white snow in front of a lamp fills up, it does not burn a hole */ c += lit*(.35+.65*s.occ); } c += Rim(s.n, v, sun, s.occ)*s.rim*(.25+.75*sqrt(max(s.albedo, 1e-4))); return c;
}
#endif
