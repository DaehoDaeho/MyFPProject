namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>Mount points a weapon can expose. Each <see cref="WeaponDefinition"/> lists the slots it supports.</summary>
    public enum WeaponSlot
    {
        Optic,
        Muzzle,
        Underbarrel,
        SideRail,
        Magazine,
        Stock,
        Grip,
    }

    /// <summary>Helpers for <see cref="WeaponSlot"/>.</summary>
    public static class WeaponSlotExtensions
    {
        /// <summary>Human-readable slot name for UI labels (e.g. "Side Rail").</summary>
        public static string DisplayName(this WeaponSlot slot)
        {
            switch (slot)
            {
                case WeaponSlot.Optic: return "Optic";
                case WeaponSlot.Muzzle: return "Muzzle";
                case WeaponSlot.Underbarrel: return "Underbarrel";
                case WeaponSlot.SideRail: return "Side Rail";
                case WeaponSlot.Magazine: return "Magazine";
                case WeaponSlot.Stock: return "Stock";
                case WeaponSlot.Grip: return "Grip";
                default: return slot.ToString();
            }
        }
    }
}
