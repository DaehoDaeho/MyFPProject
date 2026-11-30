using System;
using System.Collections.Generic;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>A slot a weapon exposes: where attachments mount and which ones fit.</summary>
    [Serializable]
    public class WeaponSlotDefinition
    {
        public WeaponSlot slot;

        [Tooltip("Name of the transform attachments are parented to.")]
        public string socketName;

        [Tooltip("Label shown for the slot when nothing is equipped.")]
        public string defaultLabel = "None";

        [Tooltip("Parts of the base weapon (by GameObject name) hidden when an attachment occupies this slot.")]
        public string[] defaultParts = new string[0];

        [Tooltip("Attachments that fit this slot, in menu order.")]
        public List<AttachmentDefinition> attachments = new List<AttachmentDefinition>();
    }

    /// <summary>How right mouse aims a weapon.</summary>
    public enum AimMode
    {
        /// <summary>Weapon is raised to the eye and its sight aligned with the screen center.</summary>
        Sights,
        /// <summary>Weapon stays at the hip and the camera zooms slightly (dual pistols).</summary>
        Zoom,
    }

    /// <summary>A named color tint applied to the weapon's <see cref="WeaponDefinition.finishMaterials"/>.</summary>
    [Serializable]
    public class WeaponFinish
    {
        public string name;
        public Color color = Color.white;
    }

    /// <summary>
    /// Everything the kit knows about one weapon: models, stats, aiming, recoil, audio, attachment slots and finishes.
    /// Create via Assets &gt; Create &gt; turdevstudios &gt; Low Poly Weapon Kit &gt; Weapon and add it to a <see cref="WeaponLibrary"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "turdevstudios/Low Poly Weapon Kit/Weapon", fileName = "WPN_New")]
    public class WeaponDefinition : ScriptableObject
    {
        [Tooltip("Unique id used in saved loadouts.")]
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;

        [Tooltip("Model shown in the gunsmith.")]
        public GameObject gunsmithPrefab;
        [Tooltip("First-person arms + weapon model.")]
        public GameObject fpsPrefab;

        public WeaponStats baseStats;
        public int magazineCapacity = 30;

        [Tooltip("Shown in the gunsmith and the field modification menu.")]
        public bool customizable = true;
        [Tooltip("Right mouse aims (see Aim Mode).")]
        public bool allowAim = true;
        [Tooltip("Sights: weapon is brought to the eye and aligned. Zoom: hip-fire stance with a light zoom (dual pistols).")]
        public AimMode aimMode = AimMode.Sights;
        [Tooltip("Zoom mode only: camera zoom while aiming.")]
        public float zoomMagnification = 1.3f;
        [Tooltip("Zoom mode only: extra sideways cant of dual-wielded guns while aiming, degrees.")]
        public float zoomTilt = 20f;
        [Tooltip("Bullet spread multiplier at full aim.")]
        [Range(0.05f, 1f)] public float aimSpreadMultiplier = 0.12f;

        [Header("Aiming (iron sights)")]
        public float ironMagnification = 1.15f;
        public float ironEyeRelief = 0.15f;
        [Tooltip("Seconds to go from hip to fully aimed.")]
        public float aimTime = 0.2f;

        [Header("Recoil")]
        [Tooltip("Camera kick per shot, degrees.")]
        public float verticalKick = 1.2f;
        public float horizontalKick = 0.4f;
        [Tooltip("Extra climb per consecutive shot (full auto), as a fraction of the vertical kick.")]
        public float climbPerShot = 0.05f;
        [Tooltip("How fast the view returns, degrees per second.")]
        public float recoilRecovery = 9f;
        [Tooltip("Kick multiplier while aiming (before the optic's own scale).")]
        public float aimRecoilMultiplier = 0.8f;
        [Tooltip("Visual camera shake per shot (does not move the aim).")]
        public float shakeStrength = 0.6f;

        [Header("Audio")]
        public AudioClip[] fireSounds = new AudioClip[0];
        public AudioClip[] suppressedFireSounds = new AudioClip[0];
        public AudioClip dryFireSound, magOutSound, magInSound, boltReleaseSound;
        [Tooltip("Played by the gunsmith / field menu when a slot is cleared.")]
        public AudioClip attachmentRemoveSound;
        [Tooltip("Seconds into the reload clips when the magazine leaves / seats / the action closes.")]
        public float magOutTime = 0.35f, magInTime = 1.3f, boltReleaseTime = 1.65f;
        [Tooltip("Reload sounds play this many times, slightly staggered (2 for dual pistols).")]
        [Range(1, 2)] public int reloadSoundCount = 1;
        [Range(0f, 1f)] public float fireVolume = 0.9f;
        [Range(0f, 1f)] public float suppressedVolume = 0.55f;

        public List<WeaponSlotDefinition> slots = new List<WeaponSlotDefinition>();

        [Header("Finish")]
        [Tooltip("Material names that take the finish color (on the weapon and its attachments).")]
        public string[] finishMaterials = new string[0];
        public List<WeaponFinish> finishes = new List<WeaponFinish>();

        /// <summary>The weapon's definition of <paramref name="slot"/>, or null if it has no such slot.</summary>
        public WeaponSlotDefinition GetSlot(WeaponSlot slot)
        {
            foreach (var s in slots)
                if (s.slot == slot) return s;
            return null;
        }

        /// <summary>True if the attachment is listed in this weapon's matching slot.</summary>
        public bool Accepts(AttachmentDefinition attachment)
        {
            var s = attachment != null ? GetSlot(attachment.slot) : null;
            return s != null && s.attachments.Contains(attachment);
        }
    }
}
