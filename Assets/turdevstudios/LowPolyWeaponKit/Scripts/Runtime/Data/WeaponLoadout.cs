using System;
using System.Collections.Generic;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Serializable snapshot of a customized weapon: what is in each slot and which finish is used.
    /// Stores ids only, so it can be saved as JSON and applied with <see cref="WeaponCustomizer.ApplyLoadout"/>.
    /// </summary>
    [Serializable]
    public class WeaponLoadout
    {
        /// <summary>One occupied slot.</summary>
        [Serializable]
        public struct Entry
        {
            public WeaponSlot slot;
            public string attachmentId;
        }

        /// <summary><see cref="WeaponDefinition.id"/> this loadout belongs to.</summary>
        public string weaponId;
        /// <summary>Index into <see cref="WeaponDefinition.finishes"/>.</summary>
        public int finishIndex;
        /// <summary>Occupied slots; empty slots are simply absent.</summary>
        public List<Entry> entries = new List<Entry>();

        /// <summary>Attachment id in <paramref name="slot"/>, or null when the slot is empty.</summary>
        public string Get(WeaponSlot slot)
        {
            foreach (var e in entries)
                if (e.slot == slot) return e.attachmentId;
            return null;
        }

        /// <summary>Puts <paramref name="attachmentId"/> in <paramref name="slot"/>; null or empty clears the slot.</summary>
        public void Set(WeaponSlot slot, string attachmentId)
        {
            entries.RemoveAll(e => e.slot == slot);
            if (!string.IsNullOrEmpty(attachmentId)) entries.Add(new Entry { slot = slot, attachmentId = attachmentId });
        }

        /// <summary>JSON form, e.g. for a custom save system or a server.</summary>
        public string ToJson() => JsonUtility.ToJson(this);
        /// <summary>Parses <see cref="ToJson"/> output; null for empty input.</summary>
        public static WeaponLoadout FromJson(string json) => string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<WeaponLoadout>(json);
    }

    /// <summary>
    /// Persists loadouts in PlayerPrefs (key "LPWK_Loadout_&lt;weaponId&gt;"), one per weapon.
    /// Replace with your own save system by storing <see cref="WeaponLoadout.ToJson"/> elsewhere.
    /// </summary>
    public static class LoadoutStorage
    {
        const string KeyPrefix = "LPWK_Loadout_";

        /// <summary>Saves the loadout under its weapon id and flushes PlayerPrefs.</summary>
        public static void Save(WeaponLoadout loadout)
        {
            if (loadout == null || string.IsNullOrEmpty(loadout.weaponId)) return;
            PlayerPrefs.SetString(KeyPrefix + loadout.weaponId, loadout.ToJson());
            PlayerPrefs.Save();
        }

        /// <summary>Saved loadout for the weapon, or null if none was saved.</summary>
        public static WeaponLoadout Load(string weaponId)
        {
            return WeaponLoadout.FromJson(PlayerPrefs.GetString(KeyPrefix + weaponId, null));
        }

        /// <summary>Removes the saved loadout so the weapon starts from its defaults.</summary>
        public static void Delete(string weaponId) => PlayerPrefs.DeleteKey(KeyPrefix + weaponId);
    }
}
