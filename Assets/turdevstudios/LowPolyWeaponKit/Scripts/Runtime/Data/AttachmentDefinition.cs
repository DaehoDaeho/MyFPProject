using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>Reticle drawn by <see cref="ScopeOverlay"/> for full-screen scopes.</summary>
    public enum ScopeReticle
    {
        Duplex,
        MilDot,
    }

    /// <summary>
    /// One attachment option for a <see cref="WeaponSlot"/>: its prefab, UI data, stat changes and,
    /// for optics, the aiming setup. Optic prefabs need a child named "Sight_Point" on the line of sight.
    /// List the asset in a <see cref="WeaponSlotDefinition.attachments"/> to make it available on a weapon.
    /// </summary>
    [CreateAssetMenu(menuName = "turdevstudios/Low Poly Weapon Kit/Attachment", fileName = "ATT_New")]
    public class AttachmentDefinition : ScriptableObject
    {
        [Tooltip("Unique id used in saved loadouts.")]
        public string id;
        public string displayName;
        [TextArea] public string description;
        [Tooltip("Slot this attachment mounts to.")]
        public WeaponSlot slot;
        public Sprite icon;
        [Tooltip("Played by the gunsmith / field menu when this attachment is mounted.")]
        public AudioClip equipSound;

        [Tooltip("Spawned under the slot's socket. Leave empty for a removal option (the slot is emptied and its default parts stay hidden).")]
        public GameObject prefab;

        [Tooltip("Added to the weapon's base stats while equipped.")]
        public WeaponStats statModifiers;

        [Tooltip("Magazine capacity while equipped. 0 keeps the weapon's own capacity.")]
        public int magazineCapacity;

        [Header("Aiming (optics only)")]
        [Tooltip("Camera zoom while aiming down this sight.")]
        public float magnification = 1f;
        [Tooltip("Distance from the eye to the sight's Sight_Point while aiming, in meters.")]
        public float eyeRelief = 0.15f;
        [Tooltip("Full-screen scope view at full aim (high magnification scopes). The weapon is hidden meanwhile.")]
        public bool scopeOverlay;
        public ScopeReticle overlayReticle = ScopeReticle.Duplex;

        [Tooltip("On-screen recoil scale while aiming through this optic (magnified optics keep the kick readable).")]
        public float aimRecoilScale = 1f;

        [Header("Recoil")]
        [Tooltip("Multiplies the weapon's vertical kick while equipped.")]
        public float verticalRecoil = 1f;
        [Tooltip("Multiplies the weapon's horizontal kick while equipped.")]
        public float horizontalRecoil = 1f;

        [Tooltip("Suppressors hide the muzzle flash and switch to the suppressed fire sounds.")]
        public bool suppressor;

        [Tooltip("Extra weapon parts hidden while equipped, by GameObject name (the slot's default parts are always hidden).")]
        public string[] hiddenParts = new string[0];

        /// <summary>True for "remove" options (no prefab): equipping one empties the slot and keeps the default parts hidden.</summary>
        public bool IsRemoval => prefab == null;
    }
}
