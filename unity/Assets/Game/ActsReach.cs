using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>What Acts asks of the others, in one place. Snd, Fx and UI listen to the rules themselves, so only what a scene adds is here.</summary>
    public partial class Acts
    {
        void Sounds(string name, float volume = 1, float pitch = 1, Vector3? at = null) { if (at is Vector3 p) G.Snd.At(name, p, volume, pitch); else G.Snd.Play(name, volume, pitch); }
        void PowderFront(int slope, float t) => G.Fx.Avalanche(G.C.Slopes[slope], t);
        /// <summary>The edge of spring has come this far; share 0..1 of the region is behind it. The rules follow the picture.</summary>
        void ThawWave(int r, V2 from, float radius, float share)
        {
            var s = G.R.S; if (share >= 1) { G.Land.Climate(r, 1, 1); G.Land.ThawWave(from, 0, r); G.Snow.SetThaw(r, 1); if (s.ThawRegion == r) s.Thawing = 1; return; }
            G.Land.ThawWave(from, radius, r); if (s.ThawRegion == r) s.Thawing = share; G.Snow.SetThaw(r, share);
        }
        void Music(string name) { if (name == null) G.Snd.SongEnd(); else G.Snd.Song(name); }
        void Quiet(float level, float seconds) => G.Snd.Quiet(level, seconds);
        void Crowd(bool on) { G.Snd.Crowd(on); G.Life.LineTheRoad(on && road != null ? road.ToArray() : null, on); }

        // ---------------------------------------------------------------- snow that stands still. Fx keeps the flakes' clock in one global; while a scene wants it otherwise, it is put back to where it was after Fx has written it
        static readonly int idDrift = Shader.PropertyToID("_FxDrift"), idWind = Shader.PropertyToID("_TF_Wind"), idTime = Shader.PropertyToID("_TF_Time"); Vector4 still; bool holding; float fell;
        static readonly int idFog = Shader.PropertyToID("_TF_Fog"); float cleared; Vector4 wroteT, wroteF;
        void LateUpdate()
        {
            if (G.Boot == null || !G.Boot.Ready) return; var t = Shader.GetGlobalVector(idTime); if (Hang <= 0 && Plumb <= 0)
            {
                // indoors it does not snow, whatever the mood outside is
                if (Scene == "machine" && Snowfall < t.y) { holding = false; Shader.SetGlobalVector(idTime, wroteT = new Vector4(t.x, Snowfall, t.z, t.w)); return; }
                // the sky clears a little with every road you open: less in the air, and further to see
                holding = false; if (cleared < .01f) return; var f = Shader.GetGlobalVector(idFog); if (t != wroteT) Shader.SetGlobalVector(idTime, wroteT = new Vector4(t.x, t.y * (1 - .6f * cleared), t.z, t.w)); if (f != wroteF) Shader.SetGlobalVector(idFog, wroteF = new Vector4(f.x * (1 - .45f * cleared), f.y, f.z, f.w)); return;   // each on its own: whoever did not write this frame must not be thinned twice
            }
            var d = Shader.GetGlobalVector(idDrift); if (!holding) { holding = true; still = d; fell = 0; } if (Plumb > 0 && Hang < 1) fell += Time.deltaTime * 1.9f * (1 - Hang);
            Shader.SetGlobalVector(idDrift, new Vector4(still.x, still.y + fell, still.z, Mathf.Min(still.w, .08f))); var w = Shader.GetGlobalVector(idWind); Shader.SetGlobalVector(idWind, new Vector4(w.x * .02f, 0, w.z * .02f, 0)); Shader.SetGlobalVector(idTime, new Vector4(t.x, Snowfall, t.z, t.w));
        }

        // ---------------------------------------------------------------- the light over the depot door
        int depotLamp = -1;
        void DepotLight() { if (depotLamp >= 0) return; var d = V2.Dir(G.C.DepotYaw); depotLamp = G.Look.Lamp(G.At(G.C.Depot + d * 9, 4.2f), 17, new Color(1.5f, .86f, .42f)); }
        void DepotDark(bool gently) { if (depotLamp < 0) return; if (gently) G.Look.LampLevel(depotLamp, 0); else { G.Look.LampOff(depotLamp); depotLamp = -1; } }
    }
}
