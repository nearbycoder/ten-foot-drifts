// The county's floor and ten feet of snow: one surface. See Land.hlsl for its shape, LandView.cs for the maps it reads.
Shader "TenFoot/Land"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _LOW
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Land.hlsl"
            #include "LandPaint.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 info : TEXCOORD1; };
            V vert(LandIn v) { V o; o.ws = LandPos(v.pos, o.info); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target { return half4(LandColour(i.ws, i.info, i.cs), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Land.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(LandIn v) : SV_POSITION { float3 i, p = LandPos(v.pos, i); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, float3(0, 1, 0), _LightDirection))); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Land.hlsl"
            float4 vert(LandIn v) : SV_POSITION { float3 i; return TransformWorldToHClip(LandPos(v.pos, i)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Land.hlsl"
            struct V { float4 cs : SV_POSITION; float2 p : TEXCOORD0; };
            V vert(LandIn v) { V o; float3 i, w = LandPos(v.pos, i); o.cs = TransformWorldToHClip(w); o.p = w.xz; return o; }
            half4 frag(V i) : SV_Target { float k = NearK(i.p); float2 s = GroundLean(i.p)+Lean(i.p, k, lerp(1.0, .3, k))*saturate(1-ClimateAt(i.p).r); return half4(normalize(half3(-s.x, 1, -s.y)), 0); }
            ENDHLSL
        }
    }
}
