using System.Collections.Generic;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// The set of weapons a game offers. Used by the gunsmith (weapon list) and to resolve saved loadouts by id.
    /// </summary>
    [CreateAssetMenu(menuName = "turdevstudios/Low Poly Weapon Kit/Weapon Library", fileName = "WeaponLibrary")]
    public class WeaponLibrary : ScriptableObject
    {
        /// <summary>Weapons in display order.</summary>
        public List<WeaponDefinition> weapons = new List<WeaponDefinition>();

        /// <summary>Weapon with the given <see cref="WeaponDefinition.id"/>, or null.</summary>
        public WeaponDefinition FindWeapon(string id)
        {
            foreach (var w in weapons)
                if (w != null && w.id == id) return w;
            return null;
        }

        /// <summary>Attachment with the given id among those <paramref name="weapon"/> accepts, or null.</summary>
        public AttachmentDefinition FindAttachment(WeaponDefinition weapon, string id)
        {
            if (weapon == null || string.IsNullOrEmpty(id)) return null;
            foreach (var slot in weapon.slots)
                foreach (var a in slot.attachments)
                    if (a != null && a.id == id) return a;
            return null;
        }
    }
}
