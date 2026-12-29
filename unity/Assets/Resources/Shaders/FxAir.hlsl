#ifndef TENFOOT_FXAIR
#define TENFOOT_FXAIR
// Light and air for everything that flies: worked out once in the middle of a puff, not for every pixel of it. Owner: fx.
#include "Tenfoot.hlsl"
TEXTURE2D(_FxNoise); SAMPLER(sampler_FxNoise); // 128 x 128, made in Fx.cs: R lumps, G little balls, BA slope of R
float4 _FxDrift;                               // how far the air has moved: xz metres, y metres fallen, w how hard it blows 0..1

/// Light bounces about in a cloud of snow until some of its colour is gone.
half3 FxSunCol() { return lerp(Luma(_TF_SunCol.rgb).xxx, _TF_SunCol.rgb, .5); }
/// What a flat bit of clean snow next to it would show: the measure for how bright anything loose may get.
half FxWhite(half3 lamp) { return Luma(_TF_SunCol.rgb)*(.16+.75*saturate(_TF_SunDir.y))+Luma(Ambient(half3(0, 1, 0)))*.9+Luma(lamp)*.8+.004; }
/// Powder is snow, not a lamp: brighter than the ground where it faces the sun, never a white hole.
half3 FxTame(half3 lit, half white) { half x = Luma(lit)/white; half y = x < .85 ? x : .85+.40*(1-exp(-(x-.85)*1.2)); lit *= y/max(x, 1e-3); return lit; }
/// Every warm lamp in reach, and which way the light comes from.
void FxLamps(float3 p, inout half3 col, inout float3 from)
{
    #if defined(_LOW)
    int n = min(_TF_LampN, 8);
    #else
    int n = min(_TF_LampN, 20);
    #endif
    for (int i = 0; i < n; i++) { float3 d = _TF_Lamp[i].xyz-p; float r = max(_TF_Lamp[i].w, .1), l2 = dot(d, d); if (l2 > r*r) continue; half3 c = _TF_LampCol[i].rgb*Attn(l2, r); col += c; from += d*(rsqrt(max(l2, .01))*dot(c, half3(.4, .4, .2))); }
}
/// The headlights: the same cones that lie on the ground.
void FxBeams(float3 p, inout half3 col, inout float3 from)
{
    for (int j = 0; j < 2; j++)
    {
        float3 q = p-_TF_Beam[j*2].xyz, D = _TF_Beam[j*2+1].xyz; float z = dot(q, D), range = max(_TF_Beam[j*2].w, 1), co = _TF_Beam[j*2+1].w; if (z < .05 || z > range) continue; float wide = max(.18, sqrt(saturate(1-co*co))/max(co, .2)); float3 g = (q-D*z)/(z*wide+.12); float e = dot(g, g); half k = (half)saturate(1-e); k = k*k*.7+(half)exp(-e*4)*1.3;
        half3 c = _TF_BeamCol[j].rgb*(k*(half)(saturate(1-z/range)*1.6/(1+dot(q, q)*.012))); c *= saturate(.25+z*.22); col += c; from -= q*(rsqrt(max(dot(q, q), .01))*dot(c, half3(.4, .4, .2)));
    }
}
/// Lamps right in front of a cloud: it fills with light, and then it is full.
half3 FxCap(half3 lamp) { return lamp/(1+Luma(lamp)*2.4); }
#define FxSky(n) Ambient(n)
#define FxShadow(ws) SunShadow(ws)
float FxFogAmount(float3 ws) { float3 d = ws-_WorldSpaceCameraPos; float l = max(length(d), 1e-3); return FogAmount(_WorldSpaceCameraPos, d/l, l)*TF_ON(10); }
half3 FxFogCol(float3 ws) { return FogColour(normalize(ws-_WorldSpaceCameraPos)); }
#endif
