using System;
using System.IO;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Kit
{
    /// <summary>Opens saves in the right place on every platform, and tells you when to write one.</summary>
    public static class Saves
    {
        /// <summary>Raised when the game may be about to vanish: tab hidden, phone locked, quit. Write your save here.</summary>
        public static event Action Leaving;
        /// <summary>Short and unique per game. Every game on nearbycoder.github.io shares one browser storage, so set it before the first Open.</summary>
        public static string Game = "";
        static string Slug { get { string s = Game != "" ? Game : Application.productName; var c = s.ToLowerInvariant().ToCharArray(); for (int i = 0; i < c.Length; i++) if (!char.IsLetterOrDigit(c[i])) c[i] = '-'; return new string(c); } }
        /// <summary>Tests point this at an empty folder.</summary>
        public static string Folder;

        public static SaveStore<T> Open<T>(string name = "save", int version = 1) where T : class, new()
        {
            Host.Wake(); string key = Slug + "." + name; var s = new SaveStore<T>(Path.Combine(Folder ?? Application.persistentDataPath, name + ".kit"), version, v => JsonUtility.ToJson(v), j => JsonUtility.FromJson<T>(j));
#if UNITY_WEBGL && !UNITY_EDITOR
            // IndexedDB is written in the background and a closing tab does not wait for it. localStorage is written at once.
            s.MirrorPut = t => KitStorePut(key, t); s.MirrorGet = () => KitStoreGet(key); s.Flushed = KitFlush;
#endif
            return s;
        }
        internal static void Leave() { foreach (var d in Leaving?.GetInvocationList() ?? Array.Empty<Delegate>()) try { ((Action)d)(); } catch (Exception e) { Debug.LogException(e); } }
        public static void Copy(string text) {
#if UNITY_WEBGL && !UNITY_EDITOR
            KitCopy(text);
#else
            GUIUtility.systemCopyBuffer = text;
#endif
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void KitStorePut(string k, string v); [DllImport("__Internal")] static extern string KitStoreGet(string k); [DllImport("__Internal")] static extern void KitFlush(); [DllImport("__Internal")] static extern void KitCopy(string t);
#endif
    }

    /// <summary>The one hidden object the kit keeps alive. It passes on updates and the moments when the page or app goes away.</summary>
    public class Host : MonoBehaviour
    {
        static Host it; static bool quitting; public static event Action Tick, LateTick; public static event Action<bool> Shown;
        public static Host I { get { Wake(); return it; } }
        public static bool Hidden { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { it = null; Tick = LateTick = null; Shown = null; Hidden = quitting = false; }
        public static void Wake() { if (it || quitting || !Application.isPlaying) return; var g = new GameObject("Kit"); DontDestroyOnLoad(g); it = g.AddComponent<Host>();
#if UNITY_WEBGL && !UNITY_EDITOR
            KitWatch(g.name);
#endif
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void KitWatch(string o); [DllImport("__Internal")] static extern float KitDpr(); public static float Dpr => KitDpr();
#else
        public static float Dpr => Application.isMobilePlatform && Screen.dpi > 1 ? Mathf.Max(1, Screen.dpi / 160f) : 1;
#endif
        void Update() => Tick?.Invoke(); void LateUpdate() => LateTick?.Invoke();
        void Set(bool hidden) { if (hidden) Saves.Leave(); if (Hidden == hidden) return; Hidden = hidden; Shown?.Invoke(!hidden); }
        // From the browser.
        void OnPageHide() => Set(true); void OnPageShow() => Set(false);
        void OnApplicationPause(bool p) { if (p || Time.frameCount > 1) Set(p); }
        void OnApplicationFocus(bool f) { if (!f && !Application.isEditor) Saves.Leave(); }
        void OnApplicationQuit() { quitting = true; Saves.Leave(); }
    }
}
