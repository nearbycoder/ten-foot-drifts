#ifndef TF_LANDPAINT_INCLUDED
#define TF_LANDPAINT_INCLUDED
// What a pixel of the land looks like: first what lies there (snow, road, ice, grass...), then one light for all of it.
#include "Caustics.hlsl"

/// A face of the material before any light has fallen on it.
struct Face { half3 albedo; half3 n; half rough, ao, snow /* 1 where light goes in and wanders about */, ice, polish; half3 glow; };

//                               grass asphalt gravel ice cobble paving rock dirt
static const int LAYER[8] = { 3, 1, 14, 2, 10, 15, 4, 14 };
static const half3 BASE[8] = { half3(.165, .148, .078), half3(.060, .062, .068), half3(.215, .200, .178), half3(.02, .05, .06), half3(.165, .160, .155), half3(.265, .245, .215), half3(.200, .190, .180), half3(.135, .100, .068) };
static const half ROUGH[8] = { .0, -.02, .05, 0, -.06, -.02, .05, .08 };

Face GroundKind(int kind, float3 ws, half3 n, float3 dx, float3 dy, half4 big, half4 small, half4 clim, half wet, float4 road)
{
    Face f; f.snow = 0; f.ice = 0; f.polish = 0; f.glow = 0; int layer = LAYER[kind]; Pattern q; float2 p = ws.xz;
    [branch] if (kind == 6) q = PatTri(layer, ws, n, dx, dy); else if (kind == 4 || kind == 5) q = Pat(layer, p, dx.xz, dy.xz); else q = PatWild(layer, p, dx.xz, dy.xz, big.r);
    half3 base = BASE[kind]; half thaw = clim.r;
    if (kind == 0)
    {   // straw and frost in winter, wet and very green after it
        half dry = saturate(.5+(small.r-.5)*1.6); base = lerp(base*lerp(half3(.75, .8, .8), half3(1.2, 1.1, .95), dry), lerp(half3(.052, .120, .018), half3(.115, .165, .030), dry), smoothstep(.15, .85, thaw+(small.g-.5)*.5)); half frost = (1-thaw)*smoothstep(.42, .75, q.height+(small.r-.5)*.6); base = lerp(base, half3(.52, .58, .66), frost*.55); q.mul = lerp(half3(1, 1, 1)*Luma(q.mul), q.mul, .45);
    }
    else if (kind == 1)
    {   // years of tyres have polished two stripes into each lane; oil and tar between them; crumbs at the edge
        float a = abs(road.x), lane = road.w*.5; half on = (half)road.z; half track = (half)(exp(-pow((abs(a-lane)-.78)/.24, 2)))*on, oil = (half)exp(-pow((a-lane)/.35, 2))*on; base *= 1+track*.22-oil*.20*small.r; q.rough -= track*.10; q.bump *= 1-.45*track; half edge = (half)smoothstep(road.w-.55, road.w+.1, a)*on; base = lerp(base, half3(.125, .115, .10), edge*smoothstep(.35, .7, small.g)*.8);
    }
    else if (kind == 6) { half moss = smoothstep(.46, .66, small.r+n.y*.25-.12)*(.35+.65*thaw)*smoothstep(.35, .7, n.y); base = lerp(base, lerp(half3(.075, .085, .035), half3(.060, .115, .020), thaw), moss*.8); }
    else if (kind == 7) base = lerp(base, half3(.085, .12, .03), thaw*smoothstep(.45, .65, small.r)*.7);
    else if (kind == 4 || kind == 5) { half moss = smoothstep(.40, .18, q.height)*smoothstep(.42, .62, big.g+(small.r-.5)*.4); base = lerp(base, half3(.06, .09, .025), moss*.5*(.4+.6*thaw)); }
    base *= lerp(half3(.86, .88, .92), half3(1.12, 1.08, 1.02), big.g); f.albedo = base*q.mul; f.n = normalize(n+q.bump*(kind == 6 ? 1.1 : .85)); f.rough = saturate(q.rough+ROUGH[kind]); f.ao = q.ao;
    // water darkens, fills the low places and lies flat in them
    half soak = kind == 0 ? .5 : 1; half pool = smoothstep(.50, .66, wet*.62+(big.b-.35)*.35+(small.r-.5)*.30+(.55-q.height)*.30)*saturate(n.y*8-7)*(kind == 0 || kind == 6 ? .3 : 1); half w = saturate(max(wet*soak, pool)); f.albedo *= lerp(1, .52, w); f.rough = lerp(f.rough, min(f.rough, .34), w); f.rough = lerp(f.rough, .07, pool*TF_ON(3)); f.n = normalize(lerp(f.n, n, pool*.92)); return f;
}

