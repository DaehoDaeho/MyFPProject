using System;
using System.Collections.Generic;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Equips attachments on a weapon instance (gunsmith model or FPS model), hides the parts they replace,
    /// applies the finish color and combines stats. Works on any hierarchy whose socket names match the definition.
    /// Attachments spawn under their slot's socket with an identity local transform.
    /// </summary>
    /// <example>
    /// <code>
    /// customizer.Equip(redDotSight);                 // swap the optic
    /// customizer.Unequip(WeaponSlot.Muzzle);         // back to the bare muzzle
    /// customizer.SaveLoadout();                      // remembered for next session
    /// </code>
    /// </example>
    [DefaultExecutionOrder(-50)]
    public class WeaponCustomizer : MonoBehaviour
    {
        [SerializeField] WeaponDefinition weapon;
        [Tooltip("Root of the weapon hierarchy. Defaults to this transform.")]
        [SerializeField] Transform weaponRoot;
        [Tooltip("Apply the loadout saved for this weapon on Start.")]
        public bool loadSavedLoadout = true;
        [Tooltip("Optional. Used to resolve attachment ids of saved loadouts; the weapon's own slots are used otherwise.")]
        [SerializeField] WeaponLibrary library;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly Dictionary<WeaponSlot, AttachmentDefinition> equipped = new Dictionary<WeaponSlot, AttachmentDefinition>();
        readonly Dictionary<WeaponSlot, GameObject> instances = new Dictionary<WeaponSlot, GameObject>();
        readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>();
        MaterialPropertyBlock block;
        bool initialized;

        /// <summary>The weapon being customized.</summary>
        public WeaponDefinition Weapon => weapon;
        /// <summary>Current index into <see cref="WeaponDefinition.finishes"/>.</summary>
        public int FinishIndex { get; private set; }
        /// <summary>Raised after any attachment or finish change (UI refresh, ammo clamping, etc.).</summary>
        public event Action Changed;

        /// <summary>Root searched for sockets and parts.</summary>
        public Transform WeaponRoot => weaponRoot != null ? weaponRoot : transform;

        void Awake() => Initialize();

        void Start()
        {
            if (loadSavedLoadout && weapon != null)
            {
                var saved = LoadoutStorage.Load(weapon.id);
                if (saved != null) ApplyLoadout(saved);
                else ApplyFinish();
            }
        }

        /// <summary>Configures the component from code (e.g. on a model spawned at runtime). Clears equipped attachments.</summary>
        public void Setup(WeaponDefinition definition, Transform root, WeaponLibrary lib = null)
        {
            weapon = definition;
            weaponRoot = root;
            if (lib != null) library = lib;
            initialized = false;
            foreach (var go in instances.Values) if (go != null) Destroy(go);
            instances.Clear();
            equipped.Clear();
            Initialize();
        }

        void Initialize()
        {
            if (initialized) return;
            initialized = true;
            parts.Clear();
            foreach (var t in WeaponRoot.GetComponentsInChildren<Transform>(true))
                if (!parts.ContainsKey(t.name)) parts[t.name] = t;
            block = new MaterialPropertyBlock();
        }

        /// <summary>Transform of the weapon hierarchy with this name (socket, part, muzzle point), or null.</summary>
        public Transform FindPart(string partName)
        {
            Initialize();
            return partName != null && parts.TryGetValue(partName, out var t) ? t : null;
        }

        /// <summary>Spawned attachment object in <paramref name="slot"/>, or null.</summary>
        public GameObject GetInstance(WeaponSlot slot) =>
            instances.TryGetValue(slot, out var go) ? go : null;

        /// <summary>Attachment equipped in <paramref name="slot"/>, or null when it is empty.</summary>
        public AttachmentDefinition GetEquipped(WeaponSlot slot) =>
            equipped.TryGetValue(slot, out var a) ? a : null;

        /// <summary>Mounts the attachment, replacing whatever was in its slot. Ignored if the weapon has no such slot.</summary>
        /// <param name="notify">Raise <see cref="Changed"/> afterwards.</param>
        public void Equip(AttachmentDefinition attachment, bool notify = true)
        {
            if (attachment == null || weapon == null) return;
            var slotDef = weapon.GetSlot(attachment.slot);
            if (slotDef == null) return;
            Initialize();

            Unequip(attachment.slot, false);
            equipped[attachment.slot] = attachment;

            var socket = FindPart(slotDef.socketName);
            if (attachment.prefab != null && socket != null)
            {
                // Sockets and attachments share the same authoring frame, so the attachment sits at identity.
                var go = Instantiate(attachment.prefab, socket, false);
                go.name = attachment.prefab.name;
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                instances[attachment.slot] = go;
            }
            RefreshVisibility();
            ApplyFinish();
            if (notify) Changed?.Invoke();
        }

        /// <summary>Empties the slot and shows the weapon's default parts again.</summary>
        public void Unequip(WeaponSlot slot, bool notify = true)
        {
            if (instances.TryGetValue(slot, out var go) && go != null)
            {
                go.SetActive(false);
                Destroy(go);
            }
            instances.Remove(slot);
            if (!equipped.Remove(slot)) return;
            RefreshVisibility();
            if (notify) Changed?.Invoke();
        }

        /// <summary>Removes every attachment (stock weapon).</summary>
        public void UnequipAll()
        {
            foreach (WeaponSlot slot in Enum.GetValues(typeof(WeaponSlot))) Unequip(slot, false);
            Changed?.Invoke();
        }

        /// <summary>Applies finish <paramref name="index"/> to the weapon and its attachments.</summary>
        public void SetFinish(int index)
        {
            if (weapon == null || weapon.finishes.Count == 0) return;
            FinishIndex = Mathf.Clamp(index, 0, weapon.finishes.Count - 1);
            ApplyFinish();
            Changed?.Invoke();
        }

        /// <summary>Base stats plus all attachment modifiers, clamped to 0-100.</summary>
        public WeaponStats GetStats()
        {
            var stats = weapon != null ? weapon.baseStats : default;
            foreach (var a in equipped.Values) stats += a.statModifiers;
            return stats.Clamped();
        }

        /// <summary>Rounds per magazine: the equipped magazine's capacity, or the weapon's own.</summary>
        public int MagazineCapacity
        {
            get
            {
                var mag = GetEquipped(WeaponSlot.Magazine);
                if (mag != null && mag.magazineCapacity > 0) return mag.magazineCapacity;
                return weapon != null ? weapon.magazineCapacity : 0;
            }
        }

        /// <summary>Snapshot of the current attachments and finish.</summary>
        public WeaponLoadout GetLoadout()
        {
            var loadout = new WeaponLoadout { weaponId = weapon != null ? weapon.id : null, finishIndex = FinishIndex };
            foreach (var kv in equipped) loadout.Set(kv.Key, kv.Value.id);
            return loadout;
        }

        /// <summary>Replaces all attachments and the finish with the loadout's. Unknown or incompatible ids are skipped.</summary>
        public void ApplyLoadout(WeaponLoadout loadout)
        {
            if (weapon == null || loadout == null) return;
            foreach (WeaponSlot slot in Enum.GetValues(typeof(WeaponSlot))) Unequip(slot, false);
            foreach (var e in loadout.entries)
            {
                var a = FindAttachment(e.attachmentId);
                if (a != null && weapon.Accepts(a)) Equip(a, false);
            }
            FinishIndex = Mathf.Clamp(loadout.finishIndex, 0, Mathf.Max(0, weapon.finishes.Count - 1));
            ApplyFinish();
            Changed?.Invoke();
        }

        /// <summary>Stores the current loadout with <see cref="LoadoutStorage"/>.</summary>
        public void SaveLoadout() => LoadoutStorage.Save(GetLoadout());

        AttachmentDefinition FindAttachment(string id)
        {
            if (library != null) return library.FindAttachment(weapon, id);
            foreach (var slot in weapon.slots)
                foreach (var a in slot.attachments)
                    if (a != null && a.id == id) return a;
            return null;
        }

        void RefreshVisibility()
        {
            if (weapon == null) return;
            var hidden = new HashSet<string>();
            foreach (var kv in equipped)
            {
                var slotDef = weapon.GetSlot(kv.Key);
                if (slotDef != null) hidden.UnionWith(slotDef.defaultParts);
                if (kv.Value.hiddenParts != null) hidden.UnionWith(kv.Value.hiddenParts);
            }
            foreach (var slotDef in weapon.slots)
                foreach (var p in slotDef.defaultParts) SetPartVisible(p, !hidden.Contains(p));
            foreach (var a in equipped.Values)
                if (a.hiddenParts != null)
                    foreach (var p in a.hiddenParts) SetPartVisible(p, false);
            // Parts hidden by a previously equipped attachment that is gone now.
            foreach (var slotDef in weapon.slots)
                foreach (var a in slotDef.attachments)
                    if (a != null && a.hiddenParts != null)
                        foreach (var p in a.hiddenParts) if (!hidden.Contains(p)) SetPartVisible(p, true);
        }

        // Only the part's own renderer is toggled: animated transforms (e.g. the magazine) keep working
        // and anything parented to them (new magazine, top round) stays visible.
        void SetPartVisible(string partName, bool visible)
        {
            var t = FindPart(partName);
            if (t != null && t.TryGetComponent<Renderer>(out var r)) r.enabled = visible;
        }

        void ApplyFinish()
        {
            if (weapon == null || weapon.finishes.Count == 0 || weapon.finishMaterials.Length == 0) return;
            var color = weapon.finishes[Mathf.Clamp(FinishIndex, 0, weapon.finishes.Count - 1)].color;
            foreach (var r in WeaponRoot.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || Array.IndexOf(weapon.finishMaterials, mats[i].name) < 0) continue;
                    r.GetPropertyBlock(block, i);
                    block.SetColor(ColorId, color);
                    block.SetColor(BaseColorId, color);
                    r.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
