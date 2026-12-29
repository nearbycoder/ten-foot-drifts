// Lays the moving light of nearby water over whatever stands in it or beside it: a box drawn round each wet place that reads the depth picture and brightens what is there.
Shader "TenFoot/Caustics"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-60" }
        Pass
        {
            Name "Caustics" Tags { "LightMode"="UniversalForward" } Blend DstColor One, Zero One ZWrite Off ZTest Always Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Tenfoot.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Caustics.hlsl"
            struct V { float4 cs : SV_POSITION; };
            V vert(float3 p : POSITION) { V o; o.cs = TransformWorldToHClip(TransformObjectToWorld(p)); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.cs); float raw = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                float3 ws = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); float3 lo = TransformWorldToObject(ws); if (any(abs(lo) > .5)) discard;
                // where two boxes overlap only the nearer water counts
                float3 me = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); float2 q = 0; float best = 1e5; int wn = min((int)_TF_WetN.x, 8); for (int k = 0; k < wn; k++) { float e = distance(ws.xz, _TF_Wet[k].xz)-_TF_Wet[k].w; if (e < best) { best = e; q = _TF_Wet[k].xz; } } if (distance(q, me.xz) > .25) discard;
                float3 dx = ddx(ws), dy = ddy(ws); float3 n = normalize(cross(dy, dx)+1e-7); if (dot(n, _WorldSpaceCameraPos-ws) < 0) n = -n; float far = distance(ws, _WorldSpaceCameraPos); half3 c = CausticRaw(ws, n)*saturate(1.4-far*.012); return half4(c*1.5/(1+Luma(c)*.6), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
