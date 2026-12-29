// Light you can see in the air. Passes 0 to 2 cover the picture (walk, soften, lay), pass 3 is for soft light shapes with a mesh: windows and street lamps.
Shader "TenFoot/Shafts"
{
    Properties { _Tint("Tint", Color) = (1,.8,.5,1) _Form("Form", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "IgnoreProjector"="True" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Tenfoot.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        TEXTURE2D(_TF_Rip); SAMPLER(sampler_TF_Rip); float4 _TF_Shaft; // x steps towards the sun, y steps through the beams, z reach, w seconds
        float4 _TF_Cone[8], _TF_ConeCol[8]; int _TF_ConeN; // street lamps near the eye: lamp xyz, height over the road
        float EyeRay(float2 uv, out float3 v)
        {
            float raw = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
            v = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP)-_WorldSpaceCameraPos; float len = length(v); v /= max(len, 1e-4); return len;
        }
        half Wisp(float3 p, float t) { half a = SAMPLE_TEXTURE2D_LOD(_TF_Rip, sampler_TF_Rip, p.xz*.031+p.y*float2(.021, .013)+t*float2(.006, .004), 0).a, b = SAMPLE_TEXTURE2D_LOD(_TF_Rip, sampler_TF_Rip, float2(p.x-p.z, p.y*1.6)*.047+t*float2(-.011, -.007), 0).a; return a*b*2.6; }
        ENDHLSL
        Pass
        {   // rgb light in the air in front of this pixel, a how far the pixel is
            Name "Walk" Tags { "LightMode"="TenFootShafts" } ZWrite Off ZTest Always Cull Off Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 frag(Varyings i) : SV_Target
            {
                float3 v, eye = _WorldSpaceCameraPos; float len = EyeRay(i.texcoord, v), jit = InterleavedGradientNoise(i.positionCS.xy, 0), t = _TF_Shaft.w; half3 sum = 0; float thick = saturate(_TF_Fog.x*70+.18+_TF_Time.y*.35);
                int n = (int)_TF_Shaft.x; if (n > 0)
                {   // short steps near the eye, long ones far away; every step asks the shadow map whether the sun gets there
                    float reach = min(len, _TF_Shaft.z), s = 0;
                    [loop] for (int k = 0; k < n; k++)
                    {
                        float q = (k+jit)/n, at = reach*q*q, wide = reach*2*q/n; float3 p = eye+v*at; float lit = 1;
                        #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                        if (_TF_On[5] > .5) { float4 sc = TransformWorldToShadowCoord(p); lit = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, sc.xyz); lit = (sc.z <= 0 || sc.z >= 1) ? 1 : lit; }   // without shadows the haze stays and only the shafts in it go
                        #endif
                        s += lit*wide*(.25+1.2*Wisp(p, t))*exp(-max(p.y-_TF_Fog.z, 0)*.012-at*.022);
                    }
                    float c = dot(v, _TF_SunDir.xyz), g = .60, ph = (1-g*g)/pow(max(1+g*g-2*g*c, .02), 1.5)*.25; sum += _TF_SunCol.rgb*(half)(s*min(ph, 1.25)*.0095*thick);
                }
                int m = (int)_TF_Shaft.y; float power = Luma(_TF_BeamCol[0].rgb)+Luma(_TF_BeamCol[1].rgb);
                if (m > 0 && power > .001)
                {   // both headlights in one walk through the ball of air that they can reach
                    float3 a = _TF_Beam[0].xyz, b = _TF_Beam[2].xyz, dir = normalize(_TF_Beam[1].xyz+_TF_Beam[3].xyz+1e-5); float range = max(_TF_Beam[0].w, 1), rad = range*.55; float3 o = eye-((a+b)*.5+dir*range*.45); float bb = dot(o, v), cc = dot(o, o)-rad*rad, dd = bb*bb-cc;
                    if (dd > 0)
                    {
                        dd = sqrt(dd); float t0 = max(-bb-dd, 0), t1 = min(-bb+dd, len), st = (t1-t0)/m; half3 s = 0;
                        if (st > 0) [loop] for (int k = 0; k < m; k++)
                        {
                            float3 p = eye+v*(t0+(k+jit)*st); half w = .15+1.9*Wisp(p*2.2, t*2.4); float3 q = p-a; float l = length(q), c = dot(q/max(l, .01), _TF_Beam[1].xyz); s += _TF_BeamCol[0].rgb*(half)(smoothstep(_TF_Beam[1].w, lerp(_TF_Beam[1].w, 1, .75), c)*saturate(1-l/range)/(1+l*l*.028)*w);
                            q = p-b; l = length(q); c = dot(q/max(l, .01), _TF_Beam[3].xyz); s += _TF_BeamCol[1].rgb*(half)(smoothstep(_TF_Beam[3].w, lerp(_TF_Beam[3].w, 1, .75), c)*saturate(1-l/range)/(1+l*l*.028)*w);
                        }
                        sum += s*(half)(st*.030*(.35+.65*thick)*(.18+.82*saturate(max(_TF_Time.z*1.2, _TF_Time.y*.55))));
                    }
                }
                for (int j = 0; j < _TF_ConeN; j++)
                {   // under a street lamp: where the ray comes closest to the pole, and how thick the cone is there
                    float4 L = _TF_Cone[j]; float vv = max(dot(v.xz, v.xz), .004); float2 w = eye.xz-L.xz; float at = clamp(-dot(w, v.xz)/vv, 0, len); float3 p = eye+v*at; float dy = L.y-p.y; if (dy < -.3 || dy > L.w+.5) continue;
                    float r = .16+max(dy, 0)*.52; float2 d = p.xz-L.xz; float d2 = dot(d, d)/(r*r); if (d2 > 3) continue; sum += (half3)(_TF_ConeCol[j].rgb*(exp(-d2*2.1)*min(r/sqrt(vv), 5)*saturate(dy*3+1)*saturate((L.w+.5-dy)*.8)/(1+dy*dy*.22)*(.25+1.5*Wisp(p*1.8, t*2))*.050*(.4+.6*thick)));
                }
                return half4(min(sum, 4), min(len, 2000));
            }
            ENDHLSL
        }
        Pass
        {   // rubs out the grain without rubbing over edges
            Name "Soften" Tags { "LightMode"="TenFootShafts" } ZWrite Off ZTest Always Cull Off Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 frag(Varyings i) : SV_Target
            {
                float2 px = _BlitTexture_TexelSize.xy; float m = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, i.texcoord, 0).a; float3 s = 0; float w = 0;
                for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { float4 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, i.texcoord+px*float2(x, y), 0); float k = exp(-abs(q.a-m)/(.06*m+.15)); s += q.rgb*k; w += k; } return half4(s/max(w, 1e-4), m);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Lay" Tags { "LightMode"="TenFootShafts" } ZWrite Off ZTest Always Cull Off Blend One One ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 frag(Varyings i) : SV_Target
            {
                float3 v; float len = min(EyeRay(i.texcoord, v), 2000), w = 1e-4; float3 s = 0; float2 px = _BlitTexture_TexelSize.xy, f = i.texcoord*_BlitTexture_TexelSize.zw-.5, b = floor(f); f -= b;
                for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) { float4 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, (b+float2(x, y)+.5)*px, 0); float k = (x ? f.x : 1-f.x)*(y ? f.y : 1-f.y)*exp(-abs(q.a-len)/(.05*len+.2))+1e-4; s += q.rgb*k; w += k; }
                return half4(s/w+(InterleavedGradientNoise(i.positionCS.xy, 1)-.5)*.0015, 0);
            }
            ENDHLSL
        }
        Pass
        {   // a soft body of light: uv.x along it 0..1, uv.y seed, normals point out of its sides, colour = tint
            Name "Shape" Tags { "LightMode"="UniversalForward" } ZWrite Off Cull Off Blend One One ColorMask RGB
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 uv : TEXCOORD2; };
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint, _Form;
            CBUFFER_END
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = float3(i.uv, -TransformWorldToView(o.ws).z); return o; }
            half4 frag(V i) : SV_Target
            {
                if (_TF_On[10] < .5) discard; float3 v = normalize(_WorldSpaceCameraPos-i.ws); half e = abs(dot(normalize(i.n), v)); half a = e*e*(3-2*e); a *= smoothstep(0, .04, i.uv.x)*(1-i.uv.x)*(1-i.uv.x*.6); a *= .35+1.3*Wisp(i.ws*1.6+i.uv.y*17, _TF_Shaft.w*2);
                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.cs)), _ZBufferParams); if (behind > .01) a *= saturate((behind-i.uv.z)*.7); a *= saturate((i.uv.z-.6)*.5)*saturate(1.6-i.uv.z*.012); half thaw = ClimateAt(i.ws.xz).g; a *= lerp(1, thaw, _Form.x)*(.35+.65*saturate(_TF_Time.z+_TF_Time.y*.5+_Form.y)); return half4(_Tint.rgb*(a*_Tint.a), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
