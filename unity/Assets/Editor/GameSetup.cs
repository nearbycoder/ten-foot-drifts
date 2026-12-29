using System;
using System.IO;
using System.Linq;
using Kit.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace TenFoot.EditorTools
{
    /// <summary>What this game wants done to the project besides the kit's own setup: the scene, the UI panel, how sounds and pictures are imported.</summary>
    public static class GameSetup
    {
        [SetupStep(0)]
        public static void SceneFile()
        {
            const string p = "Assets/Scenes/County.unity"; if (File.Exists(p)) return; var t = Type.GetType("TenFoot.Boot, TenFoot.Game"); if (t == null) { Debug.LogError("SETUP no Boot class"); return; }
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Boot").AddComponent(t); EditorSceneManager.SaveScene(s, p); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(p, true) };
        }
        [SetupStep(1)]
        public static void Panel()
        {
            Directory.CreateDirectory("Assets/Resources/UI"); string tss = "Assets/Resources/UI/Theme.tss"; if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
            var p = Setup.Asset("Assets/Resources/UI/Panel.asset", () => ScriptableObject.CreateInstance<PanelSettings>()); p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1920, 1080); p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; p.match = 1; p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss); EditorUtility.SetDirty(p);
        }
        [SetupStep(2)]
        public static void Sounds()
        {
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(g); if (!(AssetImporter.GetAtPath(path) is AudioImporter a)) continue; bool music = path.Contains("/Music/"); const string mark = "tfd-sound-2"; if (a.userData == mark) continue;
                AudioImporterSampleSettings Want(AudioImporterSampleSettings s, float q) { s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = q; s.preloadAudioData = !music; return s; }
                a.defaultSampleSettings = Want(a.defaultSampleSettings, music ? .62f : .6f); a.loadInBackground = music;
                var w = Want(a.defaultSampleSettings, music ? .3f : .35f); w.compressionFormat = AudioCompressionFormat.AAC; a.SetOverrideSampleSettings("WebGL", w); a.userData = mark; a.SaveAndReimport();      // a visitor of the page downloads this, so it is lighter there
            }
        }
        [SetupStep(3)]
        public static void Look()
        {
            var t = AppDomain.CurrentDomain.GetAssemblies().SelectMany(x => { try { return x.GetTypes(); } catch { return Type.EmptyTypes; } }).FirstOrDefault(x => x.Name == "LookSetup"); var m = t?.GetMethod("Run"); if (m == null) { Debug.LogWarning("SETUP no LookSetup.Run yet"); return; } m.Invoke(null, null);
        }
        /// <summary>Every material is made in code, so nothing in the project says it is instanced: keep all instancing variants, or the players come out empty.</summary>
        [SetupStep(5)]
        public static void KeepInstancing() { var g = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var p = g.FindProperty("m_InstancingStripping"); if (p == null) { Debug.LogError("SETUP no m_InstancingStripping"); return; } p.intValue = 2; g.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); }

        [SetupStep(4)]
        public static void Web() { PlayerSettings.WebGL.emscriptenArgs = ""; PlayerSettings.stripEngineCode = true; PlayerSettings.allowUnsafeCode = true; PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed; }
    }
}
