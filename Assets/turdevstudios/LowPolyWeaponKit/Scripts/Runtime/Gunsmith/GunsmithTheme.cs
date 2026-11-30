using System;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    [Serializable]
    /// <summary>Colors shared by the gunsmith, field HUD and field menu. Edit them in the inspector to restyle the UI.</summary>
    public class GunsmithTheme
    {
        public Color panel = new Color(0.055f, 0.063f, 0.075f, 0.9f);
        public Color panelLight = new Color(0.11f, 0.125f, 0.145f, 0.95f);
        public Color panelHover = new Color(0.16f, 0.18f, 0.205f, 1f);
        public Color stroke = new Color(1f, 1f, 1f, 0.07f);
        public Color accent = new Color(0.96f, 0.66f, 0.22f, 1f);
        public Color text = new Color(0.93f, 0.94f, 0.95f, 1f);
        public Color textDim = new Color(0.55f, 0.58f, 0.62f, 1f);
        public Color positive = new Color(0.38f, 0.86f, 0.47f, 1f);
        public Color negative = new Color(0.96f, 0.36f, 0.32f, 1f);
        public Color barBack = new Color(1f, 1f, 1f, 0.08f);
        public Color barFill = new Color(0.86f, 0.88f, 0.9f, 1f);
    }
}
