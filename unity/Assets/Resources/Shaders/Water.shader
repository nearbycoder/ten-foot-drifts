// Everything wet: 0 the hot spring, 1 the lake once its ice has gone, 2 meltwater streams, 3 puddles.
Shader "TenFoot/Water"
{
    Properties { _Kind("Kind", Float) = 0 _Clear("Look through", Float) = 0 _Shape("Shape", Vector) = (0,0,1,1) _Amount("Amount", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" }
        Pass
        {
            Name "Water" Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha, Zero One ZWrite On Cull Back Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _LOW
            #include "Tenfoot.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Caustics.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Shape; float _Kind, _Clear, _Amount;
            CBUFFER_END
            float4 _TF_Isle[6]; int _TF_IsleN; // floes that stay, because somebody lives on them: xz, radius
            struct A { float3 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 c : TEXCOORD1; float4 uv : TEXCOORD2; };  // uv.z thaw here, uv.w wave height

            float Swell(float2 p, float t) { return sin(p.x*.23+p.y*.11+t*.8)*.4+sin(p.y*.31-p.x*.14-t*.95)*.35+sin(p.x*.71+p.y*.53+t*1.7)*.15+sin(p.y*.93-p.x*.6+t*2.1)*.1; }
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p); o.c = i.c; float t = _TF_WetN.w, h = 0, thaw = 1; float d = distance(o.ws, _WorldSpaceCameraPos);
                if (_Kind > .5) thaw = ClimateAt(o.ws.xz).r;
                if (_Kind < .5) { h = Swell(o.ws.xz*3.1, t*1.6)*.02*i.c.r; }
                else if (_Kind < 1.5) { h = Swell(o.ws.xz, t)*.045; h *= saturate(i.c.r*8); }
                else o.ws.y += d*.0012;    // far away the ground is drawn coarser than it is
                o.ws.y += h; o.cs = TransformWorldToHClip(o.ws); o.uv = float4(i.uv, thaw, h); return o;
            }
            half3 Sky(float3 d) { half3 c = SkyColour(d); if (_TF_Time.w > .01) c += Aurora(d, _TF_WetN.w)*_TF_Time.w; return c; }
            float2 Slope(float2 p, float t, float detail)
            {
                float2 a = SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, p*.083+t*float2(.011, .017)).rg-.5, b = SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, float2(p.x*.8+p.y*.6, p.y*.8-p.x*.6)*.21-t*float2(.023, .013)).rg-.5, c = SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, float2(p.x*.6-p.y*.8, p.y*.6+p.x*.8)*.57+t*float2(.031, -.041)).rg-.5;
                return a+b*.8+c*.6*detail;
            }
            float Depth01(float2 uv) { float r = SampleSceneDepth(uv); return r; }
            float3 Behind(float2 uv, float raw)
            {
                #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
            }
            half4 frag(V i) : SV_Target
            {
                float t = _TF_WetN.w; float3 v = _WorldSpaceCameraPos-i.ws; float dist = length(v); v /= dist; float2 p = i.ws.xz, suv = GetNormalizedScreenSpaceUV(i.cs); half fine = exp(-dist*.012), thaw = i.uv.z, edge = i.c.r; half foam = 0, body = 1, floe = 0, floeEdge = 0, shelf = 0; float in1 = -1; float2 g; half3 deep, shallow; half3 absorb = half3(1.1, .22, .16);
                half shade = SunShadow(i.ws); half3 amb = Ambient(half3(0, 1, 0)), sun = _TF_SunCol.rgb*shade*saturate(_TF_SunDir.y*1.5+.15), lit = sun*.45+amb;
                if (_Kind < .5)
                {   // the spring: small busy ripples, and rings where it bubbles up
                    g = Slope(p*2.6, t*1.6, fine)*.42; float2 q = p-_Shape.xy; for (int k = 0; k < 3; k++) { float2 c = q-_Shape.z*.38*float2(sin(k*2.1+1), cos(k*2.1+1)); float l = length(c)+.01, ph = l*7-t*4.2-k*2; g += c/l*(cos(ph)*.10*exp(-l*1.1)); }
                    deep = half3(.010, .20, .235); shallow = half3(.10, .62, .56); absorb = half3(1.5, .16, .13);
                }
                else if (_Kind < 1.5)
                {
                    half open = smoothstep(.12, .75, thaw); if (open <= .001) discard; g = Slope(p*.62, t, fine)*(.55*fine+.12); float2 dv = p-_TF_Truck.xz; float dl = length(dv)+.01; g += dv/dl*(sin(dl*3.2-t*6)*.22*exp(-dl*.35)*step(dl, 22)); // the truck pushes rings out
                    deep = half3(.010, .052, .070); shallow = half3(.06, .23, .22); absorb = half3(.9, .28, .22);
                    // ice floes: plates of a cracked sheet, shrinking until only a few are left
                    float2 d0 = p+t*float2(.05, .035)*open, wp = d0+(SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, d0*.05).rg-.5)*1.4, cell = floor(wp/5.5), f = wp/5.5-cell; float m1 = 9, m2 = 9; float2 id = 0;
                    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 o = float2(x, y), h = W_Hash(cell+o+31), r = o+.5+(h-.5)*.8-f; float d = dot(r, r); if (d < m1) { m2 = m1; m1 = d; id = h; } else m2 = min(m2, d); }
                    float isle = -9; for (int k = 0; k < _TF_IsleN; k++) { float2 q = p-_TF_Isle[k].xy; isle = max(isle, _TF_Isle[k].z+(SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, q*.035+k*.37).a-.5)*3.2-length(q)); }
                    float gap = sqrt(m2)-sqrt(m1), need = lerp(-.05, 1.35, open)*(.55+.9*id.x)-(id.y > .86 ? .62 : 0); in1 = max(isle > -1.2 ? -1 : min(gap-need*.62, (edge-.085)*7), isle*.18); // none aground in the shallows
                    floe = smoothstep(0, .012+dist*.0006, in1); floeEdge = floe*smoothstep(.16, .02, in1); shelf = (half)((1-floe)*smoothstep(-.17, -.01, in1)); body = lerp(saturate(open*4), 1, floe);
                    foam = saturate(1-abs(in1)*22)*.25*(1-floe)*fine;
                }
                else if (_Kind < 2.5)
                {   // a stream: widens from nothing, runs downhill, white where it hurries
                    float w = smoothstep(.25, 1, thaw)*_Amount, across = abs(i.uv.x)+(SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, float2(i.uv.y*.11, i.c.b)).b-.5)*.5; body = smoothstep(w, w*.72, across); if (body < .01 || w < .03) discard; edge = saturate(1-across/max(w, .05));
                    float run = i.uv.y-t*(1.5+i.c.g*2.4); float2 q = float2(i.uv.x*1.4, run); g = (SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, q*float2(.35, .16)).rg-.5)*.7+(SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, float2(i.uv.x*1.1+.4, i.uv.y*.31-t*.8)).rg-.5)*.6*fine;
                    float white = SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, float2(i.uv.x*.55, run*.12)).b*SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, float2(i.uv.x*.9+.3, run*.31)).b; foam = smoothstep(.34-i.c.g*.16, .52, white)*(.35+i.c.g)+smoothstep(.35, .05, edge)*smoothstep(.42, .6, SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, float2(i.uv.x*.8, run*.4)).b)*.8;
                    deep = half3(.035, .10, .105); shallow = half3(.09, .20, .19); absorb = half3(.8, .3, .25);
                }
                else
                {   // a puddle: a dark film with the sky in it
                    float n = SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, p*.16).b-.5, r = i.uv.x+n*.55; body = smoothstep(.86, .70, r)*smoothstep(.35, .8, thaw)*(1-.6*smoothstep(.95, 1, thaw)*step(i.c.b, .35)); if (body < .01) discard; edge = saturate(1-r); g = Slope(p*1.4, t*.5, fine)*.07; deep = half3(.03, .035, .04); shallow = half3(.06, .06, .06);
                }
                // a floe is a slab, not a stain: where the line of sight comes in under its lid, you see its broken side
                float2 px = ddx(p), py = ddy(p), dIn = float2(ddx(in1), ddy(in1)); float det = px.x*py.y-px.y*py.x; float2 up = abs(det) > 1e-9 ? float2(dIn.x*py.y-dIn.y*px.y, dIn.y*px.x-dIn.x*py.x)/det : 0; float lid = in1+clamp(dot(up, v.xz/max(v.y, .12))*.34, -.45, .45); float soft = max(fwidth(lid), .012); half side = (half)(floe*(1-smoothstep(-soft, soft, lid)));
                half3 n = normalize(half3(g.x, 1, g.y)); if (_TF_On[2] < .5) n = half3(0, 1, 0); n = normalize(lerp(n, half3(0, 1, 0), floe));
                half fr = .02+.98*pow(1-saturate(dot(n, v)), 5); float3 r = reflect(-v, n); r.y = abs(r.y)+.02; half3 sky = Sky(normalize(r)); half4 m = TF_Reflect(i.cs, i.ws, n, .12+.25*(1-fine)); half3 mir = lerp(sky, m.rgb, m.w); fr = min(1, fr+m.w*(_Kind > .5 && _Kind < 1.5 ? .17 : .07));
                // what is under it
                half3 c, scatter = shallow*lit; half a = 1; float path = lerp(.15, 2.2, edge)/max(v.y, .25);
                if (_Kind > .5 && _Kind < 1.5) { c = lerp(shallow, deep, smoothstep(0, .35, edge))*lit; a = lerp(.55, 1, saturate(edge*9)); }
                else if (_Clear > .5)
                {
                    float2 uv = suv+g*(.10*saturate(3/dist)); float raw = Depth01(uv); float3 b = Behind(uv, raw); if (dot(b-i.ws, v) > 0) { uv = suv; raw = Depth01(uv); b = Behind(uv, raw); }
                    float through = min(length(b-i.ws), 14); half3 under = SampleSceneColor(uv), web = 0; float depth = max(0, i.ws.y-b.y); if (_Kind > 1.5) through = min(through, .5);
                    if (_Kind < .5) { web = CausticRaw(float3(b.x, min(b.y, i.ws.y-.08), b.z), half3(0, 1, 0)); web /= 1+Luma(web)*.4; under = under*(1+web*2); web *= half3(.22, .46, .42)*exp(-depth*.35); foam = max(foam, smoothstep(.22, .02, depth+(.12*sin(t*1.3+p.x*2+p.y))*.4)*smoothstep(.40, .62, SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, p*.35+t*.01).b+.12)); }
                    half3 keep = exp(-absorb*through*(_Kind < .5 ? .85 : 1.4)); c = under*keep+lerp(scatter, deep*lit*2, saturate(depth*.45))*(1-keep.g*.55-keep.r*.45)+web;   // the net of light stays readable through a metre or two of water
                    a = body; if (_Kind > 2.5) c = under*.55;
                }
                else
                {
                    half3 web = _Kind < .5 ? CausticRaw(i.ws-float3(g.x*.5, .3, g.y*.5), half3(0, 1, 0)) : 0; c = lerp(shallow, deep, saturate(edge*1.1))*lit+web*shallow*.7; a = _Kind < .5 ? lerp(.45, .92, saturate(edge*2.5)) : body*(_Kind < 2.5 ? .62 : .5); a = max(a, fr*body);
                    if (_Kind < .5) foam = max(foam, smoothstep(.14, .02, edge)*smoothstep(.40, .62, SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, p*.35+t*.01).b+.12));
                }
                if (_Kind < .5) c += half3(.015, .20, .18)*(.25+_TF_Time.z*.55)*saturate(edge*2+.2);   // warm from below, and a little magic at night
                c += half3(.05, .26, .29)*lit*shelf*shelf; c = lerp(c, mir, fr);   // the foot of a floe shines up through the water
                // sun and lamps on it
                float3 hv = normalize(v+_TF_SunDir.xyz); float s = saturate(dot(hv, normalize(float3(n.x*1.3, n.y, n.z*1.3)))); c += _TF_SunCol.rgb*shade*(pow(s, 1400)*24+pow(s, 160)*.5)*(1-floe);
                int ln = min(_TF_LampN, 12); for (int k = 0; k < ln; k++) { float3 l = _TF_Lamp[k].xyz-i.ws; float d2 = dot(l, l), rg = _TF_Lamp[k].w*2.2; if (d2 > rg*rg) continue; float ls = saturate(dot(normalize(l*rsqrt(d2)+v), n)); half at = saturate(1-d2/(rg*rg)); c += _TF_LampCol[k].rgb*(at*at*(pow(ls, 260)*2.2+pow(ls, 24)*.05)); }
                if (floe > .001)
                {   // snow-dusted ice, drifted by the wind, with a bright broken rim, blue sides and blue under it
                    half4 rip = SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, p*.23), rip2 = SAMPLE_TEXTURE2D(_TF_Rip, sampler_TF_Rip, p*.071+.3); half grain = rip.b; half3 fn = normalize(half3((rip.r-.5)*.55+(rip2.r-.5)*.75-up.x*floeEdge*1.6, 1, (rip.g-.5)*.55+(rip2.g-.5)*.75-up.y*floeEdge*1.6)); half fl = saturate(dot(fn, _TF_SunDir.xyz)*1.25+.08);
                    half bare = smoothstep(.50, .30, grain*.5+rip2.b*.5); half3 ice = lerp(half3(.84, .90, .95), half3(.34, .56, .66), bare); half3 il = ice*(_TF_SunCol.rgb*shade*fl*.74+Ambient(fn)*.88); il = lerp(il, mir, bare*fr*.6+.03); il += floeEdge*.10*lit;
                    half3 wallC = lerp(half3(.10, .34, .42), half3(.42, .72, .80), saturate(lid*3+.9+grain*.4))*(sun*.35+amb*.9); il = lerp(il, wallC, side); c = lerp(c, il, floe); a = max(a, floe);
                }
                foam = saturate(foam); c = lerp(c, half3(.86, .93, .95)*(sun*.75+amb), foam*.85); a = saturate(max(a, foam*body));
                // the edge melts into the bank instead of cutting it
                if (_Clear > .5 && _Kind < 1.5) { float raw = Depth01(suv); float gapd = length(Behind(suv, raw)-_WorldSpaceCameraPos)-dist; a *= saturate(gapd*7+.05); }
                return half4(ApplyFog(max(c, 0), i.ws), a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
