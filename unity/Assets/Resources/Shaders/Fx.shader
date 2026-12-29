// Everything loose in the air: powder, puffs, steam, smoke, fire, sparks, petals, drops, rings. One mesh, one draw, back to front, premultiplied: a puff covers, a spark adds. Owner: fx.
Shader "TenFoot/Fx"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "IgnoreProjector"="True" }
        Pass
        {
            Name "Fx" Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "FxAir.hlsl"
            struct A { float4 p : POSITION; float4 a : TEXCOORD0; float4 b : TEXCOORD1; float4 d : TEXCOORD2; half4 c : COLOR; }; // p.w size; a corner xy, turn, stretch; b velocity, age; d kind, seed, glow, softness against the ground
            struct V { float4 cs : SV_POSITION; float4 q : TEXCOORD0; half4 c : TEXCOORD1; half4 sun : TEXCOORD2; half4 lamp : TEXCOORD3; half3 sunC : TEXCOORD4; half3 lampC : TEXCOORD5; half4 fog : TEXCOORD6; float4 g : TEXCOORD7; half white : TEXCOORD8; }; // q uv, age, kind; sun.w up.x; lamp.w up.y; g height over ground, softness, seed, up.z
            V vert(A v)
            {
                V o; float3 p = v.p.xyz, F = _WorldSpaceCameraPos-p; float dist = max(length(F), .01); F /= dist; float kind = v.d.x, size = v.p.w, len = size; float3 R = normalize(UNITY_MATRIX_V[0].xyz), U = normalize(UNITY_MATRIX_V[1].xyz); R = normalize(R-F*dot(R, F)); U = cross(F, R);
                float s, c; sincos(v.a.z, s, c); float3 r2 = R*c+U*s; U = U*c-R*s; R = r2;
                if (v.a.w > 0) { float3 k = v.b.xyz-F*dot(v.b.xyz, F); float l = length(k); if (l > .05) { U = k/l; R = cross(U, F); len += l*v.a.w; } }
                if (kind > 4.5 && kind < 5.5) { float t = v.a.z*1.7+v.d.y*40; float3 e = normalize(float3(sin(t), cos(t*.7+v.d.y*9), cos(t*1.3))); R = normalize(cross(e, float3(.3, 1, .2))); U = cross(R, e); F = e*sign(dot(e, F)+.001); }
                if (kind > 5.5 && kind < 6.5) { R = float3(1, 0, 0); U = float3(0, 0, 1); F = float3(0, 1, 0); }
                float3 ws = p+R*v.a.x*size+U*v.a.y*len; o.cs = TransformWorldToHClip(ws);
                float g = GroundH(p.xz)+SnowAt(p.xz).x*.8; o.g = float4(ws.y-g, max(v.d.w, .02), v.d.y, F.y); o.q = float4(v.a.xy, v.b.w, kind);
                o.sun = half4(dot(R, _TF_SunDir.xyz), dot(U, _TF_SunDir.xyz), dot(F, _TF_SunDir.xyz), R.y); half sh = FxShadow(p); o.sunC = FxSunCol()*sh;
                half3 lc = 0; float3 from = 0; FxLamps(p, lc, from); FxBeams(p, lc, from); lc = FxCap(lc); from = normalize(from+float3(0, .001, 0)); o.lampC = lc; o.white = FxWhite(lc); o.lamp = half4(dot(R, from), dot(U, from), dot(F, from), U.y);
                o.fog = half4(FxFogCol(p), FxFogAmount(p)); o.c = v.c; o.c.rgb *= 1+v.d.z; if (kind < 4.5 || kind > 6.5) o.c.a *= saturate((dist-.6-size*.3)/(1+size*1.2)); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float2 q = i.q.xy; float k = floor(i.q.w+.5), age = i.q.z, seed = i.g.z; float r2 = dot(q, q), r = sqrt(r2); half a, add = 0; half3 c = i.c.rgb, L = i.sun.xyz, M = i.lamp.xyz, up = half3(i.sun.w, i.lamp.w, i.g.w); half ground = saturate(i.g.x/i.g.y);
                if (k == 2) { half e = saturate(1-r); e *= e; a = e*(1+3*e*e)*i.c.a; return half4(c*a*(1-i.fog.a), 0); }
                if (k == 6) { half e = saturate(1-abs(r-.78)*5.5); half w = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, float2(atan2(q.y, q.x)*.4775, r*.6+seed)).g; e *= e*(.5+w); half in2 = saturate(1-r)*.12; a = (e+in2)*i.c.a; return half4(c*a, a*.35); }
                if (k == 4)
                {   // fire: a blue root, a white heart, ragged orange ends
                    float2 u = float2(q.x*.35+seed, q.y*.22-age*.9+seed*3); half4 n = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, u); half h = q.y*.5+.5; half e = saturate(1-r+(n.r-.5)*(.6+age*1.2)-age*.35); e = smoothstep(0, .5, e); half heat = e*(1.15-age); c = lerp(half3(.80, .13, .015), half3(1.55, .55, .07), saturate(heat*1.6)); c = lerp(c, half3(2.1, 1.35, .55), smoothstep(.60, 1, heat)); c = lerp(c, half3(.25, .65, 2.6), saturate(1-age*7)*.75); a = e*i.c.a; return half4(c*i.c.rgb*a*(1-i.fog.a*.7), a*(.85-.35*age)); /* it covers what is behind it: fire over white snow has to read as fire */ }
                half3 N; half thin, guard = smoothstep(1, .72, r);
                if (k == 5) { half2 w = half2(q.x*1.35, q.y+.15*q.x*q.x); a = smoothstep(1, .86, length(w)+.18*saturate(q.y)*(1-abs(q.x)*3)); clip(a-.02); a *= i.c.a; N = half3(0, 0, 1); thin = .8; c *= .8+.3*(1-r); }
                else if (k == 8) { a = saturate(1-abs(q.x))*saturate(1-abs(q.y)*abs(q.y)); a *= a*i.c.a; N = normalize(half3(q.x, .3, 1-abs(q.x))); thin = 1; }
                else if (k == 1)
                {   // powder: not a cloud but thousands of grains that you can almost count
                    half4 n = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q*.21+seed*float2(7.3, 3.1)), g = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q*1.1+seed*5+age*.12), h = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q*2.9-seed*float2(3, 2)-float2(0, age*.2)); half d = 1-r+(n.r-.5)*1.3-age*.30; half soft = smoothstep(-.05, .85, d)*.5, grain = smoothstep(.42, .62, g.g*.45+h.g*.65-.18+d*.16)*saturate(d*2.2); a = saturate(soft*(.6+.5*g.r)+grain*.85)*i.c.a*guard; N = normalize(half3(q*.8+(n.ba-.5)*1.2+(h.ba-.5)*.9, .6)); thin = 1-a*.55; }
                else
                {
                    bool smoke = k == 3 || k == 7; half4 n = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q*(smoke ? .17 : .20)+seed*float2(5.7, 9.1)+age*.05), g = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, q*.62-seed*float2(3.3, 1.7)-age*.08);
                    half d = 1-r+(n.r-.5)*1.25+(g.r-.5)*.45+(g.g-.4)*(smoke ? .10 : .28); half t = smoke ? age*.35 : age*.5; a = smoothstep(t-.05, t+(smoke ? .95 : .75), d)*i.c.a*guard; N = normalize(half3(q+(n.ba-.5)*1.3+(g.ba-.5)*.7, sqrt(saturate(1-r2))*.8+.25)); thin = 1-a*.75;
                }
                a *= k == 5 ? 1 : ground; clip(a-.004);
                half nl = dot(N, L), w = saturate(nl*.68+.32); w *= w*1.2; half back = saturate(-L.z*.6+.4); back = back*back*thin*(.35+.65*_TF_On[6]); half ny = dot(N, up);
                half3 lit = i.sunC*(w*.72+back*.5)+FxSky(half3(0, ny, 0))*(.90+.30*ny)+i.lampC*(saturate(dot(N, M)*.55+.45)+thin*.25); c *= FxTame(lit, i.white); c = lerp(c, i.fog.rgb, i.fog.a); return half4(min(c, 40)*a, a);
            }
            ENDHLSL
        }
    }
}
