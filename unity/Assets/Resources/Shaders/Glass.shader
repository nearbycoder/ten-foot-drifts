// The cab windows: you can see who is driving. Reflections and sun on top of what is behind, frost creeping in from the edges, a little warm dash light at night. Owner: truck.
Shader "TenFoot/Glass"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" }
        Pass
        {
            Name "Glass" Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _LOW
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Tenfoot.hlsl"
            struct A { float3 pos : POSITION; float4 nor : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 os : TEXCOORD1; half3 n : TEXCOORD2; };
            V vert(A v) { V o; o.ws = TransformObjectToWorld(v.pos); o.cs = TransformWorldToHClip(o.ws); o.os = v.pos; o.n = (half3)TransformObjectToWorldNormal(v.nor.xyz); return o; }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n), v = (half3)normalize(_WorldSpaceCameraPos-i.ws); half ice = 1-saturate(ClimateAt(i.ws.xz).r), nv = saturate(dot(n, v)), fr = .04+.96*pow(1-nv, 5);
                half4 w = Noise4(i.os.zy*.61+i.os.x*.37); half low = saturate(1-(i.os.y-1.72)/.34), frost = saturate(low*low*(.35+1.3*w.g)+w.r*.9-.62)*ice; half mirror = step(1.22, abs(i.os.x));
                Skin s = SkinZero(); s.albedo = lerp(half3(.010, .013, .017), half3(.62, .70, .80), frost*.8); s.n = normalize(n+(w.rga-.5)*.02); s.rough = .05+frost*.55; s.metal = mirror*.8; s.rim = .4; s.shadow = SunShadow(i.ws);
                half3 c = Shade(s, i.ws, v); half a = saturate(max(.16+fr*.8, frost*.85)+mirror); half dash = saturate(1-abs(i.os.y-1.74)*3.2)*_TF_Time.z*(1-mirror); c += half3(1.0, .52, .18)*dash*.10;
                return half4(min(ApplyFog(c, i.ws), 40), a);
            }
            ENDHLSL
        }
    }
}
