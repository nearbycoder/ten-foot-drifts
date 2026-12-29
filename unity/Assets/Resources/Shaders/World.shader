// Everything solid in the county. Colour, pattern, gloss and metal come from the mesh, the place says whether it is frozen, wet, lit or warm.
// Per instance (or per renderer through a MaterialPropertyBlock): _Tint colour factor (a: extra glow factor, 1 = normal), _State x lit 0..1, y thaw 0..1 or -1 = ask the climate map (1 = never any snow on it), z phase, w wobble.
Shader "TenFoot/World"
{
    Properties { _Tint("Tint", Vector) = (1,1,1,1) _State("State", Vector) = (0,-1,0,0) [HideInInspector] _Cull("Cull", Float) = 2 }
    HLSLINCLUDE
    #pragma target 3.5
    #include "Tenfoot.hlsl"
    CBUFFER_START(UnityPerMaterial)
    #if defined(UNITY_INSTANCING_ENABLED)
    float4 _Spare0, _Spare1;
    #else
    float4 _Tint, _State;
    #endif
    float _Cull;
    CBUFFER_END
    #if defined(UNITY_INSTANCING_ENABLED)
    UNITY_INSTANCING_BUFFER_START(Tfd)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
    UNITY_DEFINE_INSTANCED_PROP(float4, _State)
    UNITY_INSTANCING_BUFFER_END(Tfd)
    #define TINT UNITY_ACCESS_INSTANCED_PROP(Tfd, _Tint)
    #define STATE UNITY_ACCESS_INSTANCED_PROP(Tfd, _State)
    #else
    #define TINT _Tint
    #define STATE _State
    #endif
    struct Attributes { float3 pos : POSITION; float4 nor : NORMAL; half4 col : COLOR; half4 mat : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
    /// Where a vertex really is: wind, wobble, melting. clim comes back with the thaw of this very thing in r.
    float3 Place(Attributes v, float4 st, out half4 clim)
    {
        float3 ws = TransformObjectToWorld(v.pos); clim = ClimateAt(ws.xz); if (st.y >= 0) { clim.r = (half)st.y; clim.b *= step(st.y, .99); } float L = floor(v.mat.x*255+.5), t = _TF_Time.x;
        if (L == 17) { float2 w = _TF_Wind.xz; float a = (.02+.05*_TF_Wind.w+.012*length(w))*saturate(v.pos.y*.35+.1)*(1-.6*(1-clim.r)); ws += a*float3(sin(t*1.7+ws.x*.5+ws.y*.9), .35*sin(t*2.3+ws.z), cos(t*1.3+ws.z*.6+ws.y*.7)); ws.xz += w*.018*saturate(v.pos.y*.2)*(.6+.4*sin(t*.9+ws.x*.07+ws.z*.05)); }
        if (st.w > .001) { float k = st.w*v.pos.y*.10; ws.x += k*sin(t*11+st.z*6.28); ws.z += k*cos(t*9.3+st.z*6.28); ws.y += st.w*.05*v.pos.y*sin(t*17+st.z*6.28); }
        if (L == 0 && clim.r > .001) { ws.y -= clim.r*clim.r*.45; if (clim.r > .93) ws = float3(ws.x, -500, ws.z); } // caps of snow sink into what they lie on, and then there are none
        return ws;
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _LOW
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            // centroid: at the edge of a triangle the middle of the pixel can lie far outside it
            struct V { float4 cs : SV_POSITION; centroid float3 ws : TEXCOORD0; centroid float3 os : TEXCOORD1; centroid half4 n : TEXCOORD2; /* w: life */ centroid half4 on : TEXCOORD3; /* w: closed in */ centroid half4 col : TEXCOORD4; nointerpolation half4 mat : TEXCOORD5; centroid float4 at : TEXCOORD6; /* thaw, wet, metres above the floor, extra glow */ };
            V vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v); V o; float4 st = STATE, tint = TINT; half4 cl; o.ws = Place(v, st, cl); o.cs = TransformWorldToHClip(o.ws); o.os = v.pos; o.on = half4(v.nor.xyz, saturate(v.nor.w)); o.n = half4(TransformObjectToWorldNormal(v.nor.xyz), max((half)st.x, cl.g)); o.col = half4(ToLinear(v.col.rgb)*tint.rgb, v.col.a);
                float up = o.ws.y-GroundH(o.ws.xz); o.at = float4(cl.r, cl.b, up, tint.a); o.mat = v.mat; return o;
            }
            /// A lit room behind the glass: back wall, a lamp somewhere, furniture as dark shapes, curtains near the pane. Everything slides as you pass.
            half3 Room(float3 os, half3 on, half3 n, half3 v, half life, half3 base)
            {
                float3 T = normalize(cross(float3(0, 1, 0), (float3)n)+1e-4), To = normalize(cross(float3(0, 1, 0), (float3)on)+1e-4); float2 p = float2(dot(os, To), os.y); float2 par = -float2(dot(v, T), v.y)/max(dot(v, n), .22); float side = dot(on, float3(3.7, 0, 9.1));
                half4 who = Noise4L(float2(p.x*.061+side*.13, floor(p.y/2.7)*.37+side*.21), 0); half home = smoothstep(.34, .42, who.r), warm = saturate((who.g-.3)*2.2);
                float2 q = p+par*1.7; float2 cell = float2(q.x/2.9+side, q.y/2.7); float2 f = frac(cell)-.5; half pool = (half)exp(-dot(f*float2(2.0, 2.6)-float2(0, .55), f*float2(2.0, 2.6)-float2(0, .55))*1.5); half3 lamp = lerp(half3(1.0, .36, .075), half3(1.0, .60, .24), warm);
                half3 wall = lamp*(.20+1.15*pool)*(.8+.4*Noise4L(q*.21, 0).g); half h = Noise4L(float2(q.x*.17+side, .3), 0).r*.72+.12*step(.5, frac(q.x*.83)); half fur = smoothstep(.02, -.02, frac(q.y/2.7)-h*.62); wall *= 1-.78*fur;
                #if !defined(_LOW)
                float2 z = p+par*.14; half4 cn = Noise4L(float2(z.x*.13+side, floor(p.y/2.7)*.29+.7), 0); half cur = smoothstep(.55, .60, cn.g)*.9; half fold = (half)(.72+.28*sin(z.x*46+cn.r*20+sin(z.y*1.3)*.6)); wall = lerp(wall, lamp*(.42+.35*pool)*fold*lerp(half3(1, .82, .7), half3(1, .55, .45), saturate(cn.b*2)), cur);
                #endif
                return wall*(life*home*(.55+.45*base/max(max(base.r, base.g), .05)));
            }
            half4 frag(V i) : SV_Target
            {
                float L = floor(i.mat.x*255+.5); half3 gn = normalize(i.n.xyz), on = normalize(i.on.xyz), v = (half3)normalize(_WorldSpaceCameraPos-i.ws); float3 dx = ddx(i.os), dy = ddy(i.os); half shut = saturate(i.on.w)*TF_ON(4), life = saturate(i.n.w), thaw = saturate(i.at.x), wet = saturate(i.at.y);
                Skin s = SkinZero(); s.albedo = max(i.col.rgb, 0); s.n = gn; s.rough = 1-i.mat.z; s.metal = i.mat.w; half str = i.mat.y, occ = 1; half3 glow = s.albedo*(i.col.a*i.col.a*9*i.at.w); half height = .5, snowy = 1; half4 wn = Noise4(i.ws.xz*.083+i.ws.y*float2(.061, .047));
                if (L <= 15)
                {
                    Pattern q = PatternTri((int)(L+.25), i.os, on, dx, dy); s.albedo *= lerp(1, q.mul, str); s.n = normalize(gn+TransformObjectToWorldDir(q.bump, false)*str); s.rough = lerp(s.rough, saturate(s.rough+(q.rough-.62)*.8), str*TF_ON(3)); occ = lerp(1, q.ao, str); height = q.height;
                    if (L == 0) { s.through = half3(.22, .42, .62)*1.1; s.thick = .35; s.rough = .72; snowy = 0; s.albedo = lerp(s.albedo, half3(.80, .86, .95), .5); }
                    else if (L == 7) { half flake = Noise4(i.os.xz*.6+i.os.y*.43).g; s.rough = saturate(s.rough+(flake-.5)*.22*TF_ON(3)); s.albedo *= 1-.10*(flake-.5)*TF_ON(1); snowy = .85; }
                    else if (L == 12) { snowy = .30; s.through = .35; s.thick = .7; }
                }
                else if (L == 16 || L == 24) { half4 q = Noise4(i.os.xz*.9+i.os.y*.71); s.albedo *= 1+(q.g-.5)*.35*TF_ON(1); s.rough = saturate(s.rough+(q.g-.5)*.3*TF_ON(3)); }
                else if (L == 17)
                {
                    float2 u = abs(on.y) > .6 ? i.os.xz : i.os.xy+i.os.zz*.7; half4 q = Noise4(u*.9); s.albedo *= lerp(1, .5+q.g, TF_ON(1)); s.n = normalize(gn+(half3(q.g, q.r, q.g)-.5)*1.4*TF_ON(2)); s.through = half3(1.15, 1.25, .45); s.thick = .15; occ = .75+.25*q.g; s.albedo = lerp(s.albedo*half3(.72, .80, .86), s.albedo, thaw);
                }
                else if (L == 18) { s.rough = .04+.12*wn.g*TF_ON(3); s.albedo *= .30; s.metal = .25; snowy = .5; }
                else if (L == 21) { half4 q = Noise4(i.os.xy*2.1+i.os.z); s.albedo *= 1+(q.g-.5)*.18*TF_ON(1); s.through = half3(1.0, .32, .18)*.8; s.thick = .45; snowy = 0; }
                else if (L == 23) { half4 q = Noise4(i.os.xz*.35+i.os.y*.29); s.n = normalize(gn+(half3(q.g, q.r, q.b)-.5)*.5*TF_ON(2)); s.albedo *= lerp(1, .75+.5*q.r, TF_ON(1)); s.through = lerp(half3(.7, 1.0, 1.15), half3(1.1, .8, .45), step(s.albedo.b, s.albedo.r))*1.2; s.thick = .1; s.rough = saturate(s.rough+q.b*.35*TF_ON(3)); snowy = .6; }
                else if (L == 20) { half3 c = s.albedo; half k = life*(.94+.06*sin(_TF_Time.x*2.1+i.ws.x)); glow += c*c*k*(5.0+13.0*_TF_Time.z*_TF_Time.z)*i.at.w; s.albedo = c*(.45-.25*k); s.through = 1; s.thick = .2; snowy = .4; }
                else if (L == 22) { glow = s.albedo*(1.2+i.col.a*10)*i.at.w; snowy = .3; }
                else if (L == 19)
                {
                    half3 base = s.albedo; half fz = 1-thaw, fr = saturate(wn.g*1.6-.62+shut*.8)*fz; glow += Room(i.os, on, gn, v, life, base)*(1.35+1.9*_TF_Time.z*_TF_Time.z)*(1-fr*.35); s.albedo = lerp(half3(.012, .018, .028), half3(.45, .54, .64), fr*.5*(1-life*.7)); s.rough = .05+fr*.5; s.metal = .1; s.n = normalize(gn+(wn.rga-.5)*.02); snowy = .35;
                }
                // years of weather: dirt where the air never moves, streaks down walls, splashes near the ground
                half wall = saturate(1-abs(gn.y)*1.6);
                if (L <= 16 && L != 0)
                {
                    half age = saturate(shut*1.3-.15)*saturate(.3+1.4*wn.g), run = Noise4L(float2((i.ws.x+i.ws.z)*.27, i.ws.y*.021), 0).g; age += wall*smoothstep(.54, .78, run)*(.16+.4*shut)*step(L, 15)*(1-s.metal*.5); half low = saturate(1-i.at.z/(.35+wn.r*.9)); age = saturate(age+low*low*.55*step(-2, i.at.z)*wall)*TF_ON(1)*step(.02, str+shut);
                    s.albedo = lerp(s.albedo, s.albedo*half3(.44, .40, .34)+half3(.010, .009, .007), age*.7); s.rough = lerp(s.rough, .9, age*.5);
                }
                half ice = 1-thaw;
                // melting: first soaked, then dry
                [branch] if (wet > .01) { half w = wet*saturate(.55+wn.r+gn.y*.3); half pore = saturate(s.rough*1.4)*(1-s.metal); s.albedo *= 1-.42*w*pore; s.rough = lerp(s.rough, .16, w*.75*saturate(.4+gn.y*.6+wn.g*.4)); }
                #if defined(_SURFACE_NOSNOW)
                #else
                [branch] if (ice > .01 && snowy > 0)
                {   // snow lies on whatever looks up; thicker in the middle, with a soft lip, thin and patchy in shelter
                    half lay = gn.y+(s.n.y-gn.y)*.5+(wn.r-.5)*.42+(height-.5)*.30-shut*.55, edge = 1.36-snowy*.62; half k = smoothstep(edge, edge+.16, lay+ice*.12), lip = smoothstep(edge-.10, edge+.02, lay+ice*.12)*(1-k); k *= saturate(ice*1.5)*saturate(snowy*1.6);
                    half low = saturate(1-i.at.z/(.5+wn.g*1.3)); half frost = saturate(low*low*(.35+wn.r)*1.2+saturate(wn.g*1.8-.95)*.30*saturate(gn.y+.6))*ice*snowy*step(-2, i.at.z)*step(L, 18);
                    s.albedo = lerp(s.albedo, half3(.62, .70, .80), frost*.55); s.rough = lerp(s.rough, .78, frost*.6); occ *= 1-.35*lip*ice*snowy;
                    half3 sn = normalize(half3(gn.x*.45, max(gn.y, .3)+.35, gn.z*.45)+(half3(wn.g, .5, wn.a)-.5)*half3(.25, 0, .10)*TF_ON(2)); s.albedo = lerp(s.albedo, half3(.80, .855, .94)*(.95+.1*wn.g), k); s.n = normalize(lerp(s.n, sn, k)); s.rough = lerp(s.rough, .74, k); s.metal *= 1-k; s.through = lerp(s.through, half3(.20, .38, .58), k); s.thick = lerp(s.thick, .4, k); glow *= 1-k*.92;
                }
                #endif
                half2 so = ScreenOcc(i.cs); half open = 1-shut; s.occ = occ*open*so.x; s.shadow = SunShadow(i.ws)*lerp(1, open, .45)*so.y; half3 c = Shade(s, i.ws, v);
                if (L == 21 && TF_ON(6) > .5) { half nl = dot(s.n, (half3)_TF_SunDir.xyz); c += s.albedo*_TF_SunCol.rgb*s.shadow*half3(.34, .10, .05)*(saturate((nl+.4)/1.4)-saturate(nl)*.7); }
                return half4(min(max(ApplyFog(c+glow, i.ws), 0), 60), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); half4 c; float3 p = Place(v, STATE, c); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.nor.xyz), _LightDirection))); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); half4 c; return TransformWorldToHClip(Place(v, STATE, c)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; };
            V vert(Attributes v) { UNITY_SETUP_INSTANCE_ID(v); V o; half4 c; o.cs = TransformWorldToHClip(Place(v, STATE, c)); o.n = TransformObjectToWorldNormal(v.nor.xyz); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
