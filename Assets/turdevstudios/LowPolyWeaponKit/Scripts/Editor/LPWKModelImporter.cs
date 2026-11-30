using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit.Editor
{
    /// <summary>Import settings for the kit's FBX files: animation clips by frame range, generic rig, material tweaks.</summary>
    public class LPWKModelImporter : AssetPostprocessor
    {
        const string Root = "Assets/turdevstudios/LowPolyWeaponKit/";
        const string Icons = Root + "UI/Icons/";

        // Emissive materials (reticles, light lenses): color comes from the FBX, intensity from here.
        static readonly Dictionary<string, float> Emission = new Dictionary<string, float>
        {
            { "LPWK_Att_Reticle", 4f },
            { "LPWK_Att_LightLens", 1.5f },
        };

        // Frame ranges as authored in BlenderSource/Weapons/Pistol.blend (30 fps).
        static readonly Dictionary<string, (string name, int start, int end, bool loop)[]> Clips =
            new Dictionary<string, (string, int, int, bool)[]>
            {
                {
                    "FPS_Pistol", new[]
                    {
                        ("Idle", 1, 61, true),
                        ("Fire", 70, 82, false),
                        ("Fire_Last", 90, 102, false),
                        ("Reload", 110, 172, false),
                        ("Reload_Empty", 190, 265, false),
                        ("Draw", 280, 300, false),
                        ("Holster", 310, 325, false),
                        ("Inspect", 335, 425, false),
                    }
                },
                {
                    // BlenderSource/Weapons/Akimbo.blend (Fire = right gun, Fire_Alt = left gun)
                    "FPS_Akimbo", new[]
                    {
                        ("Idle", 1, 61, true),
                        ("Fire", 70, 80, false),
                        ("Fire_Alt", 85, 95, false),
                        ("Fire_Last", 100, 110, false),
                        ("Reload", 120, 166, false),
                        ("Reload_Empty", 190, 240, false),
                        ("Draw", 260, 280, false),
                        ("Holster", 290, 305, false),
                        ("Inspect", 315, 403, false),
                    }
                },
                {
                    // BlenderSource/Weapons/Rifle.blend
                    "FPS_Rifle", new[]
                    {
                        ("Idle", 1, 61, true),
                        ("Fire", 70, 79, false),
                        ("Fire_Last", 90, 99, false),
                        ("Reload", 110, 174, false),
                        ("Reload_Empty", 190, 265, false),
                        ("Draw", 280, 301, false),
                        ("Holster", 310, 326, false),
                        ("Inspect", 335, 433, false),
                    }
                },
            };

        // Smoothness / metallic per material; base colors come from the FBX itself.
        static readonly Dictionary<string, (float metallic, float smoothness)> Surface =
            new Dictionary<string, (float, float)>
            {
                { "LPWK_Pistol_Slide", (0.2f, 0.45f) },
                { "LPWK_Pistol_Frame_Tan", (0f, 0.3f) },
                { "LPWK_Pistol_Parts", (0.4f, 0.5f) },
                { "LPWK_Pistol_Barrel", (0.8f, 0.6f) },
                { "LPWK_Pistol_Dark", (0f, 0.3f) },
                { "LPWK_Rifle_Black", (0.2f, 0.45f) },
                { "LPWK_Rifle_Tan", (0f, 0.3f) },
                { "LPWK_Rifle_Parts", (0.4f, 0.5f) },
                { "LPWK_Rifle_Barrel", (0.8f, 0.6f) },
                { "LPWK_Rifle_Dark", (0f, 0.25f) },
                { "LPWK_Att_Black", (0.2f, 0.45f) },
                { "LPWK_Att_Tan", (0f, 0.3f) },
                { "LPWK_Att_Metal", (0.8f, 0.6f) },
                { "LPWK_Att_Dark", (0f, 0.25f) },
                { "LPWK_Att_Rubber", (0f, 0.1f) },
                { "LPWK_Att_Lens", (0.3f, 0.95f) },
                { "LPWK_Att_Glass", (0f, 0.97f) },
                { "LPWK_Att_Reticle", (0f, 0.6f) },
                { "LPWK_Att_LightLens", (0f, 0.9f) },
                { "LPWK_Brass", (1f, 0.65f) },
                { "LPWK_Bullet", (1f, 0.6f) },
                { "LPWK_Arms_Sleeve", (0f, 0.1f) },
                { "LPWK_Arms_Cuff", (0f, 0.1f) },
                { "LPWK_Arms_Glove", (0f, 0.35f) },
                { "LPWK_Arms_Skin", (0f, 0.35f) },
            };

        static string ModelName(string path) => System.IO.Path.GetFileNameWithoutExtension(path);

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (ModelImporter)assetImporter;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Root)) return;
            if (!Clips.TryGetValue(ModelName(assetPath), out var clips)) return;

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.resampleCurves = true;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReductionAndCompression;

            var list = new List<ModelImporterClipAnimation>();
            foreach (var c in clips)
            {
                list.Add(new ModelImporterClipAnimation
                {
                    name = c.name,
                    takeName = importer.defaultClipAnimations.Length > 0 ? importer.defaultClipAnimations[0].takeName : c.name,
                    firstFrame = c.start,
                    lastFrame = c.end,
                    loopTime = c.loop,
                });
            }
            importer.clipAnimations = list.ToArray();
        }

        void OnPostprocessMaterial(Material material)
        {
            if (!assetPath.StartsWith(Root)) return;
            if (!Surface.TryGetValue(material.name, out var s)) return;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", s.metallic);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", s.smoothness);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", s.smoothness);

            if (Emission.TryGetValue(material.name, out var intensity))
            {
                var baseColor = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", baseColor * intensity);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            if (material.name == "LPWK_Att_Glass") MakeGlass(material, new Color(0.62f, 0.8f, 0.86f, 0.14f));
        }

        /// <summary>Alpha-blended glass for optic lenses; works with the Built-in Standard shader and URP Lit.</summary>
        internal static void MakeGlass(Material m, Color tint)
        {
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (m.HasProperty("_Surface"))   // URP Lit
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else                             // Standard, "Transparent" mode keeps reflections on the glass
            {
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHABLEND_ON");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            }
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Icons)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 512;
        }
    }
}
