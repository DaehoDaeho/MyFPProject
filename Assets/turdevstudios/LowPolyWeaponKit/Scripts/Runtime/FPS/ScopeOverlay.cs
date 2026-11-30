using UnityEngine;
using UnityEngine.UI;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Full-screen scope view shown while <see cref="WeaponAim.ScopeActive"/> (optics with
    /// <see cref="AttachmentDefinition.scopeOverlay"/>): black surround, soft lens edge, duplex or mil-dot reticle.
    /// Generated at runtime, no textures needed.
    /// </summary>
    public class ScopeOverlay : MonoBehaviour
    {
        [Tooltip("Found via the WeaponManager in the scene when empty.")]
        public WeaponAim aim;
        public Color reticleColor = new Color(0.02f, 0.02f, 0.02f, 1f);
        public Color centerDotColor = new Color(1f, 0.15f, 0.1f, 1f);
        [Tooltip("Lens diameter as a fraction of the screen height.")]
        [Range(0.5f, 1.2f)] public float lensSize = 0.94f;

        CanvasGroup group;
        RectTransform lens, duplex, milDot;
        float fade;

        void Start() => Build();

        void Build()
        {
            var go = new GameObject("Scope Overlay", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;   // the lens follows the screen height
            group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false; group.alpha = 0f;
            var root = (RectTransform)go.transform;

            float d = 1080f * lensSize;
            lens = UIFactory.NewRect("Lens", root).Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(d, d));
            var mask = UIFactory.NewIcon("Mask", lens, CreateLensSprite());
            mask.preserveAspect = false; mask.color = Color.black;
            mask.rectTransform.Stretch();
            // Black fill outside the lens square.
            var black = Color.black;
            UIFactory.NewPanel("Left", root, black, false).rectTransform.Place(new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(1, 0.5f), new Vector2(-d * 0.5f + 1, 0), new Vector2(0, 0));
            UIFactory.NewPanel("Right", root, black, false).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(d * 0.5f - 1, 0), new Vector2(0, 0));

            duplex = UIFactory.NewRect("Duplex", lens).Stretch();
            float r = d * 0.5f;
            Line(duplex, new Vector2(0, 0), new Vector2(r * 0.62f, 2f));               // thin center lines
            Line(duplex, new Vector2(0, 0), new Vector2(2f, r * 0.62f));
            foreach (var dir in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
            {
                var size = dir.x != 0 ? new Vector2(r * 0.7f, 7f) : new Vector2(7f, r * 0.7f);
                Line(duplex, dir * (r * 0.31f + r * 0.35f), size);                     // thick posts
            }
            Dot(duplex, Vector2.zero, 5f, centerDotColor);

            milDot = UIFactory.NewRect("MilDot", lens).Stretch();
            Line(milDot, Vector2.zero, new Vector2(r * 2f, 1.5f));
            Line(milDot, Vector2.zero, new Vector2(1.5f, r * 2f));
            for (int i = 1; i <= 5; i++)
            {
                float o = i * r * 0.11f;
                foreach (var dir in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down }) Dot(milDot, dir * o, 6f, reticleColor);
            }
            foreach (var dir in new[] { Vector2.left, Vector2.right, Vector2.down })
            {
                var size = dir.x != 0 ? new Vector2(r * 0.4f, 6f) : new Vector2(6f, r * 0.4f);
                Line(milDot, dir * (r * 0.8f), size);
            }
            Dot(milDot, Vector2.zero, 3.5f, centerDotColor);
        }

        void Line(RectTransform parent, Vector2 pos, Vector2 size)
        {
            var img = UIFactory.NewPanel("Line", parent, reticleColor, false);
            img.raycastTarget = false;
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        }

        void Dot(RectTransform parent, Vector2 pos, float size, Color color)
        {
            var img = UIFactory.NewPanel("Dot", parent, color);
            img.sprite = UIFactory.Circle; img.raycastTarget = false;
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
        }

        // Black square with a transparent circle; darkens slightly toward the rim like a real eyepiece.
        static Sprite CreateLensSprite()
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c)) / c;
                float edge = Mathf.Clamp01((d - 0.97f) / 0.03f);
                float rim = Mathf.Clamp01((d - 0.78f) / 0.19f);
                float a = Mathf.Max(edge, rim * rim * 0.55f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        void LateUpdate()
        {
            if (aim == null) aim = FindObjectOfType<WeaponAim>();   // created by WeaponManager at runtime
            if (aim == null || group == null) return;
            bool on = aim.ScopeActive;
            fade = Mathf.MoveTowards(fade, on ? 1f : 0f, Time.deltaTime * (on ? 12f : 20f));
            group.alpha = fade;
            if (on && aim.ActiveOptic != null)
            {
                duplex.gameObject.SetActive(aim.ActiveOptic.overlayReticle == ScopeReticle.Duplex);
                milDot.gameObject.SetActive(aim.ActiveOptic.overlayReticle == ScopeReticle.MilDot);
            }
            // Each shot knocks the whole sight picture briefly down and sideways.
            float k = aim.KickAmount;
            lens.anchoredPosition = new Vector2(Mathf.Sin(Time.time * 47f) * 6f * k, -26f * k);
            lens.localScale = Vector3.one * (1f - 0.04f * k);
        }
    }
}
