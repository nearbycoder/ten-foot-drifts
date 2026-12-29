using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TenFoot
{
    /// <summary>
    /// Light, air and the lens. One mood per place and time, blended as you drive; the nearest lamps; the headlights; quality tiers; the graphics lab.
    /// Moods 0..4 are the regions as they are now (frozen, or spring once thawed). Special ones: Blizzard, Finale, Inside, Endless. Mood(-1) goes back to following the truck.
    /// </summary>
    public class Look : MonoBehaviour
    {
        public const int Auto = -1, Blizzard = 5, Finale = 6, Inside = 7, Endless = 8;
        public Material World, Sky; public Light Sun; public int Tier = 2; public static event Action<int> TierChanged;
        /// <summary>What other parts may spend at this tier.</summary>
        public int LampMax => Tier == 0 ? 12 : 24; public float ParticleK => K(.35f, .6f, 1, 1.3f); public int MirrorSize => Tier == 0 ? 256 : Tier == 1 ? 512 : Tier == 2 ? 1024 : 1440; public float LandK => K(.45f, .7f, 1, 1.25f); public float FarK => K(.55f, .75f, 1, 1.3f); public bool Low => Tier == 0;
        float K(float a, float b, float c, float d) => Tier <= 0 ? a : Tier == 1 ? b : Tier == 2 ? c : d;
        /// <summary>0 noon .. 1 deep night, 0 calm .. 1 blizzard: as shown this frame.</summary>
        public float Night => cur.Night; public float Snowing => cur.Snow; public float Aurora => cur.Aurora; public Vector3 SunDir => cur.Dir; public Color SunColour => C(cur.Sun);
        /// <summary>Extra blizzard on top of the mood, 0..1, for avalanches and gusts. Falls back to 0 by itself.</summary>
        public float Gust;

        // ---------------------------------------------------------------- moods
        struct M
        {
            public Vector3 Dir, Sun, Top, Mid, Low, Bounce, Fog, Glow, Lit, Dark, Hills, Lift, Gamma, Gain; public float FogMix, Dens, Fall, Base, Start, Exp, Bloom, Con, Sat, Snow, Night, Aurora, Cover, Moon, Wind, Vig, Veil, Lamp;
            public static M Lerp(in M a, in M b, float t)
            {
                M o; float L(float x, float y) => x + (y - x) * t; Vector3 V(Vector3 x, Vector3 y) => x + (y - x) * t; o.Dir = Vector3.Slerp(a.Dir, b.Dir, t).normalized; float turn = Mathf.Clamp01((Vector3.Angle(a.Dir, b.Dir) - 25) / 40); o.Sun = V(a.Sun, b.Sun) * (1 - turn * .85f * 4 * t * (1 - t)); o.Top = V(a.Top, b.Top); o.Mid = V(a.Mid, b.Mid); o.Low = V(a.Low, b.Low); o.Bounce = V(a.Bounce, b.Bounce); o.Fog = V(a.Fog, b.Fog); o.Glow = V(a.Glow, b.Glow); o.Lit = V(a.Lit, b.Lit); o.Dark = V(a.Dark, b.Dark); o.Hills = V(a.Hills, b.Hills); o.Lift = V(a.Lift, b.Lift); o.Gamma = V(a.Gamma, b.Gamma); o.Gain = V(a.Gain, b.Gain);
                o.FogMix = L(a.FogMix, b.FogMix); o.Dens = L(a.Dens, b.Dens); o.Fall = L(a.Fall, b.Fall); o.Base = L(a.Base, b.Base); o.Start = L(a.Start, b.Start); o.Exp = L(a.Exp, b.Exp); o.Bloom = L(a.Bloom, b.Bloom); o.Con = L(a.Con, b.Con); o.Sat = L(a.Sat, b.Sat); o.Snow = L(a.Snow, b.Snow); o.Night = L(a.Night, b.Night); o.Aurora = L(a.Aurora, b.Aurora); o.Cover = L(a.Cover, b.Cover); o.Moon = t < .5f ? a.Moon : b.Moon; o.Wind = L(a.Wind, b.Wind); o.Vig = L(a.Vig, b.Vig); o.Veil = L(a.Veil, b.Veil); o.Lamp = L(a.Lamp, b.Lamp); return o;
            }
        }
        static Vector3 V(float x, float y, float z) => new(x, y, z); static Vector3 Aim(float azimuth, float height) => Quaternion.Euler(-height, azimuth, 0) * Vector3.forward; static Color C(Vector3 v, float a = 1) => new(v.x, v.y, v.z, a);
        static M Base() => new() { Gamma = V(1, 1, 1), Gain = V(1, 1, 1), Lift = V(1, 1, 1), FogMix = .25f, Start = 10, Bloom = .5f, Con = 6, Sat = 8, Cover = .42f, Wind = 1.5f, Vig = .22f, Veil = 1, Lamp = 1 };
        readonly M[] cold = new M[5], warm = new M[5]; M finale, inside, blizzard, endless, cur, from, to; int key = -99, forced = Auto; float k = 1, dur = 1, clock, gustT;
        void Moods()
        {
            M m = Base(); // 0 the village: a gold sun just up, a rose horizon, white snow, clear blue shadows. What falls on flat snow (sun and sky together) has to come out white
            m.Dir = Aim(58, 16); m.Sun = V(4.2f, 2.66f, 1.36f); m.Top = V(.052f, .180f, .44f); m.Mid = V(.175f, .335f, .57f); m.Low = V(1.02f, .62f, .43f); m.Bounce = V(.16f, .24f, .38f); m.Fog = V(.48f, .53f, .66f); m.Glow = V(.95f, .44f, .18f); m.Lit = V(1.28f, .86f, .68f); m.Dark = V(.25f, .30f, .46f); m.Hills = V(.12f, .18f, .32f); m.Dens = .0023f; m.Fall = .030f; m.Base = 20; m.Night = .34f; m.Snow = .14f; m.Exp = -.08f; m.Con = 10; m.Sat = 10; cold[0] = m;
            m = Base(); // 1 the lake: pale gold noon in mist
            m.Dir = Aim(34, 31); m.Sun = V(2.85f, 2.12f, 1.16f); m.Top = V(.085f, .235f, .47f); m.Mid = V(.235f, .405f, .565f); m.Low = V(.98f, .80f, .50f); m.Bounce = V(.20f, .29f, .38f); m.Fog = V(.76f, .69f, .54f); m.Glow = V(.88f, .58f, .20f); m.Lit = V(1.18f, 1.02f, .78f); m.Dark = V(.36f, .42f, .52f); m.Hills = V(.18f, .26f, .37f); m.Dens = .0044f; m.Fall = .075f; m.Base = 16; m.Night = .10f; m.Snow = .06f; m.FogMix = .35f; m.Cover = .34f; m.Exp = -.24f; m.Con = 12; m.Sat = 10; cold[1] = m;
            m = Base(); // 2 the pass: hard low afternoon, long blue shadows, thin clear air
            m.Dir = Aim(-62, 15); m.Sun = V(5.1f, 2.86f, 1.15f); m.Top = V(.036f, .150f, .385f); m.Mid = V(.135f, .315f, .56f); m.Low = V(.90f, .62f, .38f); m.Bounce = V(.15f, .25f, .40f); m.Fog = V(.38f, .48f, .66f); m.Glow = V(1.08f, .50f, .14f); m.Lit = V(1.38f, 1.0f, .66f); m.Dark = V(.21f, .29f, .45f); m.Hills = V(.10f, .18f, .33f); m.Dens = .0014f; m.Fall = .016f; m.Base = 30; m.Night = .16f; m.Snow = .04f; m.Cover = .30f; m.Con = 12; m.Wind = 3; m.Exp = -.10f; cold[2] = m;
            m = Base(); // 3 the city: violet dusk and sodium
            m.Dir = Aim(-48, 8); m.Sun = V(1.55f, .66f, .44f); m.Top = V(.018f, .042f, .150f); m.Mid = V(.068f, .092f, .255f); m.Low = V(.66f, .285f, .215f); m.Bounce = V(.050f, .068f, .180f); m.Fog = V(.105f, .105f, .240f); m.Glow = V(.92f, .28f, .11f); m.Lit = V(.74f, .30f, .28f); m.Dark = V(.062f, .068f, .180f); m.Hills = V(.030f, .038f, .110f); m.Dens = .0032f; m.Fall = .022f; m.Base = 62; m.Night = .80f; m.Snow = .28f; m.Exp = .42f; m.Bloom = .58f; m.Con = 12; m.Vig = .26f; m.Lamp = 1.15f; cold[3] = m;
            m = Base(); // 4 the station: a blizzard at night
            m.Dir = Aim(160, 34); m.Sun = V(.34f, .52f, .84f); m.Top = V(.015f, .036f, .082f); m.Mid = V(.050f, .096f, .168f); m.Low = V(.085f, .135f, .210f); m.Bounce = V(.038f, .064f, .110f); m.Fog = V(.072f, .118f, .190f); m.Glow = V(.05f, .08f, .13f); m.Lit = V(.13f, .19f, .28f); m.Dark = V(.030f, .046f, .080f); m.Hills = V(.024f, .040f, .072f); m.Dens = .0125f; m.Fall = .004f; m.Base = 100; m.Start = 6; m.FogMix = .75f; m.Night = 1; m.Snow = 1; m.Exp = .55f; m.Bloom = .62f; m.Con = 10; m.Cover = .72f; m.Moon = .030f; m.Wind = 11; m.Vig = .30f; m.Sat = 6; cold[4] = m;

            m = Base(); // spring, each with a hour of its own
            m.Dir = Aim(62, 36); m.Sun = V(3.7f, 2.95f, 1.92f); m.Top = V(.045f, .190f, .56f); m.Mid = V(.19f, .41f, .72f); m.Low = V(.86f, .80f, .64f); m.Bounce = V(.13f, .16f, .07f); m.Fog = V(.46f, .61f, .78f); m.Glow = V(.78f, .52f, .18f); m.Lit = V(1.42f, 1.32f, 1.14f); m.Dark = V(.38f, .47f, .64f); m.Hills = V(.070f, .15f, .14f); m.Dens = .0015f; m.Fall = .025f; m.Base = 20; m.Cover = .40f; m.Con = 12; m.Sat = 12; m.Night = .04f; m.Exp = -.16f; m.Bloom = .42f; warm[0] = m;
            m.Dir = Aim(34, 44); m.Sun = V(3.3f, 2.78f, 1.95f); m.Top = V(.040f, .21f, .57f); m.Cover = .30f; m.Dens = .0020f; m.Fall = .05f; m.Base = 16; warm[1] = m;
            m.Dir = Aim(-62, 23); m.Sun = V(4.7f, 3.05f, 1.45f); m.Top = V(.034f, .15f, .48f); m.Low = V(.92f, .72f, .44f); m.Glow = V(1.0f, .58f, .20f); m.Dens = .0011f; m.Fall = .014f; m.Base = 30; m.Night = .08f; warm[2] = m;
            m.Dir = Aim(-48, 14); m.Sun = V(4.5f, 2.40f, 1.05f); m.Top = V(.040f, .115f, .37f); m.Mid = V(.165f, .245f, .50f); m.Low = V(1.0f, .58f, .34f); m.Bounce = V(.13f, .14f, .19f); m.Glow = V(1.1f, .46f, .14f); m.Fog = V(.36f, .37f, .52f); m.Lit = V(1.32f, .80f, .54f); m.Dark = V(.21f, .23f, .40f); m.Hills = V(.075f, .11f, .19f); m.Dens = .0016f; m.Fall = .02f; m.Base = 58; m.Night = .42f; m.Exp = .10f; warm[3] = m;
            m.Dir = Aim(142, 27); m.Sun = V(4.3f, 2.95f, 1.72f); m.Top = V(.030f, .13f, .44f); m.Mid = V(.15f, .33f, .64f); m.Low = V(.92f, .68f, .50f); m.Fog = V(.42f, .55f, .74f); m.Night = .12f; m.Dens = .0010f; m.Fall = .012f; m.Base = 90; m.Exp = -.08f; warm[4] = m; // morning, and from the front: behind the station there is nothing but mountain

            m = cold[4]; m.Dens = .024f; m.Wind = 15; m.FogMix = .9f; m.Cover = .9f; blizzard = m;
            m = cold[4]; // it has stopped: stars, aurora, every window in the county
            m.Dir = Aim(150, 38); m.Sun = V(.25f, .40f, .60f); m.Top = V(.007f, .019f, .046f); m.Mid = V(.020f, .056f, .092f); m.Low = V(.050f, .100f, .135f); m.Bounce = V(.024f, .050f, .072f); m.Fog = V(.028f, .064f, .088f); m.Glow = V(.04f, .07f, .10f); m.Hills = V(.014f, .030f, .048f); m.Dens = .0016f; m.Fall = .015f; m.Base = 20; m.FogMix = .4f; m.Start = 12; m.Snow = 0; m.Aurora = 1; m.Cover = .04f; m.Veil = .15f; m.Wind = 1; m.Exp = .80f; m.Bloom = .66f; m.Vig = .26f; m.Sat = 12; finale = m;
            m.Snow = .42f; m.Aurora = .30f; m.Cover = .34f; m.Dens = .0048f; m.Moon = .034f; endless = m;
            m = Base(); // inside the depot: bulbs, a stove, brass
            m.Dir = Aim(40, 40); m.Sun = V(.10f, .11f, .14f); m.Top = V(.110f, .095f, .085f); m.Mid = V(.100f, .080f, .068f); m.Low = V(.13f, .09f, .065f); m.Bounce = V(.080f, .058f, .042f); m.Fog = V(.10f, .075f, .055f); m.Glow = V(0, 0, 0); m.Lit = m.Dark = m.Hills = V(.05f, .05f, .07f); m.Dens = .002f; m.Fall = 0; m.Night = .75f; m.Exp = .10f; m.Con = 10; m.Sat = 4; m.Vig = .30f; m.Snow = 0; m.Wind = .3f; m.Bloom = .34f; m.Lamp = .24f; inside = m;
        }
        /// <summary>Go to a mood: a region (0..4, thawed or not, whichever it is), one of the constants, or Auto. Seconds 0 cuts.</summary>
        public void Mood(int mood, float seconds) { /*TUNE*/ Tune(); forced = mood; Go(Key(), seconds); }
        int Key()
        {
            if (G.Boot && G.Boot.Mode == Mode.Depot && forced < Blizzard) return 100 + Inside; if (forced >= Blizzard) return 100 + forced; int r = forced; if (r < 0) r = G.C != null && G.Truck ? (int)G.C.RegionOf(Mathf.Clamp(G.Truck.Pos.X, 1, 1022), Mathf.Clamp(G.Truck.Pos.Z, 1, 1022)) : 0;
            var s = G.R?.S; r = Mathf.Clamp(r, 0, 4); if (s != null && s.Endless && !s.Thawed[r]) return 100 + Endless; if (s != null && s.Ended && !s.Endless) return 100 + Finale; return s != null && s.Thawed != null && s.Thawed[r] ? 10 + r : r;
        }
        void Go(int nk, float seconds) { if (nk == key && seconds > 0) return; key = nk; from = cur; to = nk >= 100 ? (nk - 100) switch { Blizzard => blizzard, Finale => finale, Inside => inside, _ => endless } : nk >= 10 ? warm[nk - 10] : cold[nk]; dur = seconds; k = seconds <= .001f ? 1 : 0; if (k >= 1) cur = to; }

        /*TUNE*/ void Tune() { string f = Boot.Arg("moods"); if (string.IsNullOrEmpty(f) || !System.IO.File.Exists(f)) return; foreach (var ln in System.IO.File.ReadAllLines(f)) { var a = ln.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (a.Length < 3 || a[0][0] == '#') continue; float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture); if (a[0] == "mix") { mix.greenOutBlueIn.Override(F(1)); mix.greenOutGreenIn.Override(F(2)); continue; } object o = a[0][0] == 'c' ? cold[a[0][1] - '0'] : a[0][0] == 'w' ? warm[a[0][1] - '0'] : a[0] == "inside" ? inside : a[0] == "finale" ? finale : a[0] == "endless" ? endless : blizzard; var fi = typeof(M).GetField(a[1]); if (fi == null) { Debug.LogError("TUNE " + ln); continue; } fi.SetValue(o, a[1] == "Dir" ? Aim(F(2), F(3)) : fi.FieldType == typeof(Vector3) ? V(F(2), F(3), F(4)) : (object)F(2)); var m = (M)o; if (a[0][0] == 'c') cold[a[0][1] - '0'] = m; else if (a[0][0] == 'w') warm[a[0][1] - '0'] = m; else if (a[0] == "inside") inside = m; else if (a[0] == "finale") finale = m; else if (a[0] == "endless") endless = m; else blizzard = m; } key = -98; }
        // ---------------------------------------------------------------- start
        static readonly int ISunDir = Shader.PropertyToID("_TF_SunDir"), ISun = Shader.PropertyToID("_TF_SunCol"), ITop = Shader.PropertyToID("_TF_SkyTop"), IMid = Shader.PropertyToID("_TF_SkyMid"), ILow = Shader.PropertyToID("_TF_SkyLow"), IBounce = Shader.PropertyToID("_TF_GroundBounce"), IFogCol = Shader.PropertyToID("_TF_FogCol"), ITint = Shader.PropertyToID("_TF_ShadowTint"), IGlow = Shader.PropertyToID("_TF_Glow"), IFog = Shader.PropertyToID("_TF_Fog"), ILamp = Shader.PropertyToID("_TF_Lamp"), ILampCol = Shader.PropertyToID("_TF_LampCol"), ILampN = Shader.PropertyToID("_TF_LampN"), IBeam = Shader.PropertyToID("_TF_Beam"), IBeamCol = Shader.PropertyToID("_TF_BeamCol"), IWind = Shader.PropertyToID("_TF_Wind"), ITime = Shader.PropertyToID("_TF_Time"), ITruck = Shader.PropertyToID("_TF_Truck"), IOn = Shader.PropertyToID("_TF_On"), ICloud = Shader.PropertyToID("_Cloud"), ILit = Shader.PropertyToID("_CloudLit"), IDark = Shader.PropertyToID("_CloudDark"), IHills = Shader.PropertyToID("_Hills");
        readonly float[] on = new float[16]; int labSeen = -1; bool inited; GlobalKeyword low; bool lowOk;
        public void Init()
        {
            Moods(); Textures(); try { low = GlobalKeyword.Create("_LOW"); lowOk = true; } catch { }
            Material Mat(string n) { var s = Resources.Load<Shader>("Shaders/" + n); if (!s) s = Shader.Find("TenFoot/" + n); if (!s) { Debug.LogError("Look: no shader " + n); s = Shader.Find("Universal Render Pipeline/Lit"); } return s ? new Material(s) { name = n, enableInstancing = true, hideFlags = HideFlags.DontSave } : null; }
            World = Mat("World"); Sky = Mat("Sky"); RenderSettings.skybox = Sky; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            var g = new GameObject("Sun"); g.transform.SetParent(transform, false); Sun = g.AddComponent<Light>(); Sun.type = LightType.Directional; Sun.shadows = LightShadows.Soft; Sun.shadowStrength = 1; Sun.shadowBias = .05f; Sun.shadowNormalBias = .4f; Sun.renderMode = LightRenderMode.ForcePixel; RenderSettings.sun = Sun;
            Lens(); inited = true; SetTier(G.Set.Quality >= 0 ? Mathf.Clamp(G.Set.Quality, 0, 3) : Guess(), true); LabAll(); key = -99; Go(Key(), 0); Push(0);
            for (int i = 0; i < 4; i++) beam[i] = new Vector4(0, -900, 0, i % 2 == 0 ? 1 : .9f);
        }

        // ---------------------------------------------------------------- the lens
        Volume vol; Bloom bloom; Tonemapping tone; ColorAdjustments grade; Vignette vig; LiftGammaGain lgg; ChannelMixer mix; FilmGrain grain; ShadowsVolumeOverride shad; float flash; Color flashCol;
        void Lens()
        {
            var g = new GameObject("Lens"); g.transform.SetParent(transform, false); vol = g.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10; var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.hideFlags = HideFlags.DontSave; vol.sharedProfile = p; T Add<T>() where T : VolumeComponent => p.Add<T>(true);
            bloom = Add<Bloom>(); bloom.threshold.Override(1.2f); bloom.intensity.Override(.5f); bloom.scatter.Override(.64f); bloom.clamp.Override(40); tone = Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES); grade = Add<ColorAdjustments>(); vig = Add<Vignette>(); vig.smoothness.Override(.55f); vig.color.Override(new Color(.01f, .012f, .03f)); lgg = Add<LiftGammaGain>(); mix = Add<ChannelMixer>(); mix.greenOutGreenIn.Override(93); mix.greenOutBlueIn.Override(7); /* ACES bends blue towards violet and orange towards lemon: lean the other way first, white stays white */ grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(.10f); grain.response.Override(.8f); shad = Add<ShadowsVolumeOverride>();
        }
        /// <summary>A short brightening of the whole picture (the thaw reaching you, the machine taking the form). Does nothing when flashes are switched off.</summary>
        public void Flash(float stops) { if (G.Set.Flashes) flash = Mathf.Max(flash, Mathf.Min(stops, 1.2f)); }

        // ---------------------------------------------------------------- quality
        float slowT, fastT, since, avg = 1 / 60f; int ceiling = 3;
        static int Guess()
        {
            string n = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant(); int mem = SystemInfo.graphicsMemorySize; bool soft = n.Contains("swiftshader") || n.Contains("llvmpipe") || n.Contains("software"), weak = n.Contains("intel") && !n.Contains("arc") || n.Contains("uhd") || n.Contains("iris") || n.Contains("mali") || n.Contains("adreno") || n.Contains("powervr"); if (soft) return 0;
            if (Application.isMobilePlatform) return n.Contains("apple") || n.Contains("adreno (tm) 7") || n.Contains("adreno (tm) 8") ? 1 : 0; if (Application.platform == RuntimePlatform.WebGLPlayer) return weak ? 0 : n.Contains("nvidia") || n.Contains("radeon") || n.Contains("apple") ? 2 : 1; return weak ? 1 : mem >= 7500 ? 3 : mem >= 3500 ? 2 : 1;
        }
        public void SetTier(int t, bool force = false)
        {
            t = Mathf.Clamp(t, 0, 3); if (t == Tier && !force) return; Tier = t; since = 0; slowT = fastT = 0; if (QualitySettings.count == 4 && QualitySettings.GetQualityLevel() != t) QualitySettings.SetQualityLevel(t, true);
            if (lowOk) Shader.SetKeyword(low, t == 0); if (t == 0) Shader.EnableKeyword("_LOW"); else Shader.DisableKeyword("_LOW");
            bool web = Application.platform == RuntimePlatform.WebGLPlayer || Application.isMobilePlatform; shad.maxShadowDistance.Override(web ? new[] { 55f, 80f, 120f, 150f }[t] : new[] { 60f, 95f, 150f, 200f }[t]); shad.cascadeCount.Override(new[] { 1, 2, 4, 4 }[t]); shad.cascadeSplit0.Override(new[] { .3f, .26f, .10f, .09f }[t]); shad.cascadeSplit1.Override(.24f); shad.cascadeSplit2.Override(.52f); shad.lastCascadeBorder.Override(.15f);
            bloom.highQualityFiltering.Override(t >= 2); bloom.maxIterations.Override(new[] { 4, 5, 6, 7 }[t]); bloom.downscale.Override(t == 0 ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half); grain.active = t > 0; try { TierChanged?.Invoke(t); } catch (Exception e) { Debug.LogException(e); }
        }
        void Measure(float ud)
        {
            int want = G.Set.Quality; if (want >= 0) { if (want != Tier) SetTier(want); return; } if (Shots.Running || !Application.isFocused || ud > .25f || Time.captureDeltaTime > 0) return; since += ud; avg += (ud - avg) * Mathf.Min(1, ud * 1.5f); if (since < 3.5f) return;
            // two steps apart on purpose: what is dropped for being slow is not picked up again
            if (avg > 1 / 43f) slowT += ud; else slowT = Mathf.Max(0, slowT - ud * 2); if (avg < 1 / 57f) fastT += ud; else fastT = 0;
            if (slowT > 2.5f && Tier > 0) { ceiling = Tier - 1; SetTier(Tier - 1); } else if (fastT > 30 && Tier < Mathf.Min(ceiling, Guess())) SetTier(Tier + 1);
        }

        // ---------------------------------------------------------------- graphics lab
        /// <summary>1 noise 2 normal 3 rough 4 ao 5 shadow 6 sss 7 mirror 8 caustic 9 rim 10 fog 11 bloom 12 aces. Remembered in the settings.</summary>
        public void Lab(int technique, bool state) { if (technique < 1 || technique > 12) return; if (state) G.Set.LabOff &= ~(1 << technique); else G.Set.LabOff |= 1 << technique; LabAll(); }
        public bool LabOn(int technique) => (G.Set.LabOff & 1 << technique) == 0;
        void LabAll() { labSeen = G.Set.LabOff; for (int i = 0; i < 16; i++) on[i] = (labSeen & 1 << i) == 0 ? 1 : 0; Shader.SetGlobalFloatArray(IOn, on); if (Sun) Sun.shadows = LabOn(5) ? LightShadows.Soft : LightShadows.None; if (tone) tone.mode.Override(LabOn(12) ? TonemappingMode.ACES : TonemappingMode.None); }

        // ---------------------------------------------------------------- lamps
        struct LampRec { public Vector3 At; public float Range, Level, Phase, Goal; public Vector3 Col; public bool Used; }
        LampRec[] lamps = new LampRec[256]; int lampTop, lampFree = -1; readonly Vector4[] lp = new Vector4[24], lc = new Vector4[24]; readonly int[] near = new int[25]; readonly float[] nearD = new float[25];
        /// <summary>A real light: comes on with a flicker. Range in metres; colour is linear light, about 1 for a street lamp (what the hour does to it is added here). Returns an id for LampOff, LampMove, LampSet.</summary>
        public int Lamp(Vector3 at, float range, Color colour)
        {
            int i = lampFree; if (i >= 0) { lampFree = (int)lamps[i].Range; } else { if (lampTop == lamps.Length) Array.Resize(ref lamps, lampTop * 2); i = lampTop++; }
            lamps[i] = new LampRec { At = at, Range = Mathf.Max(.5f, range), Col = Amber(colour), Goal = 1, Level = G.Boot && G.Boot.Ready ? 0 : 1, Phase = i * 1.731f % 6.283f, Used = true }; return i;
        }
        /// <summary>Warm light on blue snow goes grey unless it is a good deal more amber than one would think.</summary>
        static Vector3 Amber(Color c) { float a = Mathf.Max(.0001f, Mathf.Max(c.r, Mathf.Max(c.g, c.b))); return V(Mathf.Pow(c.r / a, 1.55f), Mathf.Pow(c.g / a, 1.55f), Mathf.Pow(c.b / a, 1.55f)) * a; }
        public void LampOff(int id) { if (id < 0 || id >= lampTop || !lamps[id].Used) return; lamps[id] = new LampRec { Range = lampFree }; lampFree = id; }
        public void LampMove(int id, Vector3 at) { if (id >= 0 && id < lampTop && lamps[id].Used) lamps[id].At = at; }
        /// <summary>How bright, 0..1 (glides there).</summary>
        public void LampLevel(int id, float level) { if (id >= 0 && id < lampTop && lamps[id].Used) lamps[id].Goal = level; }
        public void LampSet(int id, float range, Color colour) { if (id >= 0 && id < lampTop && lamps[id].Used) { lamps[id].Range = Mathf.Max(.5f, range); lamps[id].Col = Amber(colour); } }
        void Lamps(float dt)
        {
            int max = LampMax, n = 0; Vector3 eye = Vector3.zero; if (G.Eye && G.Eye.Cam) { var t = G.Eye.Cam.transform; Vector3 f = t.forward; f.y = 0; eye = t.position + (f.sqrMagnitude > .01f ? f.normalized : Vector3.forward) * (G.Boot && G.Boot.Mode == Mode.Depot ? 3 : 16); } else if (G.Truck) eye = G.At(G.Truck.Pos, 2);
            for (int i = 0; i < lampTop; i++)
            {
                ref var l = ref lamps[i]; if (!l.Used) continue; l.Level = Mathf.MoveTowards(l.Level, l.Goal, dt * 1.6f); if (l.Level <= 0) continue; float dx = l.At.x - eye.x, dy = l.At.y - eye.y, dz = l.At.z - eye.z, d = Mathf.Max(0, Mathf.Sqrt(dx * dx + dy * dy + dz * dz) - l.Range * .5f); if (d > 170 || n > max && d >= nearD[n - 1]) continue;
                int j = n <= max ? n++ : n - 1; while (j > 0 && nearD[j - 1] > d) { nearD[j] = nearD[j - 1]; near[j] = near[j - 1]; j--; } nearD[j] = d; near[j] = i;
            }
            // the first one that does not fit is the measure: everything has faded out by the time it is that far away
            float rim = n > max ? nearD[max] : 170; int halos = Tier == 0 ? 4 : 10; float hrim = n > halos ? nearD[halos] : 170; int m = Mathf.Min(n, max); float power = Mathf.Lerp(.85f, 3.5f, cur.Night) * cur.Lamp, t0 = clock;
            for (int i = 0; i < 24; i++)
            {
                if (i >= m) { lp[i] = new Vector4(0, -900, 0, 1); lc[i] = Vector4.zero; continue; }
                ref var l = ref lamps[near[i]]; float d = nearD[i], f = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(rim * .72f, rim * .985f, d)), h = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hrim * .6f, hrim * .97f, d)), a = l.Level; if (a < 1 && l.Goal > 0) a *= .55f + .45f * Mathf.Sign(Mathf.Sin(t0 * 37 + l.Phase) + .35f); a *= .965f + .035f * Mathf.Sin(t0 * 1.9f + l.Phase) * Mathf.Sin(t0 * 7.3f + l.Phase * 3);
                lp[i] = new Vector4(l.At.x, l.At.y, l.At.z, l.Range); Vector3 c = l.Col * (a * f * power); lc[i] = new Vector4(c.x, c.y, c.z, h);
            }
            Shader.SetGlobalVectorArray(ILamp, lp); Shader.SetGlobalVectorArray(ILampCol, lc); Shader.SetGlobalInteger(ILampN, m);
        }

        // ---------------------------------------------------------------- headlights
        readonly Vector4[] beam = new Vector4[4], beamCol = new Vector4[2]; int beamFrame = -9;
        /// <summary>The truck tells where its two lamps are each frame. If it never does, they are worked out from where it stands.</summary>
        public void Beams(Vector3 left, Vector3 right, Vector3 dirLeft, Vector3 dirRight, float range, Color colour)
        {
            beamFrame = Time.frameCount; dirLeft.Normalize(); dirRight.Normalize(); beam[0] = new Vector4(left.x, left.y, left.z, range); beam[1] = new Vector4(dirLeft.x, dirLeft.y, dirLeft.z, .84f); beam[2] = new Vector4(right.x, right.y, right.z, range); beam[3] = new Vector4(dirRight.x, dirRight.y, dirRight.z, .84f); float p = Mathf.Lerp(.14f, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .82f, cur.Night))); beamCol[0] = beamCol[1] = new Vector4(colour.r * p, colour.g * p, colour.b * p, 0);
        }
        void DefaultBeams()
        {
            if (!G.Truck || Time.frameCount - beamFrame <= 1) return; var t = G.Truck.Body; Vector3 f, r, o; if (t) { f = t.forward; r = t.right; o = t.position; } else { float y = G.Truck.Yaw; f = V(Mathf.Sin(y), 0, Mathf.Cos(y)); r = V(f.z, 0, -f.x); o = G.At(G.Truck.Pos); }
            Vector3 u = Vector3.Cross(f, r), a = o + f * 3.15f + u * 1.25f; float range = 38; if (G.R != null && G.R.T.LightRange > 5) range = G.R.T.LightRange; int was = beamFrame; Beams(a - r * .78f, a + r * .78f, f - u * .10f - r * .03f, f - u * .10f + r * .03f, range, new Color(4.6f, 3.4f, 2.0f)); beamFrame = was;
        }

        // ---------------------------------------------------------------- every frame
        Vector2 lastAt; // a tow or a lift across the county: the light is already there when you arrive
        public void Step(float dt)
        {
            if (!inited) return; if (dt < 0 || float.IsNaN(dt)) dt = 0; float ud = Time.unscaledDeltaTime; dt = Mathf.Min(Mathf.Max(dt, 0), .05f); clock += dt * (G.Set.ReducedMotion ? .4f : 1); Measure(ud); if (labSeen != G.Set.LabOff) LabAll();
            int want = Key(); bool leapt = false; if (G.Truck) { var tp = G.Truck.Pos; leapt = Mathf.Abs(tp.X - lastAt.x) + Mathf.Abs(tp.Z - lastAt.y) > 60; lastAt = new Vector2(tp.X, tp.Z); } if (want != key) Go(want, leapt ? .3f : want >= 100 + Finale && want != 100 + Inside ? 14 : want == 100 + Inside || key == 100 + Inside ? 1.1f : want >= 10 && want < 100 && key == want - 10 ? 7 : 11);
            if (k < 1) { k = Mathf.Min(1, k + dt / Mathf.Max(.01f, dur)); float e = k * k * (3 - 2 * k); cur = M.Lerp(from, to, e); } Gust = Mathf.MoveTowards(Gust, 0, dt * .35f); Push(dt);
        }
        void Push(float dt)
        {
            ref readonly M m = ref cur; float t = clock, breathe = Mathf.PerlinNoise(t * .09f, 3.7f), gust = Mathf.Clamp01(Mathf.PerlinNoise(t * .21f, 9.1f) * 1.5f - .35f); float snow = Mathf.Clamp01(m.Snow * (.75f + .5f * breathe) + Gust); float dens = m.Dens * (.85f + .3f * breathe) * (1 + m.Snow * gust * .8f) + Gust * .02f;
            Shader.SetGlobalVector(ISunDir, m.Dir); Shader.SetGlobalVector(ISun, m.Sun); Shader.SetGlobalVector(ITop, m.Top); Shader.SetGlobalVector(IMid, m.Mid); Shader.SetGlobalVector(ILow, m.Low); Shader.SetGlobalVector(IBounce, m.Bounce); Shader.SetGlobalVector(IFogCol, new Vector4(m.Fog.x, m.Fog.y, m.Fog.z, Mathf.Clamp01(m.FogMix + Gust * .5f))); Shader.SetGlobalVector(ITint, new Vector4(1, 1, 1.05f, 1)); Shader.SetGlobalVector(IGlow, m.Glow);
            Shader.SetGlobalVector(IFog, new Vector4(dens, Mathf.Max(m.Fall, .0005f), m.Base, m.Start)); float wa = .7f + Mathf.Sin(t * .031f) * .5f; float ws = m.Wind * (.7f + .8f * gust) + Gust * 10; Shader.SetGlobalVector(IWind, new Vector4(Mathf.Sin(wa) * ws, 0, Mathf.Cos(wa) * ws, Mathf.Clamp01(gust * Mathf.Clamp01(m.Wind * .16f + .25f) + Gust))); Shader.SetGlobalVector(ITime, new Vector4(t, snow, m.Night, m.Aurora));
            if (G.Truck) { var p = G.C != null ? G.At(G.Truck.Pos) : Vector3.zero; Shader.SetGlobalVector(ITruck, new Vector4(p.x, p.y, p.z, G.Truck.Yaw)); }
            if (Sun) { Sun.transform.rotation = Quaternion.LookRotation(-m.Dir, Mathf.Abs(m.Dir.y) > .99f ? Vector3.forward : Vector3.up); float a = Mathf.Max(m.Sun.x, Mathf.Max(m.Sun.y, m.Sun.z)); Sun.color = new Color(m.Sun.x / a, m.Sun.y / a, m.Sun.z / a).gamma; Sun.intensity = a; } RenderSettings.ambientLight = C(m.Mid).gamma;
            if (Sky) { Sky.SetVector(ICloud, new Vector4(m.Cover, 1 + m.Wind * .35f, m.Veil, m.Moon)); Sky.SetVector(ILit, m.Lit); Sky.SetVector(IDark, m.Dark); Sky.SetVector(IHills, m.Hills); }
            DefaultBeams(); Shader.SetGlobalVectorArray(IBeam, beam); Shader.SetGlobalVectorArray(IBeamCol, beamCol); Lamps(dt);
            flash = Mathf.MoveTowards(flash, 0, dt * 1.4f); grade.postExposure.Override(m.Exp + flash); grade.contrast.Override(LabOn(12) ? m.Con : 0); grade.saturation.Override(LabOn(12) ? m.Sat : 0); bloom.intensity.Override(LabOn(11) ? m.Bloom : 0); vig.intensity.Override(m.Vig); lgg.lift.Override(new Vector4(m.Lift.x, m.Lift.y, m.Lift.z, 0)); lgg.gamma.Override(new Vector4(m.Gamma.x, m.Gamma.y, m.Gamma.z, 0)); lgg.gain.Override(new Vector4(m.Gain.x, m.Gain.y, m.Gain.z, 0));
        }

        // ---------------------------------------------------------------- pictures
        public Texture2D NoisePic, SparklePic;
        void Textures()
        {
            Texture arr(string n, Color32 c) { var t = Resources.Load<Texture2DArray>("Textures/" + n); if (t) { t.wrapMode = TextureWrapMode.Repeat; return t; } Debug.LogWarning("Look: no texture array " + n + ", plain one instead"); var a = new Texture2DArray(4, 4, 16, TextureFormat.RGBA32, false, true); var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = c; for (int i = 0; i < 16; i++) a.SetPixels32(px, i); a.Apply(); return a; }
            Shader.SetGlobalTexture("_TF_Surface", arr("surface", new Color32(128, 128, 128, 170))); Shader.SetGlobalTexture("_TF_Bump", arr("bump", new Color32(128, 128, 255, 128)));
            const int N = 256; var h = new Vector4[N * N]; float lo = 9, hi = -9, lo2 = 9, hi2 = -9;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N, a = 0, b = 0, c = 0, w = .5f; for (int o = 0; o < 5; o++) { a += w * Wrap(u, v, 4 << o, o * 31 + 1); w *= .5f; } w = .5f; for (int o = 0; o < 3; o++) { b += w * Wrap(u, v, 24 << o, o * 17 + 77); w *= .55f; } w = .5f; for (int o = 0; o < 4; o++) { float q = 1 - Mathf.Abs(Wrap(u, v, 5 << o, o * 13 + 201) * 2 - 1); c += w * q * q; w *= .5f; }
                h[y * N + x] = new Vector4(a, b, c, Noise.Hash(x, y, 5)); lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); lo2 = Mathf.Min(lo2, b); hi2 = Mathf.Max(hi2, b);
            }
            bool half = SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf); NoisePic = new Texture2D(N, N, half ? TextureFormat.RGBAHalf : TextureFormat.RGBA32, true, true) { name = "Noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2, hideFlags = HideFlags.DontSave }; var cc = new Color[N * N]; for (int i = 0; i < cc.Length; i++) cc[i] = new Color(Mathf.InverseLerp(lo, hi, h[i].x), Mathf.InverseLerp(lo2, hi2, h[i].y), h[i].z, h[i].w); NoisePic.SetPixels(cc); NoisePic.Apply(true, true); Shader.SetGlobalTexture("_TF_Noise", NoisePic);
            // snow glitter: every texel is one crystal. rg which way it leans, b how rare, a when it twinkles
            SparklePic = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "Sparkle", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave }; var sp = new Color32[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) sp[y * N + x] = new Color32((byte)(Noise.Hash(x, y, 11) * 255), (byte)(Noise.Hash(x, y, 12) * 255), (byte)(Noise.Hash(x, y, 13) * 255), (byte)(Noise.Hash(x, y, 14) * 255)); SparklePic.SetPixels32(sp); SparklePic.Apply(true, true); Shader.SetGlobalTexture("_TF_Sparkle", SparklePic);
            foreach (var (n, c) in new[] { ("_TF_Climate", new Color(0, 0, 0, 0)), ("_TF_Mirror", Color.black) }) if (!Shader.GetGlobalTexture(n)) { var t = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.DontSave }; t.SetPixel(0, 0, c); t.Apply(); Shader.SetGlobalTexture(n, t); }
        }
        static float Wrap(float u, float v, int f, int seed) { u *= f; v *= f; int x = (int)u, y = (int)v; float a = u - x, b = v - y; a = a * a * a * (a * (a * 6 - 15) + 10); b = b * b * b * (b * (b * 6 - 15) + 10); int x1 = (x + 1) % f, y1 = (y + 1) % f; float p = Noise.Hash(x, y, seed), q = Noise.Hash(x1, y, seed), r = Noise.Hash(x, y1, seed), s = Noise.Hash(x1, y1, seed); return p + (q - p) * a + (r - p) * b + (p - q - r + s) * a * b; }
        void OnDestroy() { Shader.DisableKeyword("_LOW"); }
    }
}