/// Clear black ice: the deep dark, cloudy veils, white cracks at three depths, strings of bubbles, scratches, and a skin that gets glossier with every pass of the blade.
Face IceFace(float3 ws, half3 n, half3 v, float3 dx, float3 dy, half4 big, half4 small, half polish)
{
    Face f; float2 p = ws.xz, look = v.xz/max(v.y, .22); Pattern a = Pat(2, p, dx.xz, dy.xz); half top = Luma(a.mul)*.5; half3 c = lerp(half3(.006, .026, .036), half3(.018, .075, .092), smoothstep(.35, .7, big.r)); c += half3(.03, .10, .125)*smoothstep(.45, .80, small.r)*.35;
    #if !defined(_LOW)
    float2 p2 = p-look*.16, p3 = p*.83-look*.42+7.7; half m = Luma(Pat(2, p2, dx.xz, dy.xz).mul)*.5, d = Luma(Pat(2, p3, dx.xz*.83, dy.xz*.83).mul)*.5; c += half3(.10, .30, .36)*smoothstep(.52, .95, m)*.40+half3(.03, .16, .22)*smoothstep(.50, .95, d)*.45;
    [unroll] for (int i = 0; i < 3; i++)
    {   // bubbles, frozen on their way up: flat white coins, one above the other
        float2 q = p-look*(.07+i*.13); q = q*2.6; float2 k = floor(q); half h = Hash12(k+3.3); if (h > .22) continue; float2 o = frac(q)-.5-(float2(Hash12(k+9.1), Hash12(k+5.7))-.5)*.5; float r = length(o)*(1.6+h*9), w = length(dx.xz)*3; half ring = (half)(smoothstep(.34+w, .30-w, r)*(.45+.55*smoothstep(.12, .30, r))); c += half3(.34, .50, .54)*ring*(.5-.13*i)*smoothstep(.35, .6, small.g+.1);
    }
    #endif
    half crack = smoothstep(.56, 1.05, top); c += half3(.42, .56, .60)*crack*.55; half rime = saturate(1-polish*1.35); half scratch = smoothstep(.60, .78, Noise4L(float2(dot(p, float2(.8, .6))*.35, dot(p, float2(-.6, .8))*7), max(0, log2(length(dx.xz)*900))).g);
    c = lerp(c, half3(.50, .60, .68)*(.75+.5*small.g), rime*.62); c += half3(.18, .22, .24)*scratch*(1-polish)*.7+half3(.04, .05, .055)*scratch*polish;
    f.albedo = c; f.rough = lerp(.05+.02*a.rough, .42, rime)+scratch*.07; f.n = normalize(n+a.bump*lerp(.05, .30, rime)+half3(small.r-.5, 0, small.g-.5)*lerp(.012, .06, rime)); f.ao = 1; f.snow = rime*.5; f.ice = 1; f.polish = saturate(polish*(1-crack*.25)); f.glow = 0; return f;
}

