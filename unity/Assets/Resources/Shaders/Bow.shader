// The bow wave: a sheet of snow that climbs the blade, curls over forwards and leaves over the end in a torn plume. The mesh is a flat grid (x = across, y = along the curl); all of the shape is made here, from sixteen springs that Fx.cs runs. Owner: fx.
Shader "TenFoot/Bow"
{
    Properties { _Shell("Shell", Float) = 0 _ZW("ZWrite", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "FxAir.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Shell, _ZW;
        float4 _BowAt;    // xyz middle of the edge on the ground, w heading
        float4 _BowA;     // x half width, y sweep back per metre to the cast side, z vee 0..1, w cast -1 left, 0 both, 1 right
        float4 _BowB;     // x speed, y streaming (metres), z streaming sideways (metres), w throw (metres)
        float4 _BowC;     // x how much there is 0..1, y board height, z kind 0 blade 1 blower 2 rotary, w how far it has curled 0..1
        float4 _BowO;     // where the chute opens: right, up, forwards
        float4 _BowH[4];  // crest height over the ground, left to right
        float4 _BowD[4];  // depth of snow in front of it, left to right
        CBUFFER_END
        struct A { float4 p : POSITION; };
        // The wave from the side, z forwards and y up, both in shares: up the board, over, down to the lip, and back over the top.
        static const float2 PROFILE[9] = { float2(1.30, .00), float2(.66, .10), float2(.26, .42), float2(.20, .82), float2(.50, 1.06), float2(.98, .84), float2(.76, 1.20), float2(.26, 1.24), float2(-.10, .90) };
        #define LIP .625
        float2 Profile(float v)
        {
            float t = saturate(v)*7.999; int i = (int)t; float f = t-i; float2 a = PROFILE[max(i-1, 0)], b = PROFILE[i], c = PROFILE[i+1], d = PROFILE[min(i+2, 8)];
            return .5*(2*b+(c-a)*f+(2*a-5*b+4*c-d)*f*f+(3*b-a-3*c+d)*f*f*f);
        }
        float Spring(float4 h[4], float s) { float t = saturate(s*.5+.5)*14.999; int i = (int)t; float f = t-i; f = f*f*(3-2*f); int j = i+1; return lerp(h[i >> 2][i & 3], h[j >> 2][j & 3], f); }
        /// At the end it does not leave by, the wave starts from nothing.
        float NearEnd(float s) { return _BowA.w == 0 ? 1 : smoothstep(0, .55, 1+s*_BowA.w); }
        // A point of the wave in the space of the blade (x right, z forwards, y metres over the ground). air: 0 on the blade .. 1 landed. 
        float3 Wave(float2 g, out float air, out float2 flow, out float thick, out float3 rough)
        {
            float side = sign(g.x+1e-5), s = clamp(g.x, -1, 1), e = max(abs(g.x)-1, 0), W = _BowA.x, v = g.y, kind = _BowC.z; air = e; rough = 0; float3 p;
            if (kind > .5)
            {   // thrown: an arc from the chute, a rope at first and a cloud at the end
                float on = kind > 1.5 ? 1 : step(0, g.x*(_BowA.w < 0 ? -1 : 1)); float t = abs(g.x)*.5; air = t; float big = kind > 1.5 ? 1.7 : 1, a = (v+.02)*6.2831853*.98, T = kind > 1.5 ? 1.5 : 1.35, time = t*T; flow = float2(v*1.3+time*.3, time*8.5-_BowB.y*1.5);
                float3 o = kind > 1.5 ? float3(side*.8, 1.9, .5) : float3(side*abs(_BowO.x), _BowO.y, _BowO.z); float3 vel = float3(side*_BowB.w/T, 4.905*T-(o.y-.2)/T, -_BowB.x*.28); float3 c = o+vel*time; c.y -= 4.905*time*time;
                float3 d = normalize(vel-float3(0, 9.81*time, 0)), n1 = normalize(cross(d, float3(0, 0, 1))), n2 = cross(d, n1); float r = (.13+.80*t+.55*t*t)*big*_BowC.x*on; float lump = SAMPLE_TEXTURE2D_LOD(_FxNoise, sampler_FxNoise, flow*float2(.4166, .16), 2).r-.45; r *= 1+lump*(1.3+1.8*t); thick = lerp(1, .15, t);
                p = c+(n1*cos(a)*(1+.4*t)+n2*sin(a))*r; if (on < .5) p = o; return p;
            }
            float H = Spring(_BowH, s), D = Spring(_BowD, s); H = lerp(D+.05, H, NearEnd(s)); H = lerp(H, D+(H-D)*.62, _BowA.z*smoothstep(.45, 1, abs(s))); float curl = _BowC.w; float2 q = Profile(v); q.x *= lerp(1, lerp(.30, 1, curl), smoothstep(.72, 1.0, q.y)); float size = (.30+.52*H)*_BowC.x, rise = max(H-D, 0);
            // it leans over and rolls further the nearer it gets to the end it leaves by
            float out01 = _BowA.w == 0 ? abs(s) : saturate(s*_BowA.w*.5+.5), roll = out01*out01*.35*curl; float2 rc = float2(.5, .7); float2 l = q-rc; float sr, cr; sincos(roll, sr, cr); q = rc+float2(l.x*cr+l.y*sr, l.y*cr-l.x*sr)*(1+.18*out01);
            p.x = s*W; p.z = .06+q.x*size; p.y = D*saturate(1-max(q.y-1, 0))+max(q.y, 0)*rise; p.z -= lerp(max(s*_BowA.w, -1)*W*_BowA.y, abs(s)*W*.84-.3, _BowA.z);
            float cast = _BowA.w == 0 ? 1 : saturate(side*_BowA.w); float down = abs(v-LIP); flow = float2(p.x*1.0-_BowB.z*(_BowA.w == 0 ? side*smoothstep(0, .25, abs(s)) : _BowA.w), down*(1.2+H*1.6)+_BowB.y); thick = saturate(down*4.2+.12);
            if (e > 0)
            {   // over the end: it keeps some of the speed, rises a little, opens and comes apart
                float T = .40+.014*_BowB.x+.10*H, t = e*T; float3 vel = float3(side*_BowB.w/T*.8, .7+.08*_BowB.x+.35*H, -_BowB.x*.42); float a = e*2.6; float2 m = float2(p.z-(.06+.5*size), p.y-H*.72); float2 w; sincos(a, sr, cr); w = float2(m.x*cr+m.y*sr, m.y*cr-m.x*sr)*lerp(1, .62, e);
                float3 c = float3(p.x, H*.72, p.z-m.x)+float3(vel.x, vel.y, vel.z)*t; c.y -= 4.905*t*t; float3 thrown = c+float3(m.x*-.35*side*e, w.y, w.x); p = lerp(p, thrown, cast*smoothstep(0, .20, e)); flow.x += e*side*_BowB.w; thick *= lerp(1, .35, e); if (cast < .5) { air = 0; }
                p.y = max(p.y, .02);
            }
            float n = SAMPLE_TEXTURE2D_LOD(_FxNoise, sampler_FxNoise, flow*float2(.19, .21), 2.6).r-.47, n2 = SAMPLE_TEXTURE2D_LOD(_FxNoise, sampler_FxNoise, flow*float2(.55, .61)+.37, 2.4).g-.38; float lift = (n*.62+n2*.20)*(.25+.45*H)*smoothstep(0, .22, v)*smoothstep(1, .9, v)*(1+e*1.4)*_BowC.x; rough = float3(0, lift*.75, lift*.65*clamp((.7-v)*8, -1, 1)); return p+rough;
        }
        float3 ToWorld(float3 p, out float floorY) { float s, c; sincos(_BowAt.w, s, c); float2 xz = _BowAt.xz+float2(p.x*c+p.z*s, p.z*c-p.x*s); floorY = GroundH(xz); float y = lerp(_BowAt.y, floorY, .7); return float3(xz.x, max(y+p.y, floorY-.05), xz.y); }
        void Shape(float2 g, out float3 ws, out float3 N, out float3 T, out float4 info, out float2 flow)
        {
            float air, thick, a2, t2, fy; float2 f2; float3 k, kx, kv; float3 p = Wave(g, air, flow, thick, k), q = p-k; // the way it faces comes from the smooth wave: the lumps are painted on in the pixels
            float du = g.x > 1.92 ? -.06 : .06, dv = g.y > .95 ? -.04 : .04; float3 px = Wave(g+float2(du, 0), a2, f2, t2, kx)-kx, pv = Wave(g+float2(0, dv), a2, f2, t2, kv)-kv;
            float3 tu = (px-q)*sign(du), tv = (pv-q)*sign(dv), n = cross(tu, tv); float l = length(n); n = l > 1e-6 ? n/l : float3(0, 1, 0); tu = normalize(tu+float3(1e-5, 0, 0)); p += n*_Shell*(.05+.10*_BowC.x+air*.25);
            ws = ToWorld(p, fy); float s, c; sincos(_BowAt.w, s, c); N = float3(n.x*c+n.z*s, n.y, n.z*c-n.x*s); T = float3(tu.x*c+tu.z*s, tu.y, tu.z*c-tu.x*s); info = float4(g.y, air, thick, ws.y-fy);
        }
        struct BV { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 t : TEXCOORD2; float4 i : TEXCOORD3; float4 f : TEXCOORD4; half4 lamp : TEXCOORD5; half4 from : TEXCOORD6; half4 fog : TEXCOORD7; };
        BV Bvert(A v) { BV o; float2 flow; Shape(v.p.xy, o.ws, o.n, o.t, o.i, flow); { float s0 = clamp(v.p.x, -1, 1); o.f = float4(flow, v.p.x, _BowC.z > .5 ? 1 : smoothstep(.10, .36, Spring(_BowH, s0)-Spring(_BowD, s0)*.35)*smoothstep(.02, .45, NearEnd(s0))); } o.cs = TransformWorldToHClip(o.ws); half3 lc = 0; float3 from = 0; float3 at = o.ws+float3(0, .15, 0); FxLamps(at, lc, from); FxBeams(at, lc, from); lc = FxCap(lc); o.lamp = half4(lc, 1); o.from = half4(normalize(from+float3(0, .001, 0)), FxShadow(o.ws+o.n*.12)); o.fog = half4(FxFogCol(o.ws), FxFogAmount(o.ws)); return o; }
        half4 Paint(BV i, bool lid)
        {
            half4 n0 = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, i.f.xy*float2(.31, .27)), n1 = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, i.f.xy*float2(.93, .81)+.31), n2 = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, i.f.xy*float2(3.1, 2.7)+.17);
            float3 V0 = normalize(_WorldSpaceCameraPos-i.ws); half3 N = normalize(i.n), T = normalize(i.t), B = normalize(cross(N, T)); half2 slope = (n0.ba-.5)*1.1+(n1.ba-.5)*1.3+(n2.ba-.5)*.9; if (dot(N, V0) < 0) N = -N; half3 Nb = normalize(N-(T*slope.x+B*slope.y)*(.4+.6*_TF_On[2]));
            float v = i.i.x, air = i.i.y, blown = _BowC.z; half lumps = n0.r*.42+n1.g*.36+n2.g*.22; half thick = saturate(i.i.z*(.6+.9*lumps));
            // where it is thin it comes apart: at the lip, and more and more on the way down, in lumps and crumbs and never in panes
            half lip = blown > .5 ? 0 : saturate(1-abs(v-LIP)*7), tear = lip*.34+air*(blown > .5 ? .66 : 1.02)+(blown > .5 ? .17 : -.02)+.08*(1-_BowC.x)+(.5-n2.r)*(blown > .5 ? air*.4 : .14+air*.34)+(.5-n1.g)*air*.35; half solid = smoothstep(tear-.05, tear+.20+air*.40, lumps+.05);
            half edge = blown > .5 ? smoothstep(0, .05, air)*smoothstep(.72, .10, air)*.82 : smoothstep(0, .08, v)*smoothstep(1, .90, v)*smoothstep(.80, .16, air); half alpha = solid*edge*saturate(i.i.w*9+.25)*smoothstep(.06, .45, _BowC.x)*i.f.w;
            half nv = saturate(dot(normalize(i.n), V0)*(dot(i.n, V0) < 0 ? -1 : 1)); alpha *= lerp(1, smoothstep(.02, .40, nv), saturate(blown > .5 ? .85+air : air*1.6)); // no hard outline on something that is mostly air
            if (_Shell > 0) { half crumb = smoothstep(.50, .72, n2.r*.55+n2.g*.45+.14*lip+.10*n1.r); alpha = crumb*i.f.w*edge*(.30+.45*lip+.30*air)*smoothstep(.10, .60, nv)*_BowC.x*saturate(1.2-_Shell*.30)*saturate(i.i.w*3)*smoothstep(.15, .45, v); thick *= .5; }
            else alpha = smoothstep(.06, lerp(.66, 1, saturate(air*2.5)), alpha);
            if (blown > .5) alpha *= lerp(.74, .10, saturate(air*3)); // the jet is mostly loose powder: the puffs carry it
            if (lid) { clip(blown > .5 ? -1 : alpha-.90); return 0; } clip(alpha-.02); // behind loose powder the air is still full of powder: only what is solid may hide it
            half3 L = _TF_SunDir.xyz; half sh = i.from.w, nl = dot(Nb, L), w = saturate(nl*.70+.30); w *= lerp(1, w, .6); half3 sun = FxSunCol()*sh; half deep = blown > .5 ? 0 : smoothstep(.10, .32, v)*smoothstep(.64, .48, v)*_BowC.w; half3 cave = lerp(half3(1, 1, 1), half3(.50, .64, .84), deep); // the inside of the curl is blue
            half3 alb = half3(.92, .95, .985); half3 sky = FxSky(Nb)*cave*lerp(.85, 1.12, n1.r); half back = saturate(dot(-V0, normalize(L+N*.35))); back = back*back*back*.8+.22*saturate(-dot(N, L)); half through = (1-thick)*_TF_On[6];
            half3 c = sun*(w*lerp(half3(1, 1, 1), cave, .6)+back*through*half3(.70, .88, 1)*.6)+sky+half3(.05, .11, .19)*(sun*.4+_TF_SkyMid.rgb*.5)*(.4+through);
            half ln = dot(Nb, i.from.xyz); c += i.lamp.rgb*(saturate(ln*.6+.4)+through*(.35+.4*saturate(-ln))); half3 H = normalize(L+V0); half gl = saturate(n2.r*n2.g*4-1.75)*pow(saturate(dot(Nb, H)), 6); c += pow(1-nv, 3)*_TF_On[9]*(sun*.12+_TF_SkyMid.rgb*.22)*cave;
            c = FxTame(c, FxWhite(i.lamp.rgb))*alb*lerp(.70, 1.06, smoothstep(.22, .62, lumps)); c += gl*sun*.8;
            c = lerp(c, i.fog.rgb, i.fog.a); return half4(min(c, 40)*alpha, alpha);
        }
        ENDHLSL
        Pass
        {
            Name "Lid" Tags { "LightMode"="SRPDefaultUnlit" } ZWrite [_ZW] ZTest LEqual Offset 1, 1 ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex Bvert
            #pragma fragment frag
            half4 frag(BV i) : SV_Target { if (_ZW < .5) discard; return Paint(i, true); }
            ENDHLSL
        }
        Pass
        {
            Name "Bow" Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Bvert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            half4 frag(BV i) : SV_Target { return Paint(i, false); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct V { float4 cs : SV_POSITION; float4 i : TEXCOORD0; float2 f : TEXCOORD1; };
            V vert(A v) { V o; float3 ws, n, t; Shape(v.p.xy, ws, n, t, o.i, o.f); o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, _LightDirection, _LightDirection))); return o; }
            half4 frag(V i) : SV_Target { half l = SAMPLE_TEXTURE2D(_FxNoise, sampler_FxNoise, i.f*float2(.31, .27)).r; clip(l-.12-i.i.y*.75-(1-_BowC.x)*.6); return 0; }
            ENDHLSL
        }
    }
}
