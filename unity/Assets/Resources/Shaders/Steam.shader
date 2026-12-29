// Steam off the hot spring: cards that turn to the eye, rise, spread and thin out. Everything moves in the vertex shader.
Shader "TenFoot/Steam"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "IgnoreProjector"="True" }
        Pass
        {
            Name "Steam" Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha, Zero One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _LOW
            #include "Tenfoot.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Caustics.hlsl"
            struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 uv : TEXCOORD1; float eye : TEXCOORD2; };
            V vert(A i)
            {
                V o; float t = _TF_WetN.w, life = frac(i.c.x*7.31+t*(.045+.03*i.c.y)), size = lerp(1.1, 3.6, life)*(.7+.6*i.c.z); float3 c = i.p; c.y += life*(3.2+2.6*i.c.w); c.xz += _TF_Wind.xy*life*life*.9+.5*life*float2(sin(t*.6+i.c.x*40), cos(t*.5+i.c.y*40));
                float2 q = i.uv*2-1; float a = i.c.z*6.28+t*.08*(i.c.w-.5), s = sin(a), k = cos(a); q = float2(q.x*k-q.y*s, q.x*s+q.y*k)*size; float3 vs = TransformWorldToView(c); vs.xy += q; o.eye = -vs.z; o.cs = TransformWViewToHClip(vs); o.ws = mul(UNITY_MATRIX_I_V, float4(vs, 1)).xyz; o.uv = float4(i.uv, smoothstep(0, .18, life)*smoothstep(1, .35, life), i.c.x); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float2 q = i.uv.xy*2-1; half r = saturate(1-dot(q, q)); if (r <= 0) discard; float t = _TF_WetN.w; half n = SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, i.uv.xy*.42+i.uv.w*3.7+float2(0, -t*.012)).a*SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, i.uv.xy*.83-i.uv.w*2.1+float2(t*.009, -t*.02)).a; half a = r*r*smoothstep(.08, .55, n)*i.uv.z*.27;
                float raw = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.cs)); float behind = LinearEyeDepth(raw, _ZBufferParams); if (behind > .01) a *= saturate((behind-i.eye)*.6); a *= saturate((i.eye-1)*.5);
                float3 v = normalize(_WorldSpaceCameraPos-i.ws); half back = saturate(dot(-v, _TF_SunDir.xyz)); half3 c = Ambient(half3(0, .7, 0))*1.05+_TF_SunCol.rgb*(.22+.55*back*back*back)+half3(.01, .10, .09)*(.5+_TF_Time.z)*(1-i.uv.z*.3)+LampLight(i.ws, half3(0, 1, 0), v, .6, 1)*.6; return half4(ApplyFog(c, i.ws), a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