/// Snow. deep: metres here; lean: its slope; wall: 1 on a cut face; churn: how much it has been moved.
Face SnowFace(float3 ws, half3 n, float3 dx, float3 dy, half4 big, half4 small, float deep, half wall, half churn, float dist, half thaw)
{
    Face f; float2 p = ws.xz; half near = (half)saturate(1.25-dist/70), mid = (half)saturate(1.2-dist/260); half3 c = lerp(half3(.745, .790, .860), half3(.800, .826, .868), big.g); f.rough = .62; f.ao = 1; f.n = n;
    #if defined(_LOW)
    Pattern a = Pat(0, p, dx.xz, dy.xz); f.n += a.bump*(1-wall)*.8; c *= lerp(half3(1, 1, 1), a.mul, .8); half h = a.height;
    #else
    Pattern a = PatWild(0, p, dx.xz, dy.xz, small.r*.4+big.r*.6), b = Pat(0, p.yx*.31+3.7, dx.zx*.31, dy.zx*.31); half h = a.height; f.n += (a.bump*near*.75+half3(b.bump.z, 0, b.bump.x)*mid*1.15)*(1-wall)*(1-churn*.5); c *= lerp(half3(1, 1, 1), a.mul*b.mul, .8); f.ao *= lerp(1, a.ao*b.ao, .7*near);
    #endif
    // the wind combs open snow into low ridges across itself
    { const float2 w = float2(.951, .309), u = float2(.602, .799); float l = max(0, log2(length(dx.xz)*60)); half4 r = Noise4L(float2(dot(p, w)*.21+big.r*1.5+small.g*.10, dot(p, float2(-w.y, w.x))*.083+big.a*.7), l); // fixed: ridges that turned with today's wind would crawl
        #if !defined(_LOW)
        r = lerp(r, Noise4L(float2(dot(p, u)*.31+big.g*1.3+.37, dot(p, float2(-u.y, u.x))*.12+small.r*.12), l+.5), smoothstep(.40, .62, big.b)); // another wind had the other patches
        #endif
        half2 s = half2(r.g-.5, r.r-.5)*TF_ON(1)*.36*mid*(1-wall)*(1-churn); f.n.xz -= (half2)(w*s.x+float2(-w.y, w.x)*s.y*.45); c *= 1+s.x*.10; }
    // clods: what the blade has turned over
    [branch] if (churn > .02 && dist < 130)
    {
        #if defined(_LOW)
        Pattern k = Pat(14, p*.95, dx.xz*.95, dy.xz*.95);
        #else
        Pattern k = PatTri(14, ws*.95+small.r*.2, n, dx*.95, dy*.95);
        #endif
        half t = churn*(half)saturate(1.4-dist/90); t *= .30+.70*smoothstep(.36, .62, small.g*.55+big.a*.10+small.r*.35); f.n += k.bump*t*.60; f.ao *= lerp(1, k.ao, t*.55); c = lerp(c, c*half3(.93, .94, .955)*(.90+.20*k.height), t); f.rough = lerp(f.rough, .8, t); h = lerp(h, k.height, t); // in patches: it crumbles, it is not a cobbled street
    }
    // a cut face shows every snowfall of the ninety days: soft layers, thin crusts of ice between them
    [branch] if (wall > .02 && dist < 160)
    {
        float y = ws.y+(small.r-.5)*.16+(big.r-.5)*.5, along = (p.x+p.y)*.03; float lod = max(0, log2(length(float3(dx.y, dy.y, length(dx.xz)*.1))*420)); half4 r = Noise4L(float2(along, y*.83), lod), q = Noise4L(float2(along*1.9+.3, y*2.7), lod+1); half crust = smoothstep(.55, .72, q.b)*(half)saturate(2-lod*.4); half t = wall*(half)saturate(1.5-dist/110)*TF_ON(1);
        c *= lerp(half3(1, 1, 1), lerp(half3(.80, .885, .985), half3(1.04, 1.03, 1.01), smoothstep(.34, .66, r.g*.6+r.r*.4)), t); c = lerp(c, half3(.52, .68, .80), crust*t*.40); f.rough = lerp(f.rough, .36, crust*t); f.ao *= 1-crust*t*.12; f.n.y += (r.g-.5)*.9*t+(q.g-.5)*.5*t; f.n.xz += (half2)(small.gb-.42)*.35*t;
    }
    // old and wet once spring is in it
    c = lerp(c, c*half3(.80, .86, .90), saturate(thaw*1.6)*.8); f.rough = lerp(f.rough, .30, saturate(thaw*1.5)*.7); f.albedo = c; f.n = normalize(f.n); f.snow = 1; f.ice = 0; f.polish = 0; f.glow = 0; return f;
}

