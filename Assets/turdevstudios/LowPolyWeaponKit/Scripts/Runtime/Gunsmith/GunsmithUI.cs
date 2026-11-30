using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Gunsmith screen: weapon tabs, slot list, attachment cards with live preview, stat bars,
    /// finish swatches, save/reset and 3D slot markers. The UI is generated at runtime from the theme.
    /// </summary>
    public class GunsmithUI : MonoBehaviour
    {
        /// <summary>Weapons offered; only customizable ones with a gunsmith prefab are listed.</summary>
        public WeaponLibrary library;
        [Tooltip("Where the selected weapon is spawned.")]
        public Transform stage;
        /// <summary>Camera that frames the weapon and slot markers.</summary>
        public GunsmithOrbitCamera orbitCamera;
        public GunsmithTheme theme = new GunsmithTheme();
        /// <summary>Index of the weapon selected on start.</summary>
        public int startWeapon;
        [Tooltip("Scene opened by TEST IN FIELD (add it to Build Settings for player builds). Leave empty to hide the button.")]
        public string fieldScene = "FPS_Range";
        [Header("Audio")]
        public AudioClip equipSound;
        public AudioClip hoverSound;

        class SlotRow { public WeaponSlotDefinition def; public Image back, bar, icon; public TextMeshProUGUI value; public GameObject remove; }
        class Card { public AttachmentDefinition att; public Image back, frame; public GameObject tag; }
        class StatRow { public RectTransform fill, delta; public Image deltaImg; public TextMeshProUGUI value; }
        class Marker { public WeaponSlotDefinition def; public Transform socket; public RectTransform root, dot, line, pill; public TextMeshProUGUI label; public Image pillBack; }

        RectTransform canvasRect, markersLayer, slotList, cardContent, tabsRoot, swatchesRoot;
        TextMeshProUGUI weaponName, slotTitle, slotHint, magText, toast, detailName, detailText, saveLabel, dirtyLabel;
        readonly Dictionary<string, WeaponLoadout> session = new Dictionary<string, WeaponLoadout>();
        int weaponIndex;
        readonly List<SlotRow> rows = new List<SlotRow>();
        readonly List<Card> cards = new List<Card>();
        readonly List<StatRow> stats = new List<StatRow>();
        readonly List<Marker> markers = new List<Marker>();
        readonly List<(Image back, Image underline)> tabs = new List<(Image, Image)>();
        readonly List<Image> swatchRings = new List<Image>();

        WeaponDefinition weapon;
        // Weapons shown in the gunsmith (non-customizable ones such as dual pistols are left out).
        readonly List<WeaponDefinition> weaponList = new List<WeaponDefinition>();
        GameObject weaponInstance;
        WeaponCustomizer customizer;
        WeaponSlotDefinition selected;
        Bounds weaponBounds;
        bool previewing;
        AttachmentDefinition previewRestore;
        float toastTime = -10f;

        void Start()
        {
            if (library != null)
                foreach (var w in library.weapons)
                    if (w != null && w.customizable && w.gunsmithPrefab != null) weaponList.Add(w);
            if (weaponList.Count == 0)
            {
                Debug.LogError("[LPWK] GunsmithUI needs a WeaponLibrary with at least one weapon.", this);
                enabled = false;
                return;
            }
            if (stage == null) stage = new GameObject("Gunsmith Stage").transform;
            if (orbitCamera == null) orbitCamera = FindObjectOfType<GunsmithOrbitCamera>();
            EnsureEventSystem();
            BuildCanvas();
            SelectWeapon(Mathf.Clamp(startWeapon, 0, weaponList.Count - 1));
        }

        // ------------------------------------------------------------------ weapon / slot selection

        /// <summary>Shows weapon <paramref name="index"/> of the list; unsaved edits of the previous one are kept for the session.</summary>
        public void SelectWeapon(int index)
        {
            EndPreview();
            // Unsaved edits survive switching between weapons for the whole session.
            if (customizer != null && weapon != null) session[weapon.id] = customizer.GetLoadout();
            weaponIndex = index;
            weapon = weaponList[index];
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].underline.enabled = i == index;
                tabs[i].back.color = i == index ? theme.panelLight : theme.panel;
            }
            if (weaponInstance != null) Destroy(weaponInstance);

            weaponInstance = Instantiate(weapon.gunsmithPrefab, stage, false);
            customizer = weaponInstance.AddComponent<WeaponCustomizer>();
            customizer.loadSavedLoadout = false;
            customizer.Setup(weapon, weaponInstance.transform, library);
            var saved = session.TryGetValue(weapon.id, out var pending) ? pending : LoadoutStorage.Load(weapon.id);
            if (saved != null) customizer.ApplyLoadout(saved);
            else customizer.SetFinish(0);
            customizer.Changed += OnCustomizerChanged;

            weaponBounds = ComputeBounds(weaponInstance);
            if (orbitCamera != null) orbitCamera.Frame(weaponBounds, true);

            weaponName.text = weapon.displayName.ToUpperInvariant();
            BuildSlotRows();
            BuildMarkers();
            BuildSwatches();
            SelectSlot(null);
            OnCustomizerChanged();
        }

        /// <summary>Opens the attachment cards of <paramref name="slot"/> (null shows the overview).</summary>
        public void SelectSlot(WeaponSlotDefinition slot)
        {
            EndPreview();
            selected = slot;
            for (int i = 0; i < rows.Count; i++)
            {
                bool on = rows[i].def == slot;
                rows[i].bar.enabled = on;
                rows[i].back.color = on ? theme.panelHover : theme.panelLight;
            }
            BuildCards();
            if (orbitCamera == null) return;
            orbitCamera.NotifyInteraction();
            var socket = slot != null ? customizer.FindPart(slot.socketName) : null;
            if (socket != null) orbitCamera.Focus(socket.position, weaponBounds.extents.magnitude * 1.1f);
            else orbitCamera.Frame(weaponBounds);
        }

        void OnCustomizerChanged()
        {
            if (previewing) return;
            RefreshRows();
            RefreshCards();
            RefreshStats(null, false);
            RefreshSwatches();
            RefreshDetail(selected != null ? customizer.GetEquipped(selected.slot) : null);
            RefreshDirty();
        }

        bool IsDirty()
        {
            var saved = LoadoutStorage.Load(weapon.id) ?? new WeaponLoadout { weaponId = weapon.id };
            var now = customizer.GetLoadout();
            if (saved.finishIndex != now.finishIndex || saved.entries.Count != now.entries.Count) return true;
            foreach (var e in now.entries) if (saved.Get(e.slot) != e.attachmentId) return true;
            return false;
        }

        void RefreshDirty()
        {
            bool dirty = IsDirty();
            dirtyLabel.alpha = dirty ? 1f : 0f;
            saveLabel.text = dirty ? "SAVE LOADOUT" : "SAVED";
        }

        void RefreshDetail(AttachmentDefinition att)
        {
            if (selected == null)
            {
                detailName.text = weapon.displayName.ToUpperInvariant();
                detailText.text = weapon.description;
                return;
            }
            detailName.text = att != null ? att.displayName.ToUpperInvariant() : selected.defaultLabel.ToUpperInvariant();
            detailText.text = att != null ? att.description : "Factory configuration.";
        }

        // ------------------------------------------------------------------ preview / commit

        void BeginPreview(AttachmentDefinition att)
        {
            if (selected == null) return;
            if (!previewing) previewRestore = customizer.GetEquipped(selected.slot);
            previewing = true;
            if (att == null) customizer.Unequip(selected.slot, false); else customizer.Equip(att, false);
            RefreshStats(att, true);
            RefreshDetail(att);
        }

        void EndPreview()
        {
            if (!previewing || selected == null) { previewing = false; return; }
            if (previewRestore == null) customizer.Unequip(selected.slot, false); else customizer.Equip(previewRestore, false);
            previewing = false;
            RefreshStats(null, false);
            RefreshDetail(customizer.GetEquipped(selected.slot));
        }

        void Commit(AttachmentDefinition att)
        {
            if (selected == null) return;
            var before = previewing ? previewRestore : customizer.GetEquipped(selected.slot);
            previewing = false;
            if (att == null) customizer.Unequip(selected.slot); else customizer.Equip(att);
            OnCustomizerChanged();
            if (att != before) UISound.PlayAttachment(weapon, att, equipSound);
        }

        // ------------------------------------------------------------------ building

        void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            es.transform.SetParent(transform, false);
        }

        void BuildCanvas()
        {
            var go = new GameObject("Gunsmith Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = (RectTransform)go.transform;

            markersLayer = UIFactory.NewRect("Slot Markers", canvasRect).Stretch();

            // Header
            UIFactory.NewPanel("Accent", canvasRect, theme.accent, false).rectTransform
                .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -38), new Vector2(6, 46));
            var title = UIFactory.NewText("Title", canvasRect, "GUNSMITH", 40, theme.text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            title.characterSpacing = 12;
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -34), new Vector2(420, 54));
            weaponName = UIFactory.NewText("Weapon Name", canvasRect, "", 18, theme.textDim);
            weaponName.characterSpacing = 6;
            weaponName.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(62, -84), new Vector2(420, 26));

            // Weapon tabs
            tabsRoot = UIFactory.NewRect("Weapon Tabs", canvasRect)
                .Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(240 * weaponList.Count, 64));
            for (int i = 0; i < weaponList.Count; i++)
            {
                int index = i;
                var w = weaponList[i];
                var b = UIFactory.NewButton(w.displayName, tabsRoot, theme.panel, () => SelectWeapon(index));
                b.GetComponent<RectTransform>().Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * 240 + 4, 0), new Vector2(232, 64));
                var icon = UIFactory.NewIcon("Icon", b.transform, w.icon);
                icon.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(84, 48));
                UIFactory.NewText("Label", b.transform, w.displayName.ToUpperInvariant(), 17, theme.text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold)
                    .rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(104, 0), new Vector2(-112, 0));
                var underline = UIFactory.NewPanel("Underline", b.transform, theme.accent, false);
                underline.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(-16, 3));
                tabs.Add((b.GetComponent<Image>(), underline));
            }

            // Slot list
            var left = UIFactory.NewPanel("Slots Panel", canvasRect, theme.panel);
            left.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -136), new Vector2(380, 600));
            Header(left.rectTransform, "ATTACHMENT SLOTS");
            slotList = UIFactory.NewRect("Rows", left.rectTransform).Stretch(12, 12, 52, 12);

            // Attachment cards
            var right = UIFactory.NewPanel("Attachments Panel", canvasRect, theme.panel);
            right.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -136), new Vector2(470, -176));
            slotTitle = UIFactory.NewText("Slot Title", right.transform, "", 26, theme.text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            slotTitle.characterSpacing = 4;
            slotTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(22, -14), new Vector2(-44, 36));
            slotHint = UIFactory.NewText("Slot Hint", right.transform, "", 15, theme.textDim);
            slotHint.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(22, -50), new Vector2(-44, 24));
            cardContent = BuildScroll(right.rectTransform);
            var detail = UIFactory.NewPanel("Detail", right.transform, theme.panelLight);
            detail.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(-20, 110));
            detailName = UIFactory.NewText("Name", detail.transform, "", 15, theme.accent, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            detailName.characterSpacing = 4;
            detailName.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -10), new Vector2(-32, 24));
            detailText = UIFactory.NewText("Text", detail.transform, "", 14, theme.textDim, TextAlignmentOptions.TopLeft);
            detailText.enableWordWrapping = true;
            detailText.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -38), new Vector2(-32, -48));

            // Weapon switch keys + field test
            if (!string.IsNullOrEmpty(fieldScene))
            {
                var field = UIFactory.NewButton("Test In Field", canvasRect, theme.panelLight, TestInField);
                field.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -36), new Vector2(220, 56));
                UIFactory.NewText("Label", field.transform, "TEST IN FIELD  ›", 15, theme.text, TextAlignmentOptions.Center, FontStyles.Bold).rectTransform.Stretch();
            }

            // Stats
            var statsPanel = UIFactory.NewPanel("Stats Panel", canvasRect, theme.panel);
            statsPanel.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 40), new Vector2(560, 300));
            Header(statsPanel.rectTransform, "STATS");
            magText = UIFactory.NewText("Magazine", statsPanel.transform, "", 15, theme.textDim, TextAlignmentOptions.MidlineRight);
            magText.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -14), new Vector2(-40, 26));
            for (int i = 0; i < WeaponStats.Count; i++) stats.Add(BuildStatRow(statsPanel.rectTransform, i));

            // Finish + actions
            var actions = UIFactory.NewPanel("Actions Panel", canvasRect, theme.panel);
            actions.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(640, 150));
            Header(actions.rectTransform, "FINISH");
            swatchesRoot = UIFactory.NewRect("Swatches", actions.rectTransform)
                .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -52), new Vector2(300, 52));
            var reset = UIFactory.NewButton("Reset", actions.transform, theme.panelLight, ResetLoadout);
            reset.GetComponent<RectTransform>().Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-236, 20), new Vector2(130, 52));
            UIFactory.NewText("Label", reset.transform, "RESET", 16, theme.text, TextAlignmentOptions.Center, FontStyles.Bold).rectTransform.Stretch();
            var save = UIFactory.NewButton("Save", actions.transform, theme.accent, SaveLoadout);
            save.GetComponent<RectTransform>().Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 20), new Vector2(200, 52));
            saveLabel = UIFactory.NewText("Label", save.transform, "SAVE LOADOUT", 16, new Color(0.08f, 0.07f, 0.05f), TextAlignmentOptions.Center, FontStyles.Bold);
            saveLabel.rectTransform.Stretch();
            dirtyLabel = UIFactory.NewText("Unsaved", actions.transform, "UNSAVED CHANGES", 13, theme.accent, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            dirtyLabel.characterSpacing = 3;
            dirtyLabel.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -16), new Vector2(240, 24));
            toast = UIFactory.NewText("Toast", actions.transform, "LOADOUT SAVED", 14, theme.positive, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            toast.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -16), new Vector2(240, 24));
            toast.alpha = 0f;

            var help = UIFactory.NewText("Help", canvasRect, "DRAG  ROTATE     SCROLL  ZOOM     Q / E  WEAPON     ESC  OVERVIEW", 13, theme.textDim, TextAlignmentOptions.Center);
            help.characterSpacing = 4;
            help.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(800, 24));
        }

        void Header(RectTransform parent, string text)
        {
            var t = UIFactory.NewText("Header", parent, text, 14, theme.textDim, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            t.characterSpacing = 8;
            t.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(20, -14), new Vector2(-40, 26));
        }

        RectTransform BuildScroll(RectTransform parent)
        {
            var view = UIFactory.NewRect("Viewport", parent).Stretch(10, 10, 86, 130);
            var mask = view.gameObject.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;
            var content = UIFactory.NewRect("Content", view);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(216, 196); grid.spacing = new Vector2(10, 10);
            grid.padding = new RectOffset(4, 4, 4, 4);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.viewport = view; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);   // makes the empty area scrollable
            return content;
        }

        StatRow BuildStatRow(RectTransform parent, int i)
        {
            float y = -58 - i * 38;
            var label = UIFactory.NewText(WeaponStats.Names[i], parent, WeaponStats.Names[i].ToUpperInvariant(), 14, theme.textDim);
            label.characterSpacing = 3;
            label.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(20, y), new Vector2(180, 28));
            var back = UIFactory.NewPanel("Bar", parent, theme.barBack);
            back.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(200, y), new Vector2(270, 10));
            var deltaImg = UIFactory.NewPanel("Delta", back.rectTransform, theme.positive);
            var fill = UIFactory.NewPanel("Fill", back.rectTransform, theme.barFill);
            foreach (var rt in new[] { deltaImg.rectTransform, fill.rectTransform })
            {
                rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(0, 0);
            }
            var value = UIFactory.NewText("Value", parent, "", 15, theme.text, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            value.richText = true;
            value.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(476, y), new Vector2(64, 28));
            return new StatRow { fill = fill.rectTransform, delta = deltaImg.rectTransform, deltaImg = deltaImg, value = value };
        }

        void BuildSlotRows()
        {
            foreach (Transform c in slotList) Destroy(c.gameObject);
            rows.Clear();
            var panel = (RectTransform)slotList.parent;
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, 64 + weapon.slots.Count * 70);
            for (int i = 0; i < weapon.slots.Count; i++)
            {
                var def = weapon.slots[i];
                var b = UIFactory.NewButton(def.slot.ToString(), slotList, theme.panelLight, () => SelectSlot(selected == def ? null : def));
                b.GetComponent<RectTransform>().Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -i * 70), new Vector2(0, 62));
                var bar = UIFactory.NewPanel("Selected", b.transform, theme.accent, false);
                bar.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(4, -16));
                var name = UIFactory.NewText("Slot", b.transform, def.slot.DisplayName().ToUpperInvariant(), 12, theme.textDim, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                name.characterSpacing = 6;
                name.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(20, -8), new Vector2(-110, 20));
                var value = UIFactory.NewText("Value", b.transform, "", 18, theme.text);
                value.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(20, 8), new Vector2(-110, 28));
                var icon = UIFactory.NewIcon("Icon", b.transform, null);
                icon.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(76, 48));
                var remove = UIFactory.NewButton("Remove", b.transform, theme.panel, () => RemoveFromSlot(def));
                remove.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(26, 26));
                UIFactory.NewText("X", remove.transform, "×", 18, theme.textDim, TextAlignmentOptions.Center, FontStyles.Bold).rectTransform.Stretch();
                rows.Add(new SlotRow { def = def, back = b.GetComponent<Image>(), bar = bar, icon = icon, value = value, remove = remove.gameObject });
            }
            RefreshRows();
        }

        void BuildCards()
        {
            foreach (Transform c in cardContent) Destroy(c.gameObject);
            cards.Clear();
            if (selected == null)
            {
                slotTitle.text = "LOADOUT";
                slotHint.text = "Select a slot on the left or on the weapon.";
                return;
            }
            slotTitle.text = selected.slot.DisplayName().ToUpperInvariant();
            slotHint.text = $"{selected.attachments.Count + 1} options  ·  hover to preview, click to equip";
            AddCard(null);
            foreach (var a in selected.attachments) if (a != null) AddCard(a);
            RefreshCards();
        }

        void AddCard(AttachmentDefinition att)
        {
            var b = UIFactory.NewButton(att != null ? att.id : "Default", cardContent, theme.panelLight, () => Commit(att));
            var frame = UIFactory.NewPanel("Frame", b.transform, theme.accent);
            frame.rectTransform.Stretch();
            frame.raycastTarget = false;
            var inner = UIFactory.NewPanel("Inner", b.transform, theme.panelLight);
            inner.rectTransform.Stretch(2, 2, 2, 2);
            inner.raycastTarget = false;

            var icon = UIFactory.NewIcon("Icon", b.transform, att != null ? att.icon : null);
            icon.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(180, 104));
            if (att == null)
            {
                icon.enabled = false;
                var dash = UIFactory.NewText("Empty", b.transform, "—", 40, theme.textDim, TextAlignmentOptions.Center);
                dash.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(180, 104));
            }
            var label = UIFactory.NewText("Name", b.transform, att != null ? att.displayName : selected.defaultLabel, 16, theme.text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            label.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(14, 40), new Vector2(-28, 24));
            var mods = UIFactory.NewText("Mods", b.transform, att != null ? ModsLine(att) : "Standard issue", 12, theme.textDim);
            mods.richText = true;
            mods.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(-28, 22));

            var tag = UIFactory.NewPanel("Equipped", b.transform, theme.accent);
            tag.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -8), new Vector2(82, 20));
            UIFactory.NewText("Label", tag.transform, "EQUIPPED", 10, new Color(0.08f, 0.07f, 0.05f), TextAlignmentOptions.Center, FontStyles.Bold).rectTransform.Stretch();

            var hover = b.gameObject.AddComponent<HoverHandler>();
            hover.onEnter = () => { BeginPreview(att); UISound.Play(hoverSound, 0.5f); };
            hover.onExit = EndPreview;
            cards.Add(new Card { att = att, back = inner, frame = frame, tag = tag.gameObject });
        }

        string ModsLine(AttachmentDefinition att)
        {
            var sb = new StringBuilder();
            int shown = 0;
            if (att.magnification > 1.05f) { sb.Append($"<color=#{ColorUtility.ToHtmlStringRGB(theme.accent)}>{att.magnification:0.#}x</color>  "); shown++; }
            if (att.magazineCapacity > 0) { sb.Append($"<color=#{ColorUtility.ToHtmlStringRGB(theme.text)}>{att.magazineCapacity} RDS</color>  "); shown++; }
            var order = new List<int>();
            for (int i = 0; i < WeaponStats.Count; i++) if (Mathf.Abs(att.statModifiers[i]) > 0.01f) order.Add(i);
            order.Sort((a, b) => Mathf.Abs(att.statModifiers[b]).CompareTo(Mathf.Abs(att.statModifiers[a])));
            foreach (var i in order)
            {
                if (shown++ >= 3) break;
                float v = att.statModifiers[i];
                var c = ColorUtility.ToHtmlStringRGB(v > 0 ? theme.positive : theme.negative);
                sb.Append($"<color=#{c}>{(v > 0 ? "+" : "")}{v:0} {Short(i)}</color>  ");
            }
            return sb.Length > 0 ? sb.ToString() : "No stat change";
        }

        static string Short(int i)
        {
            switch (i) { case 0: return "DMG"; case 1: return "RNG"; case 2: return "ACC"; case 3: return "RCL"; case 4: return "HND"; default: return "MOB"; }
        }

        void BuildSwatches()
        {
            foreach (Transform c in swatchesRoot) Destroy(c.gameObject);
            swatchRings.Clear();
            for (int i = 0; i < weapon.finishes.Count; i++)
            {
                int index = i;
                var ring = UIFactory.NewPanel(weapon.finishes[i].name, swatchesRoot, theme.accent);
                ring.sprite = UIFactory.Circle;
                ring.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * 60, 0), new Vector2(48, 48));
                var b = UIFactory.NewButton("Swatch", ring.transform, weapon.finishes[i].color, () => customizer.SetFinish(index));
                var img = b.GetComponent<Image>(); img.sprite = UIFactory.Circle;
                b.GetComponent<RectTransform>().Stretch(5, 5, 5, 5);
                swatchRings.Add(ring);
            }
            RefreshSwatches();
        }

        void BuildMarkers()
        {
            foreach (Transform c in markersLayer) Destroy(c.gameObject);
            markers.Clear();
            foreach (var def in weapon.slots)
            {
                var socket = customizer.FindPart(def.socketName);
                if (socket == null) continue;
                var root = UIFactory.NewRect(def.slot + " Marker", markersLayer);
                root.anchorMin = root.anchorMax = Vector2.zero; root.sizeDelta = Vector2.zero;
                var line = UIFactory.NewPanel("Line", root, new Color(1, 1, 1, 0.35f), false);
                line.raycastTarget = false;
                line.rectTransform.pivot = new Vector2(0, 0.5f);
                var dot = UIFactory.NewPanel("Dot", root, theme.accent);
                dot.sprite = UIFactory.Circle; dot.raycastTarget = false;
                dot.rectTransform.sizeDelta = new Vector2(12, 12);
                var pill = UIFactory.NewButton("Pill", root, theme.panel, () => SelectSlot(selected == def ? null : def));
                var label = UIFactory.NewText("Label", pill.transform, def.slot.DisplayName().ToUpperInvariant(), 12, theme.text, TextAlignmentOptions.Center, FontStyles.Bold);
                label.characterSpacing = 4;
                label.rectTransform.Stretch(10, 10, 0, 0);
                var prt = pill.GetComponent<RectTransform>();
                prt.sizeDelta = new Vector2(label.GetPreferredValues().x + 26, 28);
                markers.Add(new Marker { def = def, socket = socket, root = root, dot = dot.rectTransform, line = line.rectTransform, pill = prt, label = label, pillBack = pill.GetComponent<Image>() });
            }
        }

        // ------------------------------------------------------------------ refresh

        void RefreshRows()
        {
            foreach (var r in rows)
            {
                var a = customizer.GetEquipped(r.def.slot);
                r.value.text = a != null ? a.displayName : r.def.defaultLabel;
                r.value.color = a != null ? theme.text : theme.textDim;
                r.icon.sprite = a != null ? a.icon : null;
                r.icon.enabled = a != null && a.icon != null;
                r.remove.SetActive(a != null);
            }
        }

        void RefreshCards()
        {
            if (selected == null) return;
            var current = customizer.GetEquipped(selected.slot);
            foreach (var c in cards)
            {
                bool on = c.att == (previewing ? previewRestore : current);
                c.frame.enabled = on;
                c.tag.SetActive(on);
            }
        }

        void RefreshSwatches()
        {
            for (int i = 0; i < swatchRings.Count; i++)
                swatchRings[i].color = i == customizer.FinishIndex ? theme.accent : new Color(1, 1, 1, 0.12f);
        }

        // Bars show the committed stats; while previewing, the difference is drawn green/red.
        void RefreshStats(AttachmentDefinition candidate, bool isPreview)
        {
            var now = customizer.GetStats();
            var committed = now;
            if (isPreview && selected != null)
            {
                committed = weapon.baseStats;
                foreach (var def in weapon.slots)
                {
                    var a = def == selected ? previewRestore : customizer.GetEquipped(def.slot);
                    if (a != null) committed += a.statModifiers;
                }
                committed = committed.Clamped();
            }
            for (int i = 0; i < stats.Count; i++)
            {
                float a = committed[i], b = now[i];
                float width = ((RectTransform)stats[i].fill.parent).rect.width;
                stats[i].fill.sizeDelta = new Vector2(width * Mathf.Min(a, b) / 100f, 0);
                stats[i].delta.sizeDelta = new Vector2(width * Mathf.Max(a, b) / 100f, 0);
                stats[i].deltaImg.color = b >= a ? theme.positive : theme.negative;
                float d = b - a;
                stats[i].value.text = Mathf.Abs(d) < 0.5f ? $"{b:0}" :
                    $"<color=#{ColorUtility.ToHtmlStringRGB(d > 0 ? theme.positive : theme.negative)}>{b:0}</color>";
            }
            int cap = customizer.MagazineCapacity;
            magText.text = $"MAGAZINE  {cap} RDS";
            RefreshCards();
        }

        void ResetLoadout()
        {
            EndPreview();
            bool hadAny = false;
            foreach (var s in weapon.slots) hadAny |= customizer.GetEquipped(s.slot) != null;
            customizer.UnequipAll();
            customizer.SetFinish(0);
            if (hadAny) UISound.PlayAttachment(weapon, null, equipSound);
        }

        void SaveLoadout()
        {
            EndPreview();
            customizer.SaveLoadout();
            session.Remove(weapon.id);
            toastTime = Time.unscaledTime;
            RefreshDirty();
        }

        // Saves every edited weapon, then opens the FPS range.
        void TestInField()
        {
            if (!KitScenes.CanLoad(fieldScene))
            {
                Debug.LogWarning($"[LPWK] Add '{fieldScene}' to Build Settings to use TEST IN FIELD.");
                return;
            }
            EndPreview();
            session[weapon.id] = customizer.GetLoadout();
            foreach (var l in session.Values) LoadoutStorage.Save(l);
            KitScenes.Load(fieldScene);
        }

        void RemoveFromSlot(WeaponSlotDefinition def)
        {
            EndPreview();
            customizer.Unequip(def.slot);
            UISound.PlayAttachment(weapon, null, equipSound);
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && selected != null) SelectSlot(null);
            int count = weaponList.Count;
            if (Input.GetKeyDown(KeyCode.Q)) SelectWeapon((weaponIndex + count - 1) % count);
            if (Input.GetKeyDown(KeyCode.E)) SelectWeapon((weaponIndex + 1) % count);
            if (toast != null) toast.alpha = Mathf.Clamp01(1.5f - (Time.unscaledTime - toastTime));
        }

        void LateUpdate()
        {
            if (customizer == null || orbitCamera == null) return;
            var cam = orbitCamera.Camera;
            var centerScreen = cam.WorldToScreenPoint(weaponBounds.center);
            foreach (var m in markers)
            {
                var sp = cam.WorldToScreenPoint(m.socket.position);
                bool visible = sp.z > 0;
                m.root.gameObject.SetActive(visible);
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(markersLayer, sp, null, out var local);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(markersLayer, centerScreen, null, out var center);
                var size = markersLayer.rect.size;
                var p = local + size * 0.5f;
                var dir = (local - center);
                dir = dir.sqrMagnitude < 1f ? Vector2.up : dir.normalized;
                dir = (dir + Vector2.up * 0.6f).normalized;
                var pillPos = p + dir * 90f;
                m.dot.anchoredPosition = p;
                m.pill.anchoredPosition = pillPos;
                var delta = pillPos - p;
                m.line.anchoredPosition = p;
                m.line.sizeDelta = new Vector2(delta.magnitude, 2);
                m.line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                bool on = m.def == selected;
                m.pillBack.color = on ? theme.accent : theme.panel;
                m.label.color = on ? new Color(0.08f, 0.07f, 0.05f) : theme.text;
            }
        }

        static Bounds ComputeBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(go.transform.position, Vector3.one * 0.5f);
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
