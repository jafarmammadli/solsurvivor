// Editor-only: creates a few material assets inside Resources so that WebGL/mobile builds
// include the custom shaders and the emissive Lit variant, and keeps linear fog in builds.
using UnityEditor;
using UnityEngine;

namespace AstroScout.DevTools
{
    [InitializeOnLoad]
    static class AssetSetup
    {
        const string Root = "Assets/AstroScout/Resources";
        const string Dir = Root + "/AstroMats";

        static AssetSetup() { EditorApplication.delayCall += Ensure; }

        static void Ensure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!AssetDatabase.IsValidFolder("Assets/AstroScout")) return;
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets/AstroScout", "Resources");
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder(Root, "AstroMats");
            bool made = false;
            made |= Make(Dir + "/Unlit.mat", "AstroScout/Unlit", null);
            made |= Make(Dir + "/Sky.mat", "AstroScout/Sky", null);
            made |= Make(Dir + "/Hologram.mat", "AstroScout/Hologram", null);
            made |= Make(Dir + "/Lit.mat", "Universal Render Pipeline/Lit", m => m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None);
            made |= Make(Dir + "/LitEmissive.mat", "Universal Render Pipeline/Lit", m =>
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            });
            if (made) AssetDatabase.SaveAssets();
            KeepLinearFog();
        }

        static bool Make(string path, string shaderName, System.Action<Material> setup)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return false;
            var s = Shader.Find(shaderName);
            if (s == null) return false;
            var m = new Material(s);
            if (setup != null) setup(m);
            AssetDatabase.CreateAsset(m, path);
            return true;
        }

        static void KeepLinearFog()
        {
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs == null || gs.Length == 0) return;
            var so = new SerializedObject(gs[0]);
            var strip = so.FindProperty("m_FogStripping");
            var keep = so.FindProperty("m_FogKeepLinear");
            if (strip == null || keep == null) return;
            if (strip.intValue == 1 && keep.boolValue) return;
            strip.intValue = 1; keep.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
