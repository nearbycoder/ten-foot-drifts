#ifndef TENFOOT_CAUSTICS
#define TENFOOT_CAUSTICS
// Light that water throws about, and what the mirror sees. Owner: the "water" agent. Include after Tenfoot.hlsl.
//
//   col += albedo*Caustic(ws, n);                             moving light threads under and beside water. Costs one compare when no water is near.
//   half4 m = TF_Reflect(positionCS, ws, n, roughness);       planar reflection of lake, spring or wet street: rgb, w how much to believe it (0 when the mirror is off or the surface is at another height).
//   col = lerp(col, m.rgb, fresnel*m.w);
//
// _TF_Mirror is an ordinary picture: sample it at the screen position of the pixel, nothing has to be turned over.
float4 _TF_Wet[8];     // water spots near the eye: xyz of the surface, w radius. Filled by Water.cs
float4 _TF_WetN;       // x how many, y 1 while Water.cs lays the light over everything itself (then Caustic returns 0, so nobody adds it twice), z strength, w seconds
TEXTURE2D(_TF_Rip); SAMPLER(sampler_TF_Rip);   // 256 x 256 tiling: RG slope*.5+.5, B height, A drifting wisps. Made by Water.cs

float2 W_Hash(float2 p) { float3 q = frac(p.xyx*float3(.1031, .1030, .0973)); q += dot(q, q.yzx+33.33); return frac((q.xx+q.yz)*q.zy); }
float2 W_Cell(float2 p, float t)      // how far to the nearest point of a wandering grid, and to the second nearest
{
    float2 b = floor(p), f = p-b, m = 9; b = b-289*floor(b/289);
    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { float2 g = float2(i, j), h = W_Hash(b+g+17), r = g+.5+.38*sin(t*float2(1, 1.1)+6.2832*h)-f; float d = dot(r, r); m = d < m.x ? float2(d, m.x) : float2(m.x, min(m.y, d)); }
    return sqrt(m);
}
/// The net of light on the floor of a pool, 0 .. about 5: bright threads where two cells meet, knots where two nets cross. p in metres.
half W_Web(float2 p, float t)
{
    p += .18*float2(sin(p.y*2.1+t), cos(p.x*1.9-t)); float2 a = W_Cell(p*.8, t), b = W_Cell(float2(p.x*.8+p.y*.6, p.y*.8-p.x*.6)*1.15+7, t*1.2+3);
    half u = exp((a.x-a.y)*9), v = exp((b.x-b.y)*8); return u*(.35+1.1*a.x*a.x)+v*(.2+.7*b.x*b.x)+u*v*3;
}
/// How close to water a place is, 0..1, x at or under the surface, y beside and above it.
half2 W_Near(float3 ws)
{
    half2 k = 0; int n = min((int)_TF_WetN.x, 8);
    for (int i = 0; i < n; i++)
    {
        float4 w = _TF_Wet[i]; float2 d = ws.xz-w.xz; float d2 = dot(d, d), r = w.w+3.5; if (d2 > r*r) continue; d2 = sqrt(d2); float up = ws.y-w.y;
        k.x = max(k.x, saturate(1-(d2-w.w)*1.2)*saturate(1-up*7)*saturate((up+9)*.5)); k.y = max(k.y, saturate((r-d2)/3.5)*saturate(up*7+.3)*saturate(1-up*.3));
    }
    return k;
}
half3 CausticRaw(float3 ws, half3 n)
{
    if (_TF_WetN.x < .5 || _TF_On[8] < .5) return 0; half2 k = W_Near(ws); if (k.x+k.y < .004) return 0;
    // under water the light comes from above; beside it, back up off the surface, so it likes walls and the undersides of things
    half w = k.x*saturate(n.y*.8+.35)+k.y*k.y*saturate(.55-n.y*.45); float2 p = ws.xz+ws.y*float2(.43, .71);
    return (_TF_SunCol.rgb*.75+_TF_SkyTop.rgb*.35+half3(.05, .16, .15))*(W_Web(p, _TF_WetN.w)*w*_TF_WetN.z);
}
half3 Caustic(float3 ws, half3 n) { if (_TF_WetN.y > .5) return 0; return CausticRaw(ws, n); }

half4 TF_Reflect(float4 cs, float3 ws, half3 n, half rough)
{
    if (_TF_MirrorOn.x < .01) return 0; half k = _TF_MirrorOn.x*saturate(1.6-abs(ws.y-_TF_MirrorOn.y)*2.2)*saturate(n.y*4-2.4); if (k < .01) return 0;
    float2 uv = GetNormalizedScreenSpaceUV(cs); float near = saturate(6/(distance(ws, _WorldSpaceCameraPos)+5)); uv += n.xz*float2(.35, .6)*(near+.06); float2 e = min(uv, 1-uv); k *= saturate(1+min(e.x, e.y)*8);
    return half4(SAMPLE_TEXTURE2D_LOD(_TF_Mirror, sampler_TF_Mirror, saturate(uv), rough*5).rgb, k);
}

/// Northern lights in a direction, for skies and for water that looks at one. w of _TF_Time says how much.
half3 Aurora(float3 d, float t)
{
    if (d.y < .02) return 0; float2 p = d.xz/(d.y+.22); half3 c = 0; float grow = 1;
    for (int i = 0; i < 6; i++)
    {   // six slices through a curtain: the lower ones green and sharp, the upper ones violet and gone
        float h = i/6.0; float2 q = p*(1+h*.32)*.55; float warp = SAMPLE_TEXTURE2D_LOD(_TF_Rip, sampler_TF_Rip, q*.11+t*float2(.0021, .0013), 0).a*2-1, fold = q.y+warp*1.1+.24*sin(q.x*1.7+t*.11)+.1*sin(q.x*4.3-t*.17);
        float line1 = exp(-abs(frac(fold*.62)-.5)*26), ray = .45+.55*SAMPLE_TEXTURE2D_LOD(_TF_Rip, sampler_TF_Rip, float2(q.x*.9+warp*.3, t*.006), 0).b;
        c += lerp(half3(.10, 1.0, .42), half3(.42, .16, .85), h)*(line1*ray*grow); grow *= .74;
    }
    return c*(.55*smoothstep(.02, .22, d.y)*smoothstep(1.0, .75, d.y*.8));
}
#endif
