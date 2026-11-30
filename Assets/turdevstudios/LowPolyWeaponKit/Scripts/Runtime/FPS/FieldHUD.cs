using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// First-person HUD (crosshair, hit marker, ammo, weapon list, hints). Opens the <see cref="FieldModMenu"/> with TAB
    /// and the gunsmith scene with G. Built at runtime; also adds the <see cref="ScopeOverlay"/>.
    /// </summary>
    public class FieldHUD : MonoBehaviour
    {
        [Tooltip("Found in the scene when empty.")]
        public WeaponManager weapons;
        [Tooltip("Found in the scene when empty.")]
        public FPSPlayer player;
        public GunsmithTheme theme = new GunsmithTheme();
        [Tooltip("Scene opened with G / the Gunsmith button (add it to Build Settings for player builds).")]
        public string gunsmithScene = "Gunsmith";
        [Tooltip("Opens / closes the field modification menu.")]
        public KeyCode menuKey = KeyCode.Tab;
        [Tooltip("Tick played when moving between slots / hovering cards in the field menu.")]
        public AudioClip uiTickSound;

        RectTransform canvas;
        readonly RectTransform[] crosshair = new RectTransform[4];
        CanvasGroup hitMarker, hudGroup;
        Image centerDot;
        TextMeshProUGUI ammo, reserve, weaponName, fireMode, toast;
        RectTransform weaponList;
        FieldModMenu menu;
        float hitTime = -10f, toastTime = -10f;

        void Start()
        {
            if (weapons == null) weapons = FindObjectOfType<WeaponManager>();
            if (player == null) player = FindObjectOfType<FPSPlayer>();
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform, false);
            Build();
            if (GetComponent<ScopeOverlay>() == null) gameObject.AddComponent<ScopeOverlay>();

            menu = gameObject.AddComponent<FieldModMenu>();
            menu.weapons = weapons;
            menu.theme = theme;
            menu.tickSound = uiTickSound;
            menu.openGunsmith = OpenGunsmith;
            menu.toast = ShowToast;

            weapons.WeaponChanged += OnWeaponChanged;
            weapons.Hit += _ => hitTime = Time.time;
            OnWeaponChanged();
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            var go = new GameObject("Field HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 20;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            canvas = (RectTransform)go.transform;
            hudGroup = go.AddComponent<CanvasGroup>();

            // Crosshair
            for (int i = 0; i < 4; i++)
            {
                var bar = UIFactory.NewPanel("Crosshair " + i, canvas, new Color(1, 1, 1, 0.9f), false);
                bar.raycastTarget = false;
                bool vertical = i < 2;
                bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, vertical ? new Vector2(2, 12) : new Vector2(12, 2));
                bar.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
                crosshair[i] = bar.rectTransform;
            }
            centerDot = UIFactory.NewPanel("Center Dot", canvas, new Color(1, 1, 1, 0.9f));
            centerDot.sprite = UIFactory.Circle; centerDot.raycastTarget = false;
            centerDot.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4, 4));

            var hm = UIFactory.NewRect("Hit Marker", canvas).Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            hitMarker = hm.gameObject.AddComponent<CanvasGroup>(); hitMarker.blocksRaycasts = false;
            for (int i = 0; i < 4; i++)
            {
                var l = UIFactory.NewPanel("Tick", hm, theme.text, false);
                l.raycastTarget = false;
                float a = 45f + i * 90f;
                var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 13f;
                l.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), d, new Vector2(10, 2));
                l.rectTransform.localRotation = Quaternion.Euler(0, 0, a);
            }

            // Ammo panel
            var ammoPanel = UIFactory.NewPanel("Ammo Panel", canvas, theme.panel);
            ammoPanel.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(360, 130));
            UIFactory.NewPanel("Accent", ammoPanel.transform, theme.accent, false).rectTransform
                .Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(4, -24));
            weaponName = UIFactory.NewText("Weapon", ammoPanel.transform, "", 15, theme.textDim, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            weaponName.characterSpacing = 6;
            weaponName.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(22, -14), new Vector2(-44, 22));
            ammo = UIFactory.NewText("Ammo", ammoPanel.transform, "0", 58, theme.text, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            ammo.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 12), new Vector2(130, 72));
            reserve = UIFactory.NewText("Capacity", ammoPanel.transform, "", 22, theme.textDim, TextAlignmentOptions.BottomLeft);
            reserve.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(150, 22), new Vector2(100, 34));
            fireMode = UIFactory.NewText("Fire Mode", ammoPanel.transform, "", 13, theme.accent, TextAlignmentOptions.BottomRight, FontStyles.Bold);
            fireMode.characterSpacing = 4;
            fireMode.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 24), new Vector2(120, 24));

            // Weapon list: one full-width row per weapon, stacked above the ammo panel
            weaponList = UIFactory.NewRect("Weapon List", canvas).Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 180), new Vector2(360, 0));

            // Hints + toast (the toast lives on its own canvas so it also shows over the field menu)
            var hints = UIFactory.NewText("Hints", canvas,
                "LMB FIRE   RMB AIM   Q / E LEAN   R RELOAD   F INSPECT   1-3 / WHEEL SWITCH   TAB MODIFY   G GUNSMITH", 13, theme.textDim);
            hints.characterSpacing = 3;
            hints.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 40), new Vector2(1100, 24));

            var toastCanvas = new GameObject("Toast", typeof(Canvas), typeof(CanvasScaler));
            toastCanvas.transform.SetParent(transform, false);
            var tc = toastCanvas.GetComponent<Canvas>(); tc.renderMode = RenderMode.ScreenSpaceOverlay; tc.sortingOrder = 40;
            var ts = toastCanvas.GetComponent<CanvasScaler>();
            ts.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; ts.referenceResolution = new Vector2(1920, 1080); ts.matchWidthOrHeight = 0.5f;
            toast = UIFactory.NewText("Toast", toastCanvas.transform, "", 16, theme.positive, TextAlignmentOptions.Center, FontStyles.Bold);
            toast.characterSpacing = 4;
            toast.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(600, 30));
            toast.alpha = 0f;
        }

        // ------------------------------------------------------------------ behaviour

        void OnWeaponChanged()
        {
            foreach (var w in weapons.Weapons) { w.AmmoChanged -= RefreshAmmo; w.AmmoChanged += RefreshAmmo; }
            BuildWeaponList();
            RefreshAmmo();
        }

        /// <summary>Saves every weapon's loadout and loads <see cref="gunsmithScene"/>.</summary>
        public void OpenGunsmith()
        {
            if (!KitScenes.CanLoad(gunsmithScene))
            {
                ShowToast($"ADD '{gunsmithScene}' TO BUILD SETTINGS", theme.negative);
                return;
            }
            foreach (var w in weapons.Weapons) if (w.Customizer != null) w.Customizer.SaveLoadout();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            KitScenes.Load(gunsmithScene);
        }

        void SetMenu(bool open)
        {
            if (open) menu.Open(); else menu.Close();
            if (player != null) player.SetInputEnabled(!menu.IsOpen);
            weapons.InputEnabled = !menu.IsOpen;
            weapons.ApplyMobility();
            RefreshAmmo();
        }

        void ShowToast(string text, Color color)
        {
            toast.text = text; toast.color = color; toastTime = Time.unscaledTime;
        }

        void Update()
        {
            if (Input.GetKeyDown(menuKey) && !weapons.IsSwitching) SetMenu(!menu.IsOpen);
            if (menu.IsOpen && Input.GetKeyDown(KeyCode.Escape)) SetMenu(false);
            if (!menu.IsOpen && Input.GetKeyDown(KeyCode.G)) OpenGunsmith();

            // The gameplay HUD steps back while the menu is open.
            hudGroup.alpha = Mathf.MoveTowards(hudGroup.alpha, menu.IsOpen ? 0f : 1f, Time.unscaledDeltaTime * 8f);

            float gap = 6f + Mathf.Tan(weapons.CurrentSpread * Mathf.Deg2Rad) * 540f / Mathf.Tan(30f * Mathf.Deg2Rad);
            crosshair[0].anchoredPosition = new Vector2(0, gap + 6); crosshair[1].anchoredPosition = new Vector2(0, -gap - 6);
            crosshair[2].anchoredPosition = new Vector2(gap + 6, 0); crosshair[3].anchoredPosition = new Vector2(-gap - 6, 0);
            bool aiming = weapons.Aim != null && weapons.Aim.Weight > 0.25f && weapons.Aim.HidesCrosshair;
            bool showCross = !menu.IsOpen && weapons.Current != null && !weapons.Current.IsHolstered && !aiming;
            foreach (var r in crosshair) r.gameObject.SetActive(showCross);
            centerDot.gameObject.SetActive(showCross);

            hitMarker.alpha = Mathf.Clamp01(1f - (Time.time - hitTime) * 5f);
            toast.alpha = Mathf.Clamp01(2f - (Time.unscaledTime - toastTime));
        }

        void BuildWeaponList()
        {
            foreach (Transform t in weaponList) Destroy(t.gameObject);
            var list = weapons.Weapons;
            const float rowH = 30f, gap = 4f;
            for (int i = 0; i < list.Count; i++)
            {
                int index = i;
                bool on = i == weapons.CurrentIndex;
                // Bottom row = last weapon, so the list grows upward from the ammo panel.
                float y = (list.Count - 1 - i) * (rowH + gap);
                var b = UIFactory.NewButton("Weapon " + i, weaponList, on ? theme.panelLight : new Color(theme.panel.r, theme.panel.g, theme.panel.b, 0.6f), () => weapons.Switch(index));
                b.GetComponent<RectTransform>().Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, y), new Vector2(0, rowH));
                if (on)
                    UIFactory.NewPanel("Active", b.transform, theme.accent, false).rectTransform
                        .Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(3, -10));
                var key = UIFactory.NewText("Key", b.transform, (i + 1).ToString(), 13, on ? theme.accent : theme.textDim, TextAlignmentOptions.Center, FontStyles.Bold);
                key.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(22, 0));
                var name = list[i].Customizer != null && list[i].Customizer.Weapon != null ? list[i].Customizer.Weapon.displayName : list[i].name;
                var t = UIFactory.NewText("Label", b.transform, name.ToUpperInvariant(), 13, on ? theme.text : theme.textDim, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                t.characterSpacing = 3;
                t.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(-50, 0));
            }
        }

        void RefreshAmmo()
        {
            var w = weapons.Current;
            if (w == null) return;
            ammo.text = w.Ammo.ToString();
            ammo.color = w.Ammo == 0 ? theme.negative : w.Ammo <= w.Capacity / 4 ? theme.accent : theme.text;
            reserve.text = "/ " + w.Capacity;
            fireMode.text = w.fullAuto ? "AUTO" : "SEMI";
            weaponName.text = weapons.CurrentDefinition != null ? weapons.CurrentDefinition.displayName.ToUpperInvariant() : w.name;
        }
    }
}
