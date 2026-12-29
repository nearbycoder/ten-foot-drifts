using System;
using UnityEngine;

namespace TenFoot
{
    /// <summary>The save on disk: rules as text, snow as bytes. Checked, backed up, written beside and swapped by the kit's SaveStore; browsers get a second copy at once in localStorage.</summary>
    public static class Store
    {
        [Serializable] public class Box { public string rules = "", snow = "", name = ""; public int format = 1; }
        static Kit.SaveStore<Box> disk; static Kit.SaveStore<Settings> prefs; static readonly Box box = new(); static float last; public static bool Off; public static string Problem => disk?.Problem ?? "";
        static Kit.SaveStore<Box> Disk { get { if (disk == null) { Kit.Saves.Game = "ten-foot-drifts"; disk = Kit.Saves.Open<Box>("county", 1); } return disk; } }
        static Kit.SaveStore<Settings> Prefs { get { if (prefs == null) { Kit.Saves.Game = "ten-foot-drifts"; prefs = Kit.Saves.Open<Settings>("settings", 1); } return prefs; } }
        public static bool Exists { get { try { return !Off && Disk.Exists; } catch { return false; } } }
        public static void Hook() { Kit.Saves.Leaving -= Now; Kit.Saves.Leaving += Now; }
        public static void Settings() { try { G.Set = Prefs.Load() ?? new Settings(); } catch (Exception e) { Debug.LogWarning("settings: " + e.Message); G.Set = new Settings(); } }
        public static void SaveSettings() { if (Off) return; try { Prefs.Save(G.Set); } catch (Exception e) { Debug.LogWarning("settings: " + e.Message); } }
        static Box Fill() { G.R.S.SavedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); /* what the time away is counted from */ box.rules = G.R.SaveText(); box.snow = Convert.ToBase64String(G.Snow.Save()); return box; }
        /// <summary>Writes now if there is something to write.</summary>
        public static void Now() { if (Off || G.R == null || G.Boot == null || G.Boot.Mode == Mode.Title && G.R.S.PlayTime < 1) return; try { Disk.Save(Fill()); last = Time.unscaledTime; } catch (Exception e) { Debug.LogWarning("save: " + e.Message); } }
        public static void Step() { if (Time.unscaledTime - last > 12) { last = Time.unscaledTime; Now(); } }
        /// <summary>Loads into G.Snow and returns the rules, or null when there is nothing (or nothing readable).</summary>
        public static Rules Load() { if (Off) return null; try { if (!Disk.Exists) return null; var b = Disk.Load(); if (Disk.State != Kit.SaveState.Good || Problem.Length > 0) Debug.Log("TFD save: " + Disk.State + ", " + Problem); return Open(b); } catch (Exception e) { Debug.LogWarning("load: " + e.Message); return null; } }
        static Rules Open(Box b)
        {
            if (b == null || string.IsNullOrEmpty(b.rules)) return null; byte[] s = null; try { s = Convert.FromBase64String(b.snow ?? ""); } catch { }
            var snow = new SnowField(G.C); if (s != null && s.Length > 0) snow.Load(s); var r = Rules.LoadText(G.C, snow, b.rules); if (r == null) return null; G.Snow = snow; return r;
        }
        public static string Export() { try { return Disk.Export(Fill()); } catch (Exception e) { return "could not export: " + e.Message; } }
        public static bool Import(string text, out string why) { why = ""; try { if (!Disk.Import(text, out var b, out why)) return false; var r = Open(b); if (r == null) { why = "That save has no game in it."; return false; } G.R = r; Disk.Save(b); G.Boot.Restored(); return true; } catch (Exception e) { why = e.Message; return false; } }
        public static void Erase() { try { Disk.Erase(); } catch { } }
    }
}
