// Falling snow, spindrift running over the ground, and where spring has been, petals and pollen (and after dark, fireflies). One mesh that never changes, wrapped round the camera; every bit of the moving happens here. Owner: fx.
Shader "TenFoot/Flakes"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+40" "IgnoreProjector"="True" }
        Pass
        {
            Name "Flakes" Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "FxAir.hlsl"
            struct A { float3 p : POSITION; float4 a : TEXCOORD0; float4 b : TEXCOORD1; }; // p place in the box 0..1; a corner xy, kind (0 flake 1 spindrift 2 petal 3 mote), rank 0..1; b size, phase, box in metres, fall speed
            struct V { float4 cs : SV_POSITION; float4 q : TEXCOORD0; half4 c : TEXCOORD1; float4 u : TEXCOORD2; };
            V Gone() { V o; o.cs = float4(3, 3, 3, 1); o.q = 0; o.c = 0; o.u = 0; return o; }
            V vert(A v)
            {
                float kind = v.a.z, box = v.b.z, t = _TF_Time.x, ph = v.b.y*6.2831853; float3 cam = _WorldSpaceCameraPos, look = -normalize(UNITY_MATRIX_V[2].xyz); float amount = saturate(_TF_Time.y), hard = _FxDrift.w; V o;
                if (kind < .5)
                {
                    if (v.a.w > amount) return Gone();
                    float3 mid = cam+look*box*.36, move = float3(_FxDrift.x, -_FxDrift.y*v.b.w, _FxDrift.z); float3 h = frac(v.p+(move-mid)/box); float3 ws = mid+(h-.5)*box; float3 e = .5-abs(h-.5); float a = saturate(min(e.x, min(e.y, e.z))*9);
                    float g = GroundH(ws.xz); if (ws.y < g) return Gone(); half thaw = ClimateAt(ws.xz).r; a *= saturate(1-thaw*1.6); if (a < .01) return Gone();
                    float calm = 1-hard*.8; ws.xz += float2(sin(t*(.7+v.b.y)+ph), cos(t*(.6+v.p.x)+ph*1.7))*.22*calm; float3 vel = float3(_TF_Wind.x, -v.b.w*(1+hard), _TF_Wind.z); vel += .9*calm*float3(cos(t*(.7+v.b.y)+ph), 0, -sin(t*(.6+v.p.x)+ph*1.7))*.22;
                    float3 F = cam-ws; float dist = max(length(F), .05); F /= dist; float3 k = vel-F*dot(vel, F); float l = length(k); float3 U = l > .01 ? k/l : float3(0, 1, 0), R = normalize(cross(U, F)); float size = v.b.x, px = dist/(abs(UNITY_MATRIX_P[1][1])*_ScreenParams.y)*1.5, big = max(size, px); a *= pow(size/big, 1.3); float len = big+l*.011*(.05+1.3*hard); a *= pow(big/len, .55); a *= saturate((dist-.35)*1.3);
                    ws += R*v.a.x*big+U*v.a.y*len; o.cs = TransformWorldToHClip(ws); half3 lc = 0; float3 from = 0; FxLamps(ws, lc, from); half3 bc = 0; FxBeams(ws, bc, from); half towards = saturate(dot(-F, _TF_SunDir.xyz)); half3 c = FxSunCol()*FxShadow(ws)*(.55+1.4*towards*towards*towards)+_TF_SkyMid.rgb*.55+_TF_SkyTop.rgb*.35+lc*1.3+bc*1.6; c *= half3(.93, .96, 1); float f = FxFogAmount(ws); c = lerp(c, FxFogCol(ws), f); a *= 1-f*.6;
                    o.q = float4(v.a.xy, kind, len/big); o.c = half4(min(c, 24), a*.92); o.u = 0; return o;
                }
                if (kind < 1.5)
                {   // spindrift: long low veils that follow the ground downwind
                    float2 wd = _TF_Wind.xz; float wl = length(wd); if (wl < .6 || v.a.w > hard*1.3) return Gone(); wd /= wl; float2 side = float2(wd.y, -wd.x); float2 mid = cam.xz+look.xz*box*.40, h = frac(v.p.xz+(_FxDrift.xz*(1.05+.35*v.p.y)-mid)/box), c = mid+(h-.5)*box; float2 e = .5-abs(h-.5); float a = saturate(min(e.x, e.y)*7);
                    float along = v.a.x*(3.5+5*v.b.y), across = v.a.y*(.55+.8*v.b.x); float2 xz = c+wd*along+side*(across+sin(along*.6+t*1.3+ph)*.45); float2 sn = SnowAt(xz); float rise = .05+(.10+.34*v.p.y)*(v.a.y*.5+.5)*(1+hard); float3 ws = float3(xz.x, GroundH(xz)+sn.x+rise, xz.y);
                    a *= saturate(sn.x*4)*saturate(1-ClimateAt(xz).r*2); float d = length(ws-cam); a *= saturate((d-1.5)*.5)*saturate(1-abs(v.a.x)*abs(v.a.x)); if (d > box) return Gone(); o.cs = TransformWorldToHClip(ws);
                    half3 lc = 0; float3 from = 0; FxLamps(ws, lc, from); FxBeams(ws, lc, from); lc = FxCap(lc)*1.6; half3 k = FxSunCol()*FxShadow(ws)*.85+_TF_SkyMid.rgb*.6+_TF_SkyTop.rgb*.3+lc; k *= half3(.92, .95, 1); k = lerp(k, FxFogCol(ws), FxFogAmount(ws)); o.q = float4(v.a.xy, kind, v.p.y); o.c = half4(k, a*saturate(hard*1.5)*.55); o.u = float4((along-(t*wl*.35))*.045+v.b.y*7, across*.22+v.p.y*5, along*.14-t*wl*.09, across*.5+v.b.y*3); return o;
                }
                {   // spring: petals off the trees, pollen in the sun, fireflies when it is dark
                    bool mote = kind > 2.5; float3 mid = cam+look*box*.36, move = float3(_FxDrift.x*.35, -_FxDrift.y*v.b.w*.35, _FxDrift.z*.35); float3 h = frac(v.p+(move-mid)/box), ws = mid+(h-.5)*box, e = .5-abs(h-.5); float a = saturate(min(e.x, min(e.y, e.z))*9), g = GroundH(ws.xz), up = ws.y-g; half thaw = ClimateAt(ws.xz).r; a *= saturate(thaw*3-1.8); if (a < .01 || up < 0 || up > 14) return Gone();
                    a *= saturate(up*4)*saturate((14-up)*.2); ws += float3(sin(t*.8+ph), .5*sin(t*1.3+ph*2), cos(t*.7+ph*1.4))*(mote ? .5 : .35); float3 F = cam-ws; float dist = max(length(F), .05); F /= dist; a *= saturate((dist-.5)*1.2); float3 R = UNITY_MATRIX_V[0].xyz, U = UNITY_MATRIX_V[1].xyz; float size = v.b.x, px = dist/(abs(UNITY_MATRIX_P[1][1])*_ScreenParams.y)*1.4, big = max(size, px); a *= pow(size/big, 1.2); float nl = 1;
                    if (!mote) { float s = t*(1.2+v.b.y*1.6)+ph; float3 n = normalize(float3(sin(s), cos(s*.71+ph), cos(s*1.13))); R = normalize(cross(n, float3(.3, 1, .2))); U = cross(R, n); nl = .45+.55*abs(dot(n, _TF_SunDir.xyz)); }
                    ws += (R*v.a.x*.75+U*v.a.y)*big; o.cs = TransformWorldToHClip(ws); half3 lc = 0; float3 from = 0; FxLamps(ws, lc, from); FxBeams(ws, lc, from); lc = FxCap(lc)*1.6; half sh = FxShadow(ws), night = _TF_Time.z; half3 c; half towards = saturate(dot(-F, _TF_SunDir.xyz));
                    if (mote) { half blink = saturate(sin(t*1.1+ph*3)*1.6); c = lerp(FxSunCol()*sh*(.25+2.2*towards*towards)*half3(1, .93, .62), half3(1.5, 2.4, .45)*blink*3*step(v.b.y, .3), night); a *= lerp(.55, 1, night); }
                    else c = lerp(half3(.98, .78, .84), half3(1, .95, .93), v.b.y)*(FxSunCol()*sh*nl+_TF_SkyMid.rgb*.7+lc);
                    o.q = float4(v.a.xy, kind, 1); o.c = half4(min(lerp(c, FxFogCol(ws), FxFogAmount(ws)), 24), a); o.u = 0; return o;
                }
            }
            half4 frag(V i) : SV_Target
            {
                float2 q = i.q.xy; half a = i.c.a;
                if (i.q.z < .5) { q.y = sign(q.y)*max(abs(q.y)*i.q.w-(i.q.w-1), 0); half r = saturate(1-dot(q, q)); a *= r*r*(.55+.45*r)*1.15; return half4(i.c.rgb*a, a*.4); /* mostly light: a flake in front of a lit window must not look like ash */ }
                if (i.q.z < 1.5) { half n = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, i.u.xy).r, m = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, i.u.zw).g; half s = smoothstep(.36, .80, n*.65+m*.45); a *= s*saturate(1-q.y*q.y); return half4(i.c.rgb*a, a); }
                if (i.q.z < 2.5) { half r = length(half2(q.x*(1.1+.35*q.y), q.y)); a *= smoothstep(1, .8, r); return half4(i.c.rgb*(.82+.25*r)*a, a); }
                half r = saturate(1-length(q)); r *= r; a *= r*(1+3*r*r*r); return half4(i.c.rgb*a, a*.25);
            }
            ENDHLSL
        }
    }
}
