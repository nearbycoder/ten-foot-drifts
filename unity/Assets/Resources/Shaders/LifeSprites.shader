// Soft small things round people, animals and cars: breath, puffs of snow, steam, glows, light on the road, butterflies. One mesh, one draw. Owner: Life.
Shader "TenFoot/LifeSprites"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Sprites" Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Tenfoot.hlsl"
            struct A { float3 p : POSITION; half4 c : COLOR; float4 u : TEXCOORD0; }; // u: xy corner -1..1, z kind, w seed
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float4 u : TEXCOORD0; half fog : TEXCOORD1; };
            V Vert(A i)
            {
                V o; o.p = TransformWorldToHClip(i.p); o.u = i.u; half4 c = i.c; float3 w = i.p-_WorldSpaceCameraPos; float d = max(length(w), .01); o.fog = 1-FogAmount(_WorldSpaceCameraPos, w/d, d)*(half)TF_ON(10); if (i.u.z > 2.5) c.rgb = ToLinear(c.rgb);
                if (i.u.z < .5 || i.u.z > 2.5) // things that are lit
                {
                    half3 l = _TF_SkyMid.rgb*.55+_TF_SunCol.rgb*(.10+.30*saturate(_TF_SunDir.y))+_TF_GroundBounce.rgb*.2; for (int k = 0; k < min(_TF_LampN, 6); k++) { float3 q = _TF_Lamp[k].xyz-i.p; float r = max(.5, _TF_Lamp[k].w); l += _TF_LampCol[k].rgb*saturate(1-dot(q, q)/(r*r))*.6; } c.rgb *= max(l, .06);
                }
                o.c = c; return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float2 q = i.u.xy; float r = dot(q, q); half4 c = i.c; half k = i.u.z; float n = SAMPLE_TEXTURE2D(_TF_Noise, sampler_TF_Noise, q*.16+i.u.w).r;
                if (k < .5) { half m = SAMPLE_TEXTURE2D(_TF_Noise, sampler_TF_Noise, q*.42-i.u.w*3.1).g; half a = smoothstep(0, .85, 1-sqrt(r)+(n-.5)*1.1+(m-.5)*.6)*saturate((1-r)*2.5); a *= c.a; /* a rag of mist, not a ball */ half3 col = lerp(_TF_FogCol.rgb, c.rgb*(1.06-.22*saturate(-q.y)), i.fog); return half4(col*a, a); }
                if (k < 1.5) { half a = saturate(1-sqrt(r)); a = a*a*(.35+.65*a)*c.a*i.fog; return half4(c.rgb*a, 0); }               // a glow, only adds
                if (k < 2.5) { half a = saturate(1-r); a = a*a*c.a*i.fog; return half4(c.rgb*a, 0); }                                  // light lying on the ground
                // a wing: two rounded lobes with a dark edge and a spot
                float2 w = q; float up = length((w-float2(.12, .28))*float2(1.05, 1.35)), dn = length((w-float2(-.02, -.42))*float2(1.5, 1.7)); float e = min(up-.78, dn-.62); clip(-e); half edge = smoothstep(-.02, -.24, e); half3 col = c.rgb*lerp(.16, 1, edge); col = lerp(col, c.rgb*.35, smoothstep(.13, .08, length(w-float2(.35, .35)))); col = lerp(_TF_FogCol.rgb, col, i.fog); return half4(col, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
