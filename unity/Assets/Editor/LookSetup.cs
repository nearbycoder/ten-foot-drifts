using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TenFoot.EditorTools
{
    /// <summary>How the pictures are imported and what the four render pipelines of the kit are set to for this game. Runs after the kit's own setup; safe to run again.</summary>
    public static class LookSetup
    {
        [MenuItem("Ten Foot/Set up look")]
        public static void Run()
        {
            foreach (var n in new[] { "surface", "bump" }) Array(n); string[] tiers = { "Low", "Medium", "High", "Ultra" };
            for (int t = 0; t < 4; t++)
            {
                string d = "Assets/Settings/Kit/" + tiers[t]; var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(d + ".asset"); if (!a) { Debug.LogWarning("LOOK no pipeline " + d); continue; } var o = new SerializedObject(a);
                Set(o, "m_AdditionalLightsRenderingMode", 0); Set(o, "m_AdditionalLightShadowsSupported", false); Set(o, "m_MSAA", new[] { 1, 2, 4, 4 }[t]); Set(o, "m_RenderScale", new[] { .8f, .95f, 1f, 1f }[t]); Set(o, "m_MainLightShadowmapResolution", new[] { 1024, 2048, 4096, 4096 }[t]); Set(o, "m_SoftShadowQuality", new[] { 1, 2, 3, 3 }[t]); Set(o, "m_ShadowDepthBias", 1f); Set(o, "m_ShadowNormalBias", .8f);
                Set(o, "m_RequireOpaqueTexture", false); Set(o, "m_SupportsLightCookies", false); Set(o, "m_SupportDataDrivenLensFlare", false); Set(o, "m_SupportScreenSpaceLensFlare", false); Set(o, "m_ReflectionProbeAtlas", false); Set(o, "m_MixedLightingSupported", false); Set(o, "m_EnableLODCrossFade", false); Set(o, "m_ColorGradingMode", 1); o.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a);
                var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(d + "Renderer.asset"); if (r) foreach (var f in r.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion)
                { f.SetActive(t > 0); var s = new SerializedObject(f); Set(s, "m_Settings.Intensity", 2.4f); Set(s, "m_Settings.Radius", 1.05f); Set(s, "m_Settings.DirectLightingStrength", .25f); Set(s, "m_Settings.Falloff", 130f); Set(s, "m_Settings.Downsample", t < 3); Set(s, "m_Settings.Samples", t < 2 ? 2 : 1); Set(s, "m_Settings.BlurQuality", t < 2 ? 1 : 0); s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(f); EditorUtility.SetDirty(r); }
            }
            AssetDatabase.SaveAssets(); Debug.Log("LOOK setup done");
        }
        static void Set(SerializedObject o, string n, object v) { var p = o.FindProperty(n); if (p == null) { Debug.LogWarning("LOOK no property " + n); return; } switch (v) { case bool b: p.boolValue = b; break; case int i: p.intValue = i; break; case float f: p.floatValue = f; break; } }
        /// <summary>One sheet of 4 x 4 pictures becomes an array of 16. DXT for computers, ASTC for phones; the web gets half the size.</summary>
        static void Array(string n)
        {
            string p = $"Assets/Resources/Textures/{n}.png"; if (!File.Exists(p)) { Debug.LogWarning("LOOK no " + p); return; } if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) return; var s = new TextureImporterSettings(); ti.ReadTextureSettings(s); const string mark = "tfd-look-2"; if (ti.userData == mark && s.textureShape == TextureImporterShape.Texture2DArray) return;
            s.textureType = TextureImporterType.Default; s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = 4; s.flipbookRows = 4; s.sRGBTexture = false; s.mipmapEnabled = true; s.wrapMode = TextureWrapMode.Repeat; s.filterMode = FilterMode.Trilinear; s.aniso = 8; s.alphaSource = TextureImporterAlphaSource.FromInput; s.alphaIsTransparency = false; s.npotScale = TextureImporterNPOTScale.None; ti.SetTextureSettings(s); ti.maxTextureSize = 4096; ti.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (var (pf, max, f) in new[] { ("Standalone", 4096, TextureImporterFormat.BC7), ("WebGL", 512, TextureImporterFormat.DXT5), ("Android", 1024, TextureImporterFormat.ASTC_6x6), ("iPhone", 2048, TextureImporterFormat.ASTC_6x6) }) ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = pf, overridden = true, maxTextureSize = max, format = f, compressionQuality = 50 }); ti.userData = mark; ti.SaveAndReimport();
        }
    }
}
