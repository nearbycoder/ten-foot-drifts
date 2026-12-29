// Lumps of snow that have come off the blade, drawn many at once. Owner: fx.
Shader "TenFoot/FxClod"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_instancing
        #include "FxAir.hlsl"
        struct A { float3 p : POSITION; float4 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Name "Clod" Tags { "LightMode"="UniversalForward" } Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 os : TEXCOORD2; half4 lamp : TEXCOORD3; half4 from : TEXCOORD4; half4 fog : TEXCOORD5; float up : TEXCOORD6; };
            V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.ws = TransformObjectToWorld(v.p); o.os = v.p; o.n = TransformObjectToWorldNormal(v.n.xyz); o.cs = TransformWorldToHClip(o.ws); float3 c = TransformObjectToWorld(float3(0, 0, 0)); half3 lc = 0; float3 from = 0; FxLamps(c+float3(0, .2, 0), lc, from); FxBeams(c+float3(0, .2, 0), lc, from); o.lamp = half4(lc, 1); o.from = half4(normalize(from+float3(0, .001, 0)), FxShadow(o.ws+o.n*.05)); o.fog = half4(FxFogCol(o.ws), FxFogAmount(o.ws)); o.up = o.ws.y-GroundH(c.xz)-SnowAt(c.xz).x; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 n0 = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, i.os.xy*.8+i.os.z*.55), n1 = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, i.os.zy*2.3+i.os.x*1.7); half3 N = normalize(i.n); N = normalize(N+half3(n0.b-.5, n0.a-.5, n1.b-.5)*1.1+half3(n1.a-.5, n1.b-.5, n0.a-.5)*.6); float3 V0 = normalize(_WorldSpaceCameraPos-i.ws); half3 L = _TF_SunDir.xyz; half sh = i.from.w, nl = dot(N, L), w = saturate(nl*.62+.38); w *= w; half3 sun = FxSunCol()*sh; half ao = saturate(.45+i.up*4);
                half3 c = sun*w+FxSky(N)*(.85+.4*n0.r)*ao+half3(.05, .11, .19)*(sun*.5+_TF_SkyMid.rgb*.4)*saturate(1-nl)*_TF_On[6]+i.lamp.rgb*saturate(dot(N, i.from.xyz)*.6+.4); half rim = pow(1-saturate(dot(N, V0)), 3); c += rim*(sun*.25+_TF_SkyMid.rgb*.25)*_TF_On[9]; c = FxTame(c, FxWhite(i.lamp.rgb))*half3(.90, .935, .975)*lerp(.82, 1.06, n1.r); c = lerp(c, i.fog.rgb, i.fog.a); return half4(min(c, 40), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); float3 p = TransformObjectToWorld(v.p); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.n.xyz), _LightDirection))); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; };
            V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.cs = TransformWorldToHClip(TransformObjectToWorld(v.p)); o.n = TransformObjectToWorldNormal(v.n.xyz); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformWorldToHClip(TransformObjectToWorld(v.p)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
