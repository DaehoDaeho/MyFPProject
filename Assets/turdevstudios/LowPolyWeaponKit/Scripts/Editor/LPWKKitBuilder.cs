using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace turdevstudios.LowPolyWeaponKit.Editor
{
    /// <summary>
    /// Authoring tool that (re)generates every kit asset from the source models: prefabs, attachment and weapon
    /// definitions, the weapon library and the two demo scenes. The package ships with all of these already
    /// generated, so users never need to run it; it is kept under <c>Advanced</c> for people who modify the source
    /// models or the tuning tables below. Running it again updates the existing assets in place (GUIDs are kept).
    /// </summary>
    public static class LPWKKitBuilder
    {
        const string Kit = "Assets/turdevstudios/LowPolyWeaponKit/";
        const string Menu = "Tools/turdevstudios/Low Poly Weapon Kit/";

        struct Spec
        {
            public string id, model, display, description;
            public WeaponSlot slot;
            public WeaponStats mods;
            public int capacity;
            public string[] hides;
        }

        static Spec S(string id, string folder, string display, WeaponSlot slot, string description,
            float dmg = 0, float rng = 0, float acc = 0, float rcl = 0, float hnd = 0, float mob = 0, int capacity = 0, params string[] hides)
        {
            return new Spec
            {
                id = id, model = folder == null ? null : $"{Kit}Attachments/{folder}/{id}.fbx", display = display, slot = slot,
                description = description, mods = new WeaponStats(dmg, rng, acc, rcl, hnd, mob), capacity = capacity, hides = hides,
            };
        }

        static readonly Spec[] RifleSpecs =
        {
            S("ATT_RedDot", "Optics", "Red Dot Sight", WeaponSlot.Optic, "Tube red dot on a lower-third riser. Fast target acquisition.", acc: 5, hnd: -2),
            S("ATT_Holo", "Optics", "Holographic Sight", WeaponSlot.Optic, "Wide window holographic sight with ring reticle.", acc: 6, hnd: -3),
            S("ATT_Scope2x", "Optics", "2x Prism Scope", WeaponSlot.Optic, "Compact fixed 2x prism optic.", rng: 5, acc: 8, hnd: -6, mob: -2),
            S("ATT_Scope4x", "Optics", "4x Tactical Scope", WeaponSlot.Optic, "Medium range riflescope on a pair of rings.", rng: 10, acc: 12, hnd: -10, mob: -4),
            S("ATT_Scope8x", "Optics", "8x Sniper Scope", WeaponSlot.Optic, "Long range scope with large objective and tall turrets.", rng: 18, acc: 18, hnd: -18, mob: -8),
            S("ATT_IronSights", "Optics", "Flip-Up Iron Sights", WeaponSlot.Optic, "Folding front and rear backup irons.", acc: 2),
            S("ATT_Suppressor_Rifle", "Muzzle", "Rifle Suppressor", WeaponSlot.Muzzle, "Full size suppressor. Quiet, but long and heavy.", rng: -5, rcl: 8, hnd: -8, mob: -4),
            S("ATT_MuzzleBrake", "Muzzle", "Muzzle Brake", WeaponSlot.Muzzle, "Side-ported brake that fights rearward recoil.", rcl: 12, hnd: -3),
            S("ATT_Compensator_Rifle", "Muzzle", "Compensator", WeaponSlot.Muzzle, "Top-ported compensator that keeps the muzzle down.", acc: 3, rcl: 8, hnd: -2),
            S("ATT_VerticalGrip", "Underbarrel", "Vertical Grip", WeaponSlot.Underbarrel, "Classic vertical foregrip.", rcl: 8, hnd: -4, mob: -2),
            S("ATT_AngledGrip", "Underbarrel", "Angled Grip", WeaponSlot.Underbarrel, "Low profile angled foregrip.", rcl: 4, hnd: 4, mob: -1),
            S("ATT_Bipod", "Underbarrel", "Folding Bipod", WeaponSlot.Underbarrel, "Folding bipod for supported fire.", acc: 4, rcl: 15, hnd: -12, mob: -6),
            S("ATT_Flashlight", "Rail", "Tactical Flashlight", WeaponSlot.SideRail, "High output weapon light.", hnd: -2),
            S("ATT_Laser", "Rail", "Laser Module", WeaponSlot.SideRail, "Visible + IR aiming laser.", acc: 4, hnd: -1),
            S("ATT_LightLaserCombo", "Rail", "Light/Laser Combo", WeaponSlot.SideRail, "Light and laser in a single housing.", acc: 4, hnd: -4, mob: -1),
            S("ATT_RifleMag_Extended", "Magazines", "40-Round Magazine", WeaponSlot.Magazine, "Extended polymer magazine.", hnd: -5, mob: -3, capacity: 40),
            S("ATT_RifleMag_Dual", "Magazines", "Dual Magazine", WeaponSlot.Magazine, "Two coupled 30-round magazines.", hnd: -3, mob: -1, capacity: 30),
            S("ATT_RifleMag_Drum", "Magazines", "Drum Magazine", WeaponSlot.Magazine, "High capacity twin drum.", hnd: -15, mob: -10, capacity: 60),
            S("ATT_Stock_Fixed", "Stocks", "Fixed Stock", WeaponSlot.Stock, "Full length fixed stock.", acc: 3, rcl: 6, hnd: -4, mob: -3, hides: new[] { "BufferTube", "CastleNut" }),
            S("ATT_Stock_Folding", "Stocks", "Folding Stock", WeaponSlot.Stock, "Light skeleton stock with a folding hinge.", rcl: -4, hnd: 6, mob: 4, hides: new[] { "BufferTube", "CastleNut" }),
            S("ATT_Stock_Precision", "Stocks", "Precision Stock", WeaponSlot.Stock, "Heavy stock with an adjustable cheek riser.", acc: 6, rcl: 10, hnd: -8, mob: -5),
            S("ATT_Grip_Ergo", "Grips", "Ergonomic Grip", WeaponSlot.Grip, "Finger-grooved grip with palm swell.", rcl: 3, hnd: 3),
            S("ATT_Grip_Vertical", "Grips", "Vertical Grip (Slim)", WeaponSlot.Grip, "Steep, slim pistol grip.", rcl: -1, hnd: 5),
        };

        static readonly Spec[] PistolSpecs =
        {
            S("ATT_MiniRedDot", "Optics", "Mini Red Dot", WeaponSlot.Optic, "Slide mounted mini reflex sight.", acc: 6, hnd: -2),
            S("ATT_Suppressor_Pistol", "Muzzle", "Pistol Suppressor", WeaponSlot.Muzzle, "Compact suppressor for the pistol.", rng: -4, rcl: 6, hnd: -10, mob: -3),
            S("ATT_Compensator_Pistol", "Muzzle", "Pistol Compensator", WeaponSlot.Muzzle, "Ported compensator that keeps the muzzle flat.", rcl: 10, hnd: -3),
            S("ATT_PistolLight", "Rail", "Pistol Light", WeaponSlot.Underbarrel, "Compact weapon light.", hnd: -3),
            S("ATT_PistolLaser", "Rail", "Pistol Laser", WeaponSlot.Underbarrel, "Compact red laser.", acc: 5, hnd: -1),
            S("ATT_PistolMag_Extended", "Magazines", "Extended Magazine", WeaponSlot.Magazine, "Extended magazine with grip sleeve.", hnd: -5, mob: -2, capacity: 22),
        };

        // Optic aiming: zoom, eye relief (m) from the Sight_Point, and whether the full-screen scope view is used.
        // The last value scales the on-screen kick while aimed through that optic: the zoomed view would
        // otherwise magnify the same angular kick 4-8x.
        static readonly Dictionary<string, (float mag, float relief, bool overlay, ScopeReticle reticle, float recoil)> Aim =
            new Dictionary<string, (float, float, bool, ScopeReticle, float)>
            {
                { "ATT_RedDot", (1.3f, 0.20f, false, ScopeReticle.Duplex, 0.9f) },
                { "ATT_Holo", (1.3f, 0.20f, false, ScopeReticle.Duplex, 0.9f) },
                { "ATT_Scope2x", (2f, 0.075f, false, ScopeReticle.Duplex, 0.75f) },
                { "ATT_Scope4x", (4f, 0.09f, true, ScopeReticle.Duplex, 0.55f) },
                { "ATT_Scope8x", (8f, 0.09f, true, ScopeReticle.MilDot, 0.4f) },
                { "ATT_IronSights", (1.15f, 0.12f, false, ScopeReticle.Duplex, 1f) },
                { "ATT_MiniRedDot", (1.2f, 0.26f, false, ScopeReticle.Duplex, 0.9f) },
            };

        // Vertical / horizontal recoil multipliers per attachment.
        static readonly Dictionary<string, (float v, float h)> Recoil = new Dictionary<string, (float, float)>
        {
            { "ATT_Suppressor_Rifle", (0.85f, 0.9f) },
            { "ATT_MuzzleBrake", (0.9f, 0.6f) },
            { "ATT_Compensator_Rifle", (0.7f, 0.95f) },
            { "ATT_Suppressor_Pistol", (0.85f, 0.9f) },
            { "ATT_Compensator_Pistol", (0.65f, 0.95f) },
            { "ATT_VerticalGrip", (0.82f, 0.95f) },
            { "ATT_AngledGrip", (0.95f, 0.78f) },
            { "ATT_Bipod", (0.8f, 0.8f) },
            { "ATT_Stock_Fixed", (0.88f, 0.9f) },
            { "ATT_Stock_Folding", (1.12f, 1.1f) },
            { "ATT_Stock_Precision", (0.82f, 0.85f) },
            { "ATT_Grip_Ergo", (0.95f, 0.95f) },
            { "ATT_Grip_Vertical", (1f, 0.92f) },
            { "ATT_RifleMag_Drum", (0.95f, 1f) },
        };

        static string EquipSound(WeaponSlot slot)
        {
            switch (slot)
            {
                case WeaponSlot.Optic: return "Att_Optic";
                case WeaponSlot.Muzzle: return "Att_Muzzle";
                case WeaponSlot.Magazine: return "MagIn";
                case WeaponSlot.Stock: return "Att_Stock";
                case WeaponSlot.Grip: return "Att_Grip";
                default: return "Att_Rail";   // underbarrel + side rail
            }
        }

        static AudioClip LoadClip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Kit}Audio/{name}.wav");

        static AudioClip[] LoadClips(string prefix)
        {
            var list = new List<AudioClip>();
            for (int i = 1; i <= 9; i++)
            {
                var c = LoadClip(prefix + i);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        static readonly WeaponFinish[] Finishes =
        {
            new WeaponFinish { name = "Coyote", color = new Color(0.56f, 0.46f, 0.33f) },
            new WeaponFinish { name = "Black", color = new Color(0.13f, 0.13f, 0.14f) },
            new WeaponFinish { name = "Wolf Gray", color = new Color(0.43f, 0.44f, 0.45f) },
            new WeaponFinish { name = "OD Green", color = new Color(0.33f, 0.36f, 0.24f) },
        };

        [MenuItem(Menu + "Advanced/Rebuild Kit Assets", priority = 100)]
        static void RebuildKitAssetsMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild Kit Assets",
                    "Regenerates all weapon / attachment definitions and prefabs from the source models.\n\n" +
                    "Manual changes to those assets will be overwritten by the values in LPWKKitBuilder.cs.", "Rebuild", "Cancel"))
                BuildAll();
        }

        [MenuItem(Menu + "Advanced/Rebuild Demo Scenes", priority = 101)]
        static void RebuildDemoScenesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateGunsmithScene();
            CreateRangeScene();
        }

        /// <summary>
        /// Generates the complete shipped content (assets + both demo scenes) without any dialog.
        /// Batch mode entry point:
        /// <c>Unity -batchmode -quit -projectPath &lt;path&gt; -executeMethod turdevstudios.LowPolyWeaponKit.Editor.LPWKKitBuilder.BuildPackageContent</c>
        /// </summary>
        public static void BuildPackageContent()
        {
            BuildAll();
            CreateGunsmithScene();
            CreateRangeScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[LPWK] Package content generated.");
        }

        /// <summary>Generates / updates all definitions, prefabs and the weapon library.</summary>
        public static void BuildAll()
        {
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var f in new[] { "Data/Attachments", "Data/Weapons", "Prefabs/Attachments", "Prefabs/Weapons", "Demo" })
                    Directory.CreateDirectory(Kit + f);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();

            var rifle = BuildWeapon("Rifle", "Assault Rifle", "Modular AR-pattern rifle with a free-float M-LOK handguard.",
                new WeaponStats(50, 65, 60, 50, 55, 60), 30, RifleSpecs, new[] { "LPWK_Rifle_Tan", "LPWK_Att_Tan" },
                new[]
                {
                    Slot(WeaponSlot.Optic, "Socket_Optic", "Iron Sights", "IronSights_Default"),
                    Slot(WeaponSlot.Muzzle, "Socket_Muzzle", "Flash Hider", "Muzzle"),
                    Slot(WeaponSlot.Underbarrel, "Socket_Underbarrel", "None"),
                    Slot(WeaponSlot.SideRail, "Socket_SideRail", "None"),
                    Slot(WeaponSlot.Magazine, "Magazine", "30-Round Magazine", "Magazine"),
                    Slot(WeaponSlot.Stock, "Socket_Stock", "Collapsible Stock", "Stock", "ButtPad", "StockLever", "SlingLoop"),
                    Slot(WeaponSlot.Grip, "Socket_Grip", "Standard Grip", "Grip"),
                });
            var pistol = BuildWeapon("Pistol", "Pistol", "Polymer frame 9mm pistol with an accessory rail and optic cut.",
                new WeaponStats(35, 30, 55, 60, 85, 90), 15, PistolSpecs, new[] { "LPWK_Pistol_Frame_Tan", "LPWK_Att_Tan" },
                new[]
                {
                    Slot(WeaponSlot.Optic, "Socket_Optic", "Iron Sights"),
                    Slot(WeaponSlot.Muzzle, "Socket_Muzzle", "None"),
                    Slot(WeaponSlot.Underbarrel, "Socket_Rail", "None"),
                    Slot(WeaponSlot.Magazine, "Magazine", "15-Round Magazine", "Magazine"),
                });

            var library = LoadOrCreate<WeaponLibrary>(Kit + "Data/WeaponLibrary.asset");
            var akimbo = BuildAkimbo();
            library.weapons = new List<WeaponDefinition> { rifle, pistol };
            if (akimbo != null) library.weapons.Add(akimbo);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[LPWK] Kit assets built.");
            Selection.activeObject = library;
        }

        static WeaponSlotDefinition Slot(WeaponSlot slot, string socket, string label, params string[] parts) =>
            new WeaponSlotDefinition { slot = slot, socketName = socket, defaultLabel = label, defaultParts = parts };

        static WeaponDefinition BuildWeapon(string key, string display, string description, WeaponStats stats, int capacity,
            Spec[] specs, string[] finishMaterials, WeaponSlotDefinition[] slots)
        {
            var def = LoadOrCreate<WeaponDefinition>($"{Kit}Data/Weapons/WPN_{key}.asset");
            def.id = key.ToLowerInvariant();
            def.displayName = display;
            def.description = description;
            def.icon = LoadSprite($"{Kit}UI/Icons/WPN_{key}.png");
            def.baseStats = stats;
            def.magazineCapacity = capacity;
            bool rifle = key == "Rifle";
            def.ironMagnification = rifle ? 1.15f : 1.1f;
            def.ironEyeRelief = rifle ? 0.12f : 0.26f;
            def.aimTime = rifle ? 0.22f : 0.16f;

            // Recoil: the rifle climbs slowly in full auto, the pistol snaps hard per shot.
            def.verticalKick = rifle ? 1.1f : 2.1f;
            def.horizontalKick = rifle ? 0.45f : 0.55f;
            def.climbPerShot = rifle ? 0.06f : 0f;
            def.recoilRecovery = rifle ? 10f : 8f;
            def.aimRecoilMultiplier = 0.8f;
            def.shakeStrength = rifle ? 0.5f : 0.75f;

            // Audio (generated clips in Audio/). Timings match the reload clips authored at 30 fps.
            def.fireSounds = LoadClips($"{key}_Shot_0");
            def.suppressedFireSounds = LoadClips($"{key}_Shot_Suppressed_0");
            def.dryFireSound = LoadClip("DryFire");
            def.magOutSound = LoadClip("MagOut");
            def.magInSound = LoadClip("MagIn");
            def.boltReleaseSound = LoadClip("BoltRelease");
            def.attachmentRemoveSound = LoadClip("Att_Remove");
            def.magOutTime = rifle ? 0.43f : 0.33f;
            def.magInTime = rifle ? 1.40f : 1.33f;
            def.boltReleaseTime = rifle ? 1.73f : 1.66f;
            def.fireVolume = rifle ? 0.9f : 0.8f;
            def.suppressedVolume = rifle ? 0.40f : 0.32f;
            def.finishMaterials = finishMaterials;
            def.finishes = new List<WeaponFinish>(Finishes);
            def.gunsmithPrefab = MakePrefab($"{Kit}Weapons/{key}/{key}.fbx", $"{Kit}Prefabs/Weapons/{key}.prefab", false);
            def.slots = new List<WeaponSlotDefinition>(slots);
            foreach (var spec in specs)
            {
                var att = BuildAttachment(spec);
                def.GetSlot(spec.slot)?.attachments.Add(att);
            }
            def.fpsPrefab = MakeFpsPrefab(key, def);
            EditorUtility.SetDirty(def);
            return def;
        }

        static AttachmentDefinition BuildAttachment(Spec spec)
        {
            var att = LoadOrCreate<AttachmentDefinition>($"{Kit}Data/Attachments/{spec.id}.asset");
            att.id = spec.id;
            att.displayName = spec.display;
            att.description = spec.description;
            att.slot = spec.slot;
            att.statModifiers = spec.mods;
            att.magazineCapacity = spec.capacity;
            att.hiddenParts = spec.hides ?? new string[0];
            att.suppressor = spec.id.Contains("Suppressor");
            if (Aim.TryGetValue(spec.id, out var aim))
            {
                att.magnification = aim.mag;
                att.eyeRelief = aim.relief;
                att.scopeOverlay = aim.overlay;
                att.overlayReticle = aim.reticle;
                att.aimRecoilScale = aim.recoil;
            }
            att.equipSound = LoadClip(EquipSound(spec.slot));
            if (!Recoil.TryGetValue(spec.id, out var rec)) rec = (1f, 1f);
            att.verticalRecoil = rec.v;
            att.horizontalRecoil = rec.h;
            att.icon = LoadSprite($"{Kit}UI/Icons/{spec.id}.png");
            att.prefab = spec.model != null ? MakePrefab(spec.model, $"{Kit}Prefabs/Attachments/{spec.id}.prefab", true) : null;
            EditorUtility.SetDirty(att);
            return att;
        }

        // Prefab root is an identity transform; the model sits under it. Weapons keep the FBX axis conversion
        // on the model. Attachments are authored in their socket's space, so their model is reset to identity:
        // mounted at a socket they line up exactly with the weapon.
        static GameObject MakePrefab(string modelPath, string prefabPath, bool socketSpace)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) { Debug.LogWarning($"[LPWK] Missing model {modelPath}"); return null; }
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            if (socketSpace)
            {
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Regenerates only the gunsmith weapon and attachment prefabs (GUIDs and references are kept).</summary>
        public static void RebuildModelPrefabs()
        {
            foreach (var key in new[] { "Rifle", "Pistol" })
                MakePrefab($"{Kit}Weapons/{key}/{key}.fbx", $"{Kit}Prefabs/Weapons/{key}.prefab", false);
            foreach (var spec in RifleSpecs) if (spec.model != null) MakePrefab(spec.model, $"{Kit}Prefabs/Attachments/{spec.id}.prefab", true);
            foreach (var spec in PistolSpecs) if (spec.model != null) MakePrefab(spec.model, $"{Kit}Prefabs/Attachments/{spec.id}.prefab", true);
            AssetDatabase.SaveAssets();
            Debug.Log("[LPWK] Model prefabs rebuilt.");
        }

        // Dual pistols: first-person only, no attachments, no aiming. Fires the two guns alternately.
        static WeaponDefinition BuildAkimbo()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}Weapons/Akimbo/FPS_Akimbo.fbx") == null) return null;
            var def = LoadOrCreate<WeaponDefinition>($"{Kit}Data/Weapons/WPN_Akimbo.asset");
            def.id = "akimbo";
            def.displayName = "Dual Pistols";
            def.description = "A pistol in each hand. Fast alternating fire, no attachments.";
            def.icon = LoadSprite($"{Kit}UI/Icons/WPN_Pistol.png");
            def.customizable = false;
            def.allowAim = true;
            def.aimMode = AimMode.Zoom;          // RMB: light zoom, tighter grouping, guns canted further
            def.zoomMagnification = 1.3f;
            def.zoomTilt = 22f;
            def.aimSpreadMultiplier = 0.45f;
            def.aimTime = 0.16f;
            def.reloadSoundCount = 2;
            def.baseStats = new WeaponStats(35, 25, 35, 40, 80, 85);
            def.magazineCapacity = 30;   // 15 per gun; even, so the last shot is always the left gun
            def.slots = new List<WeaponSlotDefinition>();
            def.finishMaterials = new string[0];
            def.finishes = new List<WeaponFinish>();
            def.gunsmithPrefab = null;
            def.verticalKick = 1.5f;
            def.horizontalKick = 0.7f;
            def.climbPerShot = 0.03f;
            def.recoilRecovery = 9f;
            def.shakeStrength = 0.65f;
            def.fireSounds = LoadClips("Pistol_Shot_0");
            def.suppressedFireSounds = new AudioClip[0];
            def.dryFireSound = LoadClip("DryFire");
            def.magOutSound = LoadClip("MagOut");
            def.magInSound = LoadClip("MagIn");
            def.boltReleaseSound = LoadClip("BoltRelease");
            def.magOutTime = 0.33f; def.magInTime = 0.95f; def.boltReleaseTime = 1.28f;   // Akimbo.blend reload timings
            def.fireVolume = 0.8f;
            def.fpsPrefab = MakeFpsPrefab("Akimbo", def);
            EditorUtility.SetDirty(def);
            return def;
        }

        static GameObject MakeFpsPrefab(string key, WeaponDefinition def)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}Weapons/{key}/FPS_{key}.fbx");
            if (model == null) return null;
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{Kit}Weapons/{key}/FPS_{key}.controller");
            if (controller == null) controller = LPWKWeaponSetup.BuildController(key);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = $"FPS_{key}";
            if (!instance.TryGetComponent<Animator>(out var animator)) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var customizer = instance.AddComponent<WeaponCustomizer>();
            var so = new SerializedObject(customizer);
            so.FindProperty("weapon").objectReferenceValue = def;
            so.ApplyModifiedPropertiesWithoutUndo();
            var driver = instance.AddComponent<FPSWeaponController>();
            driver.magazineSize = def.magazineCapacity;
            driver.fullAuto = key == "Rifle";
            driver.fireInterval = key == "Rifle" ? 0.09f : key == "Akimbo" ? 0.11f : 0.15f;
            driver.alternateFire = key == "Akimbo";
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"{Kit}Prefabs/Weapons/FPS_{key}.prefab");
            Object.DestroyImmediate(instance);
            return prefab;
        }

        static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ------------------------------------------------------------------ demo scene

        /// <summary>Creates Demo/Gunsmith.unity (overwrites it).</summary>
        public static void CreateGunsmithScene()
        {
            var library = AssetDatabase.LoadAssetAtPath<WeaponLibrary>(Kit + "Data/WeaponLibrary.asset");
            if (library == null) { BuildAll(); library = AssetDatabase.LoadAssetAtPath<WeaponLibrary>(Kit + "Data/WeaponLibrary.asset"); }
            if (!EnsureTmp()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.45f, 0.5f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.23f, 0.25f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.09f);

            var camGo = new GameObject("Gunsmith Camera", typeof(Camera), typeof(AudioListener), typeof(GunsmithOrbitCamera));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.075f, 0.082f, 0.094f);
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.01f;
            cam.transform.position = new Vector3(0.8f, 0.3f, -1.2f);

            AddLight("Key Light", new Vector3(40, -35, 0), 1.25f, new Color(1f, 0.96f, 0.9f), true);
            AddLight("Fill Light", new Vector3(15, 140, 0), 0.45f, new Color(0.75f, 0.82f, 1f), false);
            AddLight("Rim Light", new Vector3(-20, 175, 0), 0.8f, new Color(1f, 0.85f, 0.65f), false);

            var stage = new GameObject("Gunsmith Stage").transform;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "Turntable";
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetPositionAndRotation(new Vector3(0, -0.16f, 0), Quaternion.identity);
            floor.transform.localScale = new Vector3(1.4f, 0.01f, 1.4f);
            floor.GetComponent<Renderer>().sharedMaterial = Mat("LPWK_Turntable", new Color(0.11f, 0.12f, 0.135f));

            var ui = new GameObject("Gunsmith").AddComponent<GunsmithUI>();
            ui.library = library;
            ui.stage = stage;
            ui.orbitCamera = camGo.GetComponent<GunsmithOrbitCamera>();
            ui.equipSound = LoadClip("UI_Equip");
            ui.hoverSound = LoadClip("UI_Hover");

            EditorSceneManager.SaveScene(scene, Kit + "Demo/Gunsmith.unity");
            AddScenesToBuild();
            Debug.Log("[LPWK] Gunsmith demo scene created. Press Play.");
        }

        /// <summary>Creates Demo/FPS_Range.unity (overwrites it).</summary>
        public static void CreateRangeScene()
        {
            var library = AssetDatabase.LoadAssetAtPath<WeaponLibrary>(Kit + "Data/WeaponLibrary.asset");
            if (library == null) { BuildAll(); library = AssetDatabase.LoadAssetAtPath<WeaponLibrary>(Kit + "Data/WeaponLibrary.asset"); }
            if (!EnsureTmp()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.38f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.15f, 0.13f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.62f, 0.68f, 0.75f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 40f; RenderSettings.fogEndDistance = 160f;
            AddLight("Sun", new Vector3(48, -30, 0), 1.2f, new Color(1f, 0.95f, 0.86f), true);

            var ground = Mat("LPWK_Range_Ground", new Color(0.36f, 0.35f, 0.31f));
            var concrete = Mat("LPWK_Range_Concrete", new Color(0.55f, 0.55f, 0.53f));
            var wood = Mat("LPWK_Range_Wood", new Color(0.45f, 0.33f, 0.22f));
            var steel = Mat("LPWK_Range_Steel", new Color(0.82f, 0.82f, 0.8f));
            var dark = Mat("LPWK_Range_Dark", new Color(0.15f, 0.15f, 0.16f));

            var env = new GameObject("Range").transform;
            Block("Ground", env, new Vector3(0, -0.5f, 40), new Vector3(60, 1, 120), ground);
            Block("Berm Back", env, new Vector3(0, 3, 62), new Vector3(40, 6, 4), ground);
            Block("Wall Left", env, new Vector3(-12, 1.5f, 30), new Vector3(1, 3, 64), concrete);
            Block("Wall Right", env, new Vector3(12, 1.5f, 30), new Vector3(1, 3, 64), concrete);
            Block("Bench", env, new Vector3(0, 0.45f, 1.6f), new Vector3(5, 0.9f, 0.8f), wood);
            Block("Roof", env, new Vector3(0, 3.2f, 0.5f), new Vector3(24, 0.2f, 5), dark);
            for (int i = -2; i <= 2; i++)
                Block("Lane Divider", env, new Vector3(i * 4.5f, 0.05f, 30), new Vector3(0.12f, 0.1f, 56), concrete);

            var targets = new GameObject("Targets").transform;
            float[] distances = { 8, 15, 25, 40, 55 };
            for (int lane = -2; lane <= 2; lane++)
            {
                float z = distances[lane + 2];
                Target(targets, new Vector3(lane * 4.5f - 1.2f, 0, z), steel, dark);
                Target(targets, new Vector3(lane * 4.5f + 1.2f, 0, z + 1.5f), steel, dark);
            }
            for (int i = 0; i < 6; i++)
            {
                var crate = Block("Crate", env, new Vector3(-7 + (i % 3) * 0.7f, 0.3f + (i / 3) * 0.6f, 6 + (i % 2) * 0.2f), new Vector3(0.6f, 0.6f, 0.6f), wood);
                crate.AddComponent<Rigidbody>().mass = 8f;
            }

            var player = new GameObject("Player");
            player.transform.position = new Vector3(0, 0.05f, 0);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
            var fps = player.AddComponent<FPSPlayer>();
            var camGo = new GameObject("Player Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 60f; cam.nearClipPlane = 0.01f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor;
            fps.playerCamera = cam;
            var manager = player.AddComponent<WeaponManager>();
            manager.library = library; manager.player = fps; manager.weaponHolder = camGo.transform;

            var hud = new GameObject("Field HUD").AddComponent<FieldHUD>();
            hud.weapons = manager; hud.player = fps;
            hud.uiTickSound = LoadClip("UI_Hover");

            EditorSceneManager.SaveScene(scene, Kit + "Demo/FPS_Range.unity");
            AddScenesToBuild();
            Debug.Log("[LPWK] FPS range demo scene created. Press Play.");
        }

        static bool EnsureTmp()
        {
            if (TMPro.TMP_Settings.instance != null) return true;
            Debug.LogError("[LPWK] TextMeshPro Essential Resources are missing (Window > TextMeshPro > Import TMP Essential Resources).");
            return false;
        }

        static GameObject Block(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static void Target(Transform parent, Vector3 pos, Material plateMat, Material standMat)
        {
            var root = new GameObject("Steel Target").transform;
            root.SetParent(parent, false);
            root.localPosition = pos;
            Block("Post", root, new Vector3(0, 0.45f, 0.05f), new Vector3(0.08f, 0.9f, 0.08f), standMat);
            Block("Base", root, new Vector3(0, 0.05f, 0.05f), new Vector3(0.6f, 0.1f, 0.4f), standMat);
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(0, 0.9f, 0);
            Block("Plate", pivot, new Vector3(0, 0.38f, 0), new Vector3(0.5f, 0.7f, 0.03f), plateMat);
            var t = root.gameObject.AddComponent<DemoTarget>();
            t.plate = pivot;
        }

        static Material Mat(string name, Color color)
        {
            var path = $"{Kit}Demo/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(GetLitShader()) { name = name }; AssetDatabase.CreateAsset(m, path); }
            SetColor(m, color);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void AddScenesToBuild()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var path in new[] { Kit + "Demo/Gunsmith.unity", Kit + "Demo/FPS_Range.unity" })
            {
                if (!File.Exists(path) || scenes.Exists(s => s.path == path)) continue;
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void AddLight(string name, Vector3 euler, float intensity, Color color, bool shadows)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Directional;
            l.transform.rotation = Quaternion.Euler(euler);
            l.intensity = intensity;
            l.color = color;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        static Shader GetLitShader()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null && pipeline.defaultShader != null) return pipeline.defaultShader;
            return Shader.Find("Standard");
        }

        static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.25f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
        }
    }
}
