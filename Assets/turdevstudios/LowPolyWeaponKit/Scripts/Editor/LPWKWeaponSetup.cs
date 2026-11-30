using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit.Editor
{
    /// <summary>
    /// Builds the Animator Controller of a first-person weapon from the clips split out of its FBX
    /// (see <see cref="LPWKModelImporter"/>). States: Idle (default), Fire, Fire_Alt (dual wield only), Fire_Last
    /// (holds the locked-back slide), Reload, Reload_Empty, Inspect, Draw and Holster (holds until Draw).
    /// The shipped controllers were generated with this; the menu items are only needed after editing clips.
    /// </summary>
    public static class LPWKWeaponSetup
    {
        const string WeaponsFolder = "Assets/turdevstudios/LowPolyWeaponKit/Weapons/";
        const string Menu = "Tools/turdevstudios/Low Poly Weapon Kit/Advanced/";

        static readonly string[] ClipNames = { "Idle", "Fire", "Fire_Last", "Reload", "Reload_Empty", "Draw", "Holster", "Inspect" };

        [MenuItem(Menu + "Rebuild Animator/Rifle", priority = 120)]
        static void BuildRifle() => BuildController("Rifle");

        [MenuItem(Menu + "Rebuild Animator/Pistol", priority = 121)]
        static void BuildPistol() => BuildController("Pistol");

        [MenuItem(Menu + "Rebuild Animator/Dual Pistols", priority = 122)]
        static void BuildAkimbo() => BuildController("Akimbo");

        static string ModelPath(string weapon) => $"{WeaponsFolder}{weapon}/FPS_{weapon}.fbx";
        static string ControllerPath(string weapon) => $"{WeaponsFolder}{weapon}/FPS_{weapon}.controller";

        /// <summary>Creates (or replaces) Weapons/&lt;weapon&gt;/FPS_&lt;weapon&gt;.controller.</summary>
        /// <param name="weapon">Folder / model key: "Rifle", "Pistol" or "Akimbo".</param>
        public static AnimatorController BuildController(string weapon)
        {
            var clips = LoadClips(weapon);
            if (clips == null) return null;

            AssetDatabase.DeleteAsset(ControllerPath(weapon));
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath(weapon));
            foreach (var p in new[] { "Fire", "FireAlt", "FireLast", "Reload", "ReloadEmpty", "Inspect", "Holster", "Draw" })
                controller.AddParameter(p, AnimatorControllerParameterType.Trigger);

            var sm = controller.layers[0].stateMachine;
            var idle = sm.AddState("Idle"); idle.motion = clips["Idle"];
            sm.defaultState = idle;

            AddAction(sm, idle, clips["Fire"], "Fire", 0.02f);
            if (clips.TryGetValue("Fire_Alt", out var fireAlt)) AddAction(sm, idle, fireAlt, "FireAlt", 0.02f);
            AddAction(sm, idle, clips["Reload"], "Reload", 0.1f);
            AddAction(sm, idle, clips["Reload_Empty"], "ReloadEmpty", 0.1f);
            AddAction(sm, idle, clips["Inspect"], "Inspect", 0.15f);
            AddAction(sm, idle, clips["Draw"], "Draw", 0f);

            // Last shot leaves the slide/bolt locked: stay on the last frame until a reload.
            var fireLast = sm.AddState("Fire_Last"); fireLast.motion = clips["Fire_Last"];
            var t = sm.AddAnyStateTransition(fireLast);
            t.AddCondition(AnimatorConditionMode.If, 0, "FireLast"); t.duration = 0.02f; t.canTransitionToSelf = false;

            // Holster ends hidden; only Draw brings the weapon back.
            var holster = sm.AddState("Holster"); holster.motion = clips["Holster"];
            t = sm.AddAnyStateTransition(holster);
            t.AddCondition(AnimatorConditionMode.If, 0, "Holster"); t.duration = 0.05f; t.canTransitionToSelf = false;

            AssetDatabase.SaveAssets();
            return controller;
        }

        static void AddAction(AnimatorStateMachine sm, AnimatorState idle, AnimationClip clip, string trigger, float blend)
        {
            var state = sm.AddState(clip.name); state.motion = clip;
            var t = sm.AddAnyStateTransition(state);
            t.AddCondition(AnimatorConditionMode.If, 0, trigger);
            t.duration = blend;
            t.canTransitionToSelf = trigger == "Fire" || trigger == "FireAlt";
            var back = state.AddTransition(idle);
            back.hasExitTime = true; back.exitTime = 1f; back.duration = 0.05f;
        }

        static Dictionary<string, AnimationClip> LoadClips(string weapon)
        {
            var result = new Dictionary<string, AnimationClip>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(ModelPath(weapon)))
                if (a is AnimationClip c && !c.name.StartsWith("__preview__")) result[c.name] = c;
            foreach (var n in ClipNames)
            {
                if (!result.ContainsKey(n))
                {
                    Debug.LogError($"[LPWK] Clip '{n}' not found in {ModelPath(weapon)}. Reimport the FBX and try again.");
                    return null;
                }
            }
            return result;
        }
    }
}