half3 LandColour(float3 ws, float3 info, float4 cs)
{
    float3 dx = ddx(ws), dy = ddy(ws), tv = _WorldSpaceCameraPos-ws; float2 p = ws.xz; float dist = length(tv), px = dist*2/(abs(UNITY_MATRIX_P._m11)*_ScreenParams.y); half3 v = (half3)(tv/dist);
    float4 road; { float2 r = SAMPLE_TEXTURE2D_LOD(_TF_Road, sampler_TF_Road, p/TF_SIZE, 0).rg; road = float4(r, 0, 0); } float wAcross = fwidth(road.x), wAlong = fwidth(road.y);
    half4 clim = ClimateAt(p), big = Noise4L(p*.0067, 0), small = Noise4L(float2(p.x*.054+p.y*.029, p.y*.054-p.x*.029), max(0, log2(px*31))), fine = Noise4L(float2(p.x*.22-p.y*.21, p.y*.22+p.x*.21), max(0, log2(px*155))); if (TF_ON(1) < .5) { big = small = fine = .5; } half thaw = clim.r, melt = saturate(1-thaw*1.02); float k = NearK(p), far = info.y;

    // ---- how the snow lies
    float2 s = Lying(p, k); float e = max(lerp(1.0, .22, (float)step(.99, k)), px*1.3); float2 gl = far > 0 ? HillLean(p) : GroundLean(p), sl = Lean(p, k, e)*melt; [branch] if (k > .5 && px < .02 && dot(sl, sl) > .30) { float2 s2 = Lean(p, k, .46)*melt; sl = lerp(sl, (sl*.35+s2*.65)*1.18, smoothstep(.55, 1.1, length(sl))); } /* the wall as a whole, not cell by cell */ if (far > 0) sl *= saturate(1-far); float lean2 = dot(sl, sl); half3 ng = (half3)normalize(float3(-gl.x, 1, -gl.y)), n0 = (half3)normalize(float3(-gl.x-sl.x, 1, -gl.y-sl.y));
    half state = (half)s.y, churn = saturate(state*2.1)*(1-smoothstep(.50, .56, state)), polish = smoothstep(.50, 1, state); float deep = s.x*melt; half wall = smoothstep(.75, 1.9, (half)sqrt(lean2)); 
    // ---- light reaching it past the snow around: eight looks at how high the neighbours are
    half ao = 1; half2 open = 0; float rim = 0, high = 0;
    {
        float r1 = lerp(3.0, .85, step(.5, k)), kk = r1 < 2 ? k : 0; float4 a = float4(Lying(p+float2(r1, 0), kk).x, Lying(p-float2(r1, 0), kk).x, Lying(p+float2(0, r1), kk).x, Lying(p-float2(0, r1), kk).x); rim = dot(a, .25)*melt; high = max(max(a.x, a.y), max(a.z, a.w))*melt; float4 u = max(0, (a-s.x)*melt)/r1; float4 occ = u/sqrt(1+u*u);
        #if !defined(_LOW)
        [branch] if (k > .5 && dist < 90) { float r2 = 2.1, g = r2*.7071; a = float4(Lying(p+float2(g, g), k).x, Lying(p-float2(g, g), k).x, Lying(p+float2(-g, g), k).x, Lying(p+float2(g, -g), k).x); u = max(0, (a-s.x)*melt)/r2; float4 o2 = u/sqrt(1+u*u); occ = max(occ, o2*.92)*.72+o2*.28; rim = max(rim, dot(a, .20)*melt); }
        #endif
        ao = (half)saturate(1-dot(occ, .25)*1.05); open = (half2)(occ.xz-occ.yw); 
    }
    // spring eats holes in it
    float eaten = deep-saturate(thaw*4)*saturate(1-deep*.8)*(small.r*.35+.1)*saturate(1.2-deep*.4);
    half streak = abs(road.x) < 14 ? Noise4L(float2(road.x*.61, road.y*.017), max(0, log2(px*312))).g : fine.r; half crumbs = (half)(churn*.030*smoothstep(.56, .74, streak*.62+fine.g*.38)*(1-clim.g*.6)); // what the blade left: thin streaks the way it went
    half foot = (half)saturate((high-.30)*3)*saturate(2-thaw*4), thr = lerp(.024+(fine.r-.5)*.026+(small.r-.5)*.022, .058+(fine.r-.5)*.012, foot), /* a cut wall stands on the line the blade drew: see Foot in SnowField.cs */ soft = .006+(half)px*.35; half cover = smoothstep(thr-soft, thr+soft, (half)eaten+crumbs); half cliff = smoothstep(.46, .60, ng.y+(small.g-.5)*.20+(big.r-.5)*.14); cover *= cliff;
    // old snow packed as hard as a floor, over the city
    half packed = smoothstep(.05, .5, info.x+(small.r-.5)*.4)*(1-cover);

    if (TF_ON(4) < .5) ao = 1; half4 baked = SAMPLE_TEXTURE2D_LOD(_TF_GroundN, sampler_TF_GroundN, p/TF_SIZE, 0); half terrain = far > 0 ? 1 : lerp(1, baked.b, TF_ON(4));

    // ---- what it is made of
    Face f; f.albedo = 0; f.n = n0; f.rough = .6; f.ao = 1; f.snow = 0; f.ice = 0; f.polish = 0; f.glow = 0;
    [branch] if (cover < .998)
    {
        half4 tuft = Noise4L(p*.83, max(0, log2(px*425))); float2 c = p-.5+(fine.rg-.5)*.5+(small.gr-.5)*.6+(tuft.ra-.5)*.55; float2 b = floor(c), t = c-b; int2 i0 = clamp(int2(b), 0, 1023), i1 = clamp(int2(b)+1, 0, 1023); float4 A = _TF_Surf.Load(int3(i0, 0)), B = _TF_Surf.Load(int3(i1.x, i0.y, 0)), C = _TF_Surf.Load(int3(i0.x, i1.y, 0)), D = _TF_Surf.Load(int3(i1, 0));
        float4 kinds = floor(float4(A.x, B.x, C.x, D.x)*255+.5), w = float4((1-t.x)*(1-t.y), t.x*(1-t.y), (1-t.x)*t.y, t.x*t.y); float4 sum = float4(dot(w, float4(kinds == kinds.x)), dot(w, float4(kinds == kinds.y)), dot(w, float4(kinds == kinds.z)), dot(w, float4(kinds == kinds.w)));
        float best = kinds.x, bw = sum.x; if (sum.y > bw) { best = kinds.y; bw = sum.y; } if (sum.z > bw) { best = kinds.z; bw = sum.z; } if (sum.w > bw) { best = kinds.w; bw = sum.w; }
        int2 mid = clamp(int2(p), 0, 1023); float4 here = _TF_Surf.Load(int3(mid, 0)); road.w = (half)(here.z*16); road.z = here.w > .5 ? 1 : 0; float region = floor(here.y*255+.5);
        int kind = (int)clamp(best, 0, 7); bool ice = kind == 3; if (cliff < .5 && !ice || far > 0) kind = 6; half wet = saturate(.32+clim.b*.75+(half)saturate(rim*2.2)*.45*(1-cover)*smoothstep(.25, .0, (half)deep)+(kind == 1 ? .12 : 0)-(kind == 0 ? .15 : 0)+(kind == 1 || kind == 4 || kind == 5 ? thaw*.30 : 0)); // spring runs down the streets
        Face g; [branch] if (ice) g = IceFace(ws, ng, v, dx, dy, big, small, polish); else g = GroundKind(kind, ws, ng, dx, dy, big, small, clim, wet, road);
        [branch] if (kind != 1 && kind != 6 && !ice) { half turf = (half)smoothstep(.50, .78, bw); g.albedo *= lerp(half3(.74, .71, .66), half3(1, 1, 1), turf); g.ao *= lerp(.88, 1, turf); } // two grounds meet in a line of dark soil, not in a cut
        [branch] if (kind == 0 && TF_ON(1) > .5)
        {   // a green is never one green: lush in the hollows, straw where the snow lay longest, darker where it is damp
            half4 t3 = Noise4L(float2(p.x*.021+p.y*.012, p.y*.021-p.x*.012), max(0, log2(px*12))); half4 t4 = Noise4L(p*.071+3.1, max(0, log2(px*36))); half pat = t3.g*.6+t4.b*.4; g.albedo *= lerp(half3(.66, .80, .62), half3(1.22, 1.08, .86), smoothstep(.34, .66, pat)); g.albedo = lerp(g.albedo, g.albedo.g*half3(1.22, .98, .50), smoothstep(.56, .72, t4.g*.55+t3.a*.45)*.55);
        }
        [branch] if (kind == 0 && dist < 120 && TF_ON(1) > .5)
        {   // grass in clumps, and in spring daisies, buttercups and clover where they feel like it
            half close = (half)saturate(1.5-dist/32), mid = (half)saturate(1.4-dist/90); half4 t2 = Noise4L(float2(p.x*.173+p.y*.091+small.r*.35, p.y*.173-p.x*.091+big.g*.6), max(0, log2(px*100))); half clump = t2.g*.65+small.b*.35; g.albedo *= lerp(half3(1, 1, 1), lerp(half3(.72, .78, .70), half3(1.20, 1.16, .98), smoothstep(.30, .70, clump)), mid)*lerp(1, .84+.32*tuft.g, close); g.n = normalize(g.n+half3(tuft.r-.5, 0, tuft.b-.5)*.30*close+half3(t2.r-.5, 0, t2.b-.5)*.22*mid);
            half spring = smoothstep(.40, .85, thaw)*smoothstep(75, 45, dist);
            [branch] if (spring > .01)
            {
                float2 u = p*2.4, id = floor(u); half3 h = half3(Hash12(id), Hash12(id+17.3), Hash12(id+41.9)); half many = smoothstep(.44, .68, small.b*.55+big.r*.45)*.55+.03;
                float rad = .045+.030*h.y, wide = max(rad, px*.8), d = length(u-id-.5-(h.yz-.5)*.6)/2.4; half dab = h.x < many ? (half)(smoothstep(wide, wide*.5, d)*rad*rad/(wide*wide))*spring : 0;
                g.albedo = lerp(g.albedo, h.z < .58 ? half3(.84, .84, .78) : h.z < .84 ? half3(.86, .60, .05) : half3(.70, .30, .52), dab); g.rough = lerp(g.rough, .7, dab);
            }
        }
        [branch] if (kind == 1 && dist < 220)
        {   // paint: worn where the wheels go, a little proud of the road, still bright when it is wet
            half paint = 0, yellow = 0; float a = road.x, aa = abs(a), g6 = frac(road.y/6); wAcross = min(wAcross, .5); wAlong = min(wAlong, 1.0);
            [branch] if (road.z > .5 && road.w > 2.2)
            {
                paint = Stripe(a, .055, wAcross)*(half)saturate((1-abs(g6-.5)*6)/max(wAlong, .02)+.5); if (region == 3) { half y = max(Stripe(aa-(road.w-.28), .045, wAcross), Stripe(aa-(road.w-.50), .045, wAcross)); yellow = y; paint = max(paint, y); } else paint = max(paint, Stripe(aa-(road.w-.32), .05, wAcross));
            }
            for (int m = 0; m < _LandMarkN; m++) { float2 q = p-_LandMark[m].xy; if (dot(q, q) > 9) continue; float2 fw = _LandMark[m].zw; float2 local = float2(dot(q, float2(fw.y, -fw.x)), dot(q, fw)); paint = max(paint, RoadWord(local, _LandMarkK[m].x, max(length(dx.xz), length(dy.xz)*.4))); }
            half worn = smoothstep(.22, .46, g.ao*.35+fine.g*.4+small.r*.3-.12); paint *= .25+.70*worn; g.albedo = lerp(g.albedo, (yellow > .01 ? half3(.62, .40, .045) : half3(.62, .62, .58))*(.8+.3*fine.r), paint); g.rough = lerp(g.rough, min(g.rough, .42), paint);
        }
        [branch] if (packed > .01)
        {   // trodden, driven over, frozen again: blue-grey, dense, a little polished
            Face h = SnowFace(ws, ng, dx, dy, big, small, 1, smoothstep(.88, .62, ng.y), .35, dist, thaw); h.albedo *= lerp(half3(.70, .78, .88), half3(.86, .90, .95), smoothstep(.3, .7, small.r)); h.rough = lerp(.52, .30, smoothstep(.5, .75, small.g)); g.albedo = lerp(g.albedo, h.albedo, packed); g.n = normalize(lerp(g.n, h.n, packed)); g.rough = lerp(g.rough, h.rough, packed); g.ao = lerp(g.ao, h.ao, packed); g.snow = lerp(g.snow, .9, packed); g.ice *= 1-packed;
        }
        half wetRim = (half)saturate(rim*3)*smoothstep(.12, .0, (half)deep)*(1-g.snow)*(1-g.ice); g.albedo *= 1-wetRim*.28; f = g;
    }
    [branch] if (cover > .002)
    {
        Face g = SnowFace(ws, n0, dx, dy, big, small, (float)deep, wall, churn, dist, thaw); half thin = 1-smoothstep(.0, .09, (half)eaten+crumbs*2); g.albedo *= 1-thin*.16;
        if (far > 0) { half trees = smoothstep(.50, .58, Noise4L(p*.0047, 0).g*.55+Noise4L(p*.031, 0).g*.45+(.8-n0.y)*.3)*(half)smoothstep(40, 160, far); g.albedo = lerp(g.albedo, half3(.055, .080, .085), trees*.85); g.snow *= 1-trees; }
        if (cover >= .998) f = g; else { f.albedo = lerp(f.albedo, g.albedo, cover); f.n = normalize(lerp(f.n, g.n, cover)); f.rough = lerp(f.rough, g.rough, cover); f.ao = lerp(f.ao, g.ao, cover); f.snow = lerp(f.snow, g.snow, cover); f.ice *= 1-cover; f.polish *= 1-cover; }
    }

    // ---- the light
    if (TF_ON(2) < .5) f.n = lerp(ng, n0, cover); half3 n = f.n, l = (half3)_TF_SunDir.xyz; half2 screen = ScreenOcc(cs); half occ = ao*terrain*f.ao; occ = min(occ, screen.x*lerp(1, occ, .5)); half sh = SunShadow(ws+n0*.03)*lerp(1, screen.y, .6); half nl = dot(n, l), nv = saturate(dot(n, v));
    // snow is a lamp shade: light goes in, wanders, comes out bluer and somewhere else
    half sss = f.snow*TF_ON(6); half3 sun = _TF_SunCol.rgb, soften = lerp(half3(sh, sh, sh), half3(sh*sh*.5+sh*.5, sh, sqrt(sh+.0001)), sss*.8), direct; { half3 w = sss*half3(.10, .20, .34); direct = saturate((nl+w)/(1+w)); direct *= lerp(half3(1, 1, 1), direct, .35*sss); direct *= 1.08-.36*direct*f.snow; } half3 c = f.albedo*sun*direct*soften;
    half3 amb = Ambient(normalize(n+half3(-open.x, 0, -open.y)*.35)); half3 occ3 = lerp(half3(occ, occ, occ), half3(pow(occ, .92), pow(occ, .68), pow(occ, .52)), f.snow); c += f.albedo*amb*occ3; // in the deep of a cut only the blue has found its way
    #if !defined(_LOW)
    [branch] if (sss > .1 && dist < 60 && l.y > .02 && k > .5)
    {   // how much snow is there between this point and the sun? A crest lets it through, a bank does not
        float2 d = _TF_SunDir.xz; float len = max(length(d), .05), rise = _TF_SunDir.y/len; d /= len; float path = 0, y0 = (float)deep; [unroll] for (int i = 1; i <= 4; i++) { float t = i*i*.075+.04; path += saturate((Lying(p+d*t, k).x*melt-y0-t*rise)*5+.3)*(i*.15); } 
        half lit = SunShadow(ws+_TF_SunDir.xyz*(path*1.6+.5)+n0*.15); half3 thru = (half3)exp(-path*float3(5.2, 2.5, 1.75)); half back = saturate(dot(v, -l)*.6+.4), wrap = saturate(.62-nl); c += f.albedo*sun*thru*lit*wrap*sss*(.22+back*back*.85)*half3(.62, .90, 1.0);
    }
    #endif
    half3 hv = normalize(v+l); half rough = max(f.rough, .055); c += Spec(n, v, l, rough, half3(.04, .04, .04)*(1-f.snow*.35))*sun*sh;
    half3 r = reflect(-v, n); r.y = abs(r.y); half g = 1-f.rough, fr = 1-nv; half fr2 = fr*fr; fr = fr2*fr2*fr; half3 sky = SkyColour(r); half gloss = saturate(g*1.5-.15);
    [branch] if (f.ice > .01)
    {   // the lake: a black mirror with the whole sky in it
        half3 m = lerp(amb, sky, gloss); 
        [branch] if (_TF_MirrorOn.x > .5 && TF_ON(7) > .5) { float2 uv = GetNormalizedScreenSpaceUV(cs)+n.xz*float2(.045, .09)*(1+saturate(dist*.02)); half blur = (1-f.polish); half3 q = SAMPLE_TEXTURE2D_LOD(_TF_Mirror, sampler_TF_Mirror, uv, blur*4).rgb;
            #if !defined(_LOW)
            if (blur > .08) { float o = blur*.012; q = (q+SAMPLE_TEXTURE2D_LOD(_TF_Mirror, sampler_TF_Mirror, uv+float2(0, o), blur*4).rgb+SAMPLE_TEXTURE2D_LOD(_TF_Mirror, sampler_TF_Mirror, uv-float2(0, o*1.6), blur*4).rgb)*.3333; }
            #endif
            m = lerp(m, q, saturate(f.polish*1.2+.12)*smoothstep(1.2, .3, abs((half)(ws.y-_TF_MirrorOn.y)))); }
        half refl = lerp(.05, .14, f.polish)+lerp(.45, .95, f.polish)*fr2*(.35+.65*fr2); c += m*refl*f.ice*(.4+.6*occ);
    }
    half other = 1-f.ice, film = smoothstep(.56, .16, f.rough)*(1-f.snow)*other; half3 env = lerp(amb, sky, gloss);
    [branch] if (film > .02 && _TF_MirrorOn.x > .01 && TF_ON(7) > .5) { half4 m = TF_Reflect(cs, ws, n, f.rough); env = lerp(env, m.rgb, m.w*film); film *= 1+m.w*1.5; } // a wet street has the town upside down in it
    c += env*(.035*(.35+.65*g)+fr*g*g*.8+film*(.035+.10*fr2))*occ*other*(1-f.snow*.6);
    c += f.snow*fr2*fr2*lerp(_TF_SkyLow.rgb, _TF_SkyMid.rgb, .5)*.16*occ*TF_ON(9); // the sheen along the top of a drift
    #if defined(_LOW)
    const float GLINT = 26;
    #else
    const float GLINT = 55;
    #endif
    [branch] if (f.snow > .3 && dist < GLINT && sh > .05)
    {   // sparks
        half gl = Glints(p+ws.y*float2(.71, .53), hv, px)*(half)saturate(2-2*dist/GLINT)*f.snow*(1-thaw)*TF_ON(1); c += sun*gl*sh*2.6*saturate(nl*1.5+.25);
    }
    half3 la = f.albedo*lerp(half3(1, 1, 1), half3(1.0, .97, .92), f.snow); c += (LampLight(ws, n, v, la, f.rough)+BeamLight(ws, n, v, la, f.rough))*(.3+.7*occ);
    return ApplyFog(min(max(c, 0), 60), ws);
}
#endif
