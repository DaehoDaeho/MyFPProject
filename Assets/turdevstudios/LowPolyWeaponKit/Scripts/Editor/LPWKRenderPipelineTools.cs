using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace turdevstudios.LowPolyWeaponKit.Editor
{
    /// <summary>
    /// Switches every kit material to the render pipeline the project currently uses (Built-in Standard or URP Lit),
    /// keeping color, texture, metallic, smoothness, emission and transparency. Model materials are rebuilt by
    /// re-importing the FBX files (Unity then creates them for the active pipeline); standalone .mat assets are
    /// converted in place. Works in both directions. When a URP project still has Built-in kit materials, the user
    /// is offered the conversion once per editor session.
    /// </summary>
    [InitializeOnLoad]
    public static class LPWKRenderPipelineTools
    {
        const string Kit = "Assets/turdevstudios/LowPolyWeaponKit";
        const string Menu = "Tools/turdevstudios/Low Poly Weapon Kit/";
        const string AskedKey = "LPWK_PipelineAsked";

        static LPWKRenderPipelineTools() => EditorApplication.delayCall += OfferConversion;

        static bool UsingSrp => GraphicsSettings.currentRenderPipeline != null;

        static Shader TargetShader()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            return rp != null && rp.defaultShader != null ? rp.defaultShader : Shader.Find("Standard");
        }

        [MenuItem(Menu + "Convert Materials To Active Render Pipeline", priority = 0)]
        public static void ConvertAll()
        {
            var target = TargetShader();
            if (target == null) { Debug.LogError("[LPWK] No lit shader found for the active render pipeline."); return; }

            int mats = 0, models = 0;
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var path in Find("t:Material"))
                {
                    if (!path.EndsWith(".mat")) continue;
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null || m.shader == target || !IsLit(m.shader)) continue;
                    Convert(m, target);
                    EditorUtility.SetDirty(m);
                    mats++;
                }
                foreach (var path in Find("t:Model"))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    models++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            Debug.Log($"[LPWK] Converted {mats} materials and re-imported {models} models for '{target.name}'.");
        }

        static void OfferConversion()
        {
            if (!UsingSrp || SessionState.GetBool(AskedKey, false)) return;
            SessionState.SetBool(AskedKey, true);
            foreach (var path in Find("t:Material"))
            {
                if (!path.EndsWith(".mat")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == null || m.shader.name != "Standard") continue;
                if (EditorUtility.DisplayDialog("Low Poly Weapon Kit",
                        "This project uses a Scriptable Render Pipeline (URP) but the kit's materials are still set up for the Built-in pipeline.\n\nConvert them now?",
                        "Convert", "Later"))
                    ConvertAll();
                return;
            }
        }

        static IEnumerable<string> Find(string filter)
        {
            if (!AssetDatabase.IsValidFolder(Kit)) yield break;
            foreach (var guid in AssetDatabase.FindAssets(filter, new[] { Kit }))
                yield return AssetDatabase.GUIDToAssetPath(guid);
        }

        static bool IsLit(Shader s) =>
            s != null && (s.name == "Standard" || s.name.StartsWith("Universal Render Pipeline/Lit") || s.name.StartsWith("Universal Render Pipeline/Simple Lit"));

        static void Convert(Material m, Shader target)
        {
            // Read in pipeline-neutral terms.
            var color = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float smooth = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.5f;
            bool emissive = m.IsKeywordEnabled("_EMISSION");
            var emission = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
            bool transparent = m.renderQueue >= (int)RenderQueue.Transparent;

            m.shader = target;
            m.shaderKeywords = new string[0];
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (transparent) LPWKModelImporter.MakeGlass(m, color);
            else m.renderQueue = -1;
        }
    }
}
