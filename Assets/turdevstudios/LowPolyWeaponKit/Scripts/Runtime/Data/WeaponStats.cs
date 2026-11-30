using System;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Gameplay-facing numbers on a 0-100 scale. The kit only displays and combines them;
    /// how they drive damage, spread or movement is up to the game.
    /// </summary>
    [Serializable]
    public struct WeaponStats
    {
        /// <summary>Number of stats (for index access).</summary>
        public const int Count = 6;
        /// <summary>Display names, in index order.</summary>
        public static readonly string[] Names = { "Damage", "Range", "Accuracy", "Recoil Control", "Handling", "Mobility" };

        public float damage;
        public float range;
        public float accuracy;
        public float recoilControl;
        public float handling;
        public float mobility;

        public WeaponStats(float damage, float range, float accuracy, float recoilControl, float handling, float mobility)
        {
            this.damage = damage;
            this.range = range;
            this.accuracy = accuracy;
            this.recoilControl = recoilControl;
            this.handling = handling;
            this.mobility = mobility;
        }

        /// <summary>Stat by index (0 = damage … 5 = mobility), matching <see cref="Names"/>.</summary>
        public float this[int index]
        {
            get
            {
                switch (index)
                {
                    case 0: return damage;
                    case 1: return range;
                    case 2: return accuracy;
                    case 3: return recoilControl;
                    case 4: return handling;
                    case 5: return mobility;
                    default: throw new IndexOutOfRangeException();
                }
            }
            set
            {
                switch (index)
                {
                    case 0: damage = value; break;
                    case 1: range = value; break;
                    case 2: accuracy = value; break;
                    case 3: recoilControl = value; break;
                    case 4: handling = value; break;
                    case 5: mobility = value; break;
                    default: throw new IndexOutOfRangeException();
                }
            }
        }

        /// <summary>Per-stat sum (base stats + attachment modifiers).</summary>
        public static WeaponStats operator +(WeaponStats a, WeaponStats b)
        {
            var r = a;
            for (int i = 0; i < Count; i++) r[i] = a[i] + b[i];
            return r;
        }

        /// <summary>Copy with every stat clamped to [min, max].</summary>
        public WeaponStats Clamped(float min = 0f, float max = 100f)
        {
            var r = this;
            for (int i = 0; i < Count; i++) r[i] = Mathf.Clamp(r[i], min, max);
            return r;
        }
    }
}
