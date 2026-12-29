// The whole sky, drawn by hand: no box, no picture. Hills round the edge so the world never just stops.
Shader "TenFoot/Sky"
{
    Properties { _Cloud("Cloud", Vector) = (.45, 1, 1, 0) _CloudLit("Lit", Color) = (1,1,1,1) _CloudDark("Dark", Color) = (.5,.5,.6,1) _Hills("Hills", Color) = (.3,.35,.45,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _LOW
            #include "Tenfoot.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Cloud; /* x cover 0..1, y wind speed, z how milky the high veil is, w the moon's size (0 = a sun) */ half4 _CloudLit, _CloudDark, _Hills;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float Hash(float3 p) { p = frac(p*.1031); p += dot(p, p.zyx+31.32); return frac((p.x+p.y)*p.z); }
            float Stars(float3 d, float n, float cut) { float3 q = d*n, f = floor(q); float h = Hash(f); if (h < cut) return 0; float3 o = float3(Hash(f+3.1), Hash(f+7.7), Hash(f+11.3))*.6+.2; float r = length(q-f-o); float m = (h-cut)/(1-cut); return exp(-r*r*90)*(.25+m*m*2.2)*(.8+.2*sin(_TF_Time.x*(2+h*5)+h*900)); }
            // every octave lies at its own angle and fades into its mean when it gets too fine to draw
            float Heap(float2 u, float f, float t)
            {
                float2 v = float2(u.x*.80-u.y*.60, u.x*.60+u.y*.80), w = float2(u.x*.31+u.y*.95, -u.x*.95+u.y*.31); half2 e = Noise4L(w*1.3+t*.7, 0).rg-.5; v += e*.07; float a = Noise4L(v+t, 0).r, b = lerp(Noise4L(w*2.7+e*.12-t*1.3, 0).r, .5, smoothstep(.5, 2.0, f*2.7)), c = lerp(Noise4L((v+w)*4.6+t*2, 0).g, .5, smoothstep(.4, 1.5, f*4.6));
                #if defined(_LOW)
                return a*.60+b*.25+c*.15;
                #else
                float g = lerp(Noise4L((v*.6-w)*13+t*3, 0).g, .5, smoothstep(.4, 1.5, f*13)); return a*.55+b*.23+c*.14+g*.08;
                #endif
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), L = _TF_SunDir.xyz; float3 c = SkyColour(d); float s = saturate(dot(d, L)), night = _TF_Time.z, fw = 256*max(fwidth(d.x/(abs(d.y)+.2)), fwidth(d.z/(abs(d.y)+.2)))*.1, veil = 0;
                float snow = _TF_Time.y;
                [branch] if (night > .05 && d.y > 0)
                {
                    float up = saturate(d.y*4)*night*night; float3 e = normalize(float3(.62, .42, -.66)); float band = dot(d, e); float n1 = Noise4L(d.xz*.32/(1+d.y)+.3, 0).r, n2 = Noise4L(d.xz*.9/(1+d.y)-.2, 0).g; float milk = exp(-band*band*16)*(.25+1.6*n1*n2);
                    c += up*milk*float3(.055, .062, .095)*(1-.9*smoothstep(.45, .62, n2)*exp(-band*band*90)); 
                    float st = Stars(d, 70, .93)*.55+Stars(d, 34, .975)*1.6; 
                    #if !defined(_LOW)
                    st += Stars(d, 150, .90-.10*milk*4)*.30;
                    #endif
                    float hue = Hash(floor(d*34)+5); c += st*up*lerp(float3(1, .84, .68), float3(.72, .84, 1.15), hue)*1.5;
                }
                // the sun, or the moon with its seas
                [branch] if (_Cloud.w < .01) c += _TF_SunCol.rgb*(smoothstep(.99962, .99982, s)*7+smoothstep(.9975, 1, s)*.25)*saturate(L.y*14+.9)*(1-night);
                else { float3 r = normalize(cross(float3(0, 1, 0), L)), u = cross(L, r); float2 m = float2(dot(d, r), dot(d, u))/_Cloud.w; float q = dot(m, m); if (q < 1.2 && dot(d, L) > 0) { float z = sqrt(max(1-q, 0)); half sea = Noise4L(m*.13+.37, 0).r*.65+Noise4L(m*.31+.1, 0).g*.35; float lit = saturate(dot(normalize(float3(m, z)), normalize(float3(-.35, .25, .9)))); c = lerp(c, lerp(half3(.95, .97, 1.0), half3(.42, .47, .56), smoothstep(.42, .60, sea))*lit*2.4, smoothstep(1, .93, q)); } c += _TF_SunCol.rgb*(pow(s, 900)*.8+pow(s, 60)*.10); }
                // aurora: curtains hung along a wandering line, walked through from the bottom up
                [branch] if (_TF_Time.w > .01 && d.y > .03)
                {
                    float3 a = 0; float t = _TF_Time.x;
                    #if defined(_LOW)
                    const int N = 10;
                    #else
                    const int N = 26;
                    #endif
                    float j = Hash12(i.cs.xy+frac(t)*0)*.9; float avg = 0;
                    for (int k = 0; k < N; k++)
                    {
                        float h = (k+j)/N, y = .75+h*h*1.15+h*.35; float2 p = d.xz*(y/(d.y+.16)); float2 wv = Noise4L(p*.043+float2(t*.0011, -t*.0007), 0).rb-.5; float line1 = p.y*.55+p.x*.22+wv.x*5.2+sin(p.x*.55+t*.05)*.35; float2 rib = Noise4L(float2(p.x*.62+wv.y*1.7+t*.004, line1*.021+t*.0009), 0).gr;
                        float f1 = abs(frac(line1*.66)-.5)*2; float edge = (1-f1)*(frac(line1*.66) > .5 ? 9.0 : 4.2); float sheet = exp(-edge*edge)*saturate(rib.x*3.0-.80); float fold = saturate(Noise4L(p*.024+t*.0006, 0).r*3.4-1.02); float bright = sheet*fold*exp(-h*2.6)*smoothstep(0, .05, h);
                        float3 col = lerp(float3(.10, 1.0, .42), float3(.16, .55, .95), smoothstep(.12, .55, h)); col = lerp(col, float3(.75, .18, .85), smoothstep(.45, 1, h)); col += float3(.9, .18, .4)*exp(-h*38)*.5; a += col*bright;
                    }
                    a *= 4.2/N; float g = saturate(d.y*7-.2)*(1-.35*d.y); c += a*g*_TF_Time.w*3.2; c += float3(.006, .030, .019)*_TF_Time.w*saturate(1-abs(d.y-.25)*2.2);
                }
                // two decks of cloud: heaps with bright rims, and a thin high veil
                [branch] if (d.y > .008)
                {
                    float t = _TF_Time.x*.0011*_Cloud.y; float2 u = d.xz/(d.y+.20)*.085; float k = Heap(u, fw*.085, t), cover = 1-_Cloud.x; float a = smoothstep(cover*.56+.18, cover*.56+.34, k), k2 = Heap(u+L.xz*.016+float2(0, .003), fw*.085, t); float lit = saturate((k-k2)*5.5+.50), thick = saturate((k-cover*.56-.24)*3.4), fade = smoothstep(.008, .15, d.y);
                    float3 cc = lerp(_CloudLit.rgb, _CloudDark.rgb, saturate(thick*.75+(.5-lit)*1.1+.10)); cc += _TF_SunCol.rgb*(pow(s, 7)*.40*(1-thick*.8)+pow(s, 40)*.9*(1-a)*a*4)*(1-snow*.8); cc += _TF_Glow.rgb*pow(s, 5)*.5; 
                    float2 w = d.xz/(d.y+.22)*float2(.045, .13); float ci = smoothstep(.50, .76, Heap(w+4.3, fw*.13, t*.6))*.34*_Cloud.z*fade; c = lerp(c, _CloudLit.rgb*1.05+_TF_Glow.rgb*pow(s, 12)*.7, ci); c = lerp(c, cc, a*fade*.95); veil = a*fade;
                }
                // three rows of hills, each fainter
                [branch] if (d.y < .22)
                {
                    float an = atan2(d.x, d.z)*.1591549; float3 haze = FogColour(normalize(float3(d.x, .02, d.z)));
                    for (int k = 2; k >= 0; k--)
                    {
                        float q = an*(1+k)+k*.37; float h = Noise4L(float2(q, .13+k*.21), 0).r*.62+Noise4L(float2(q*4, .41+k*.17), 0).r*.26+Noise4L(float2(q*16, .77), 0).g*.12; h = max(h-.33, 0)*(.12+.13*k)+.008+.010*k; float e = fwidth(d.y)+.0006, m = smoothstep(h+e, h-e, d.y); if (m <= 0) continue;
                        float rel = saturate(d.y/max(h, .001)); half rock = Noise4L(float2(q*22, d.y*9+k), 0).r; half3 face = lerp(_Hills.rgb*.55, _Hills.rgb*1.45, smoothstep(.42, .60, rock+rel*.12)); face += _TF_SunCol.rgb*.05*saturate(dot(normalize(d.xz), -L.xz)*.5+.6)*rel; c = lerp(c, lerp(face, haze, saturate(.18+.24*k+(1-rel)*.40+snow*.5)), m);
                    }
                    c = lerp(c, haze, smoothstep(.012, -.03, d.y));
                }
                [branch] if (TF_ON(10) > .5) c = lerp(c, _TF_FogCol.rgb+_TF_Glow.rgb*pow(s, 4)*.3, saturate(snow*.85*exp(-max(d.y, 0)*(2.4-1.6*snow)))*saturate(_TF_FogCol.a+.4))+AirGlow(_WorldSpaceCameraPos, d, 140);
                return half4(min(max(c, 0), 30), 1);
            }
            ENDHLSL
        }
    }
}
