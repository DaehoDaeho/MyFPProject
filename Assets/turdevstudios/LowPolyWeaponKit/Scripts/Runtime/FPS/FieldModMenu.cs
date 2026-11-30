using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// In-field modification screen (TAB). Full screen: the weapon in hand is rendered across the whole screen
    /// (its own preview camera), every slot is a tag on the weapon itself, and the selected slot's options
    /// sit in a drawer at the bottom. Hover = preview on the model, click = mount on the model and the
    /// weapon in hand. Drag the model to turn it.
    /// </summary>
    public class FieldModMenu : MonoBehaviour
    {
        /// <summary>Weapons of the player; the menu edits the one in hand.</summary>
        public WeaponManager weapons;
        public GunsmithTheme theme = new GunsmithTheme();
        /// <summary>Called by the GUNSMITH button (set by FieldHUD).</summary>
        public Action openGunsmith;
        /// <summary>Shows a short status message (set by FieldHUD).</summary>
        public Action<string, Color> toast;
        /// <summary>Tick played when hovering slots and cards.</summary>
        public AudioClip tickSound;

        /// <summary>True while the menu is shown.</summary>
        public bool IsOpen { get; private set; }

        static readonly Vector3 StagePosition = new Vector3(0f, -2000f, 0f);   // far outside the playable world
        static readonly Color Backdrop = new Color(0.062f, 0.068f, 0.08f, 1f);
        static readonly Color Dark = new Color(0.08f, 0.07f, 0.05f);
        static readonly Color PillColor = new Color(0.055f, 0.06f, 0.07f, 0.92f);
        static readonly Color CardColor = new Color(0.085f, 0.093f, 0.108f, 0.96f);
        static readonly Color CardIconColor = new Color(0.125f, 0.135f, 0.155f, 1f);
        const float TopBar = 190f, BottomBar = 360f, OpenTime = 0.16f;
        // Screen area the weapon is framed into (fractions of the screen), between the two bars.
        const float FrameW = 0.6f, FrameH = 0.5f, FrameLift = 0.07f;

        class Tag { public WeaponSlotDefinition def; public Transform socket; public RectTransform root, dot, ring, line, pill; public Image pillBack, strip; public TextMeshProUGUI slotText, value; }
        class Card { public AttachmentDefinition att; public Image frame; public GameObject tag; public RectTransform rect; }

        CanvasGroup group;
        RectTransform content, view, tagsLayer, drawer, cardRow, topBar, bottomBar;
        RawImage viewImage;
        TextMeshProUGUI title, summary, saveState, drawerTitle, drawerCount, drawerHint;
        readonly List<Tag> tags = new List<Tag>();
        readonly List<Card> cards = new List<Card>();

        // preview stage
        Transform stage;
        Camera previewCam;
        RenderTexture rt;
        GameObject previewInstance;
        WeaponCustomizer preview;
        Bounds previewBounds;
        Vector3 viewSide;
        float yaw, pitch = 8f, yawTarget, pitchTarget = 8f;

        WeaponSlotDefinition selected;
        Card hovered;
        float openT;

        static Sprite fade, vignette;

        // Fast Enter Play Mode (no domain reload) keeps statics alive between sessions: rebuild the sprites every time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { fade = null; vignette = null; }

        WeaponCustomizer Live => weapons != null && weapons.Current != null ? weapons.Current.Customizer : null;
        WeaponDefinition Weapon => Live != null ? Live.Weapon : null;

        void Start()
        {
            BuildUI();
            weapons.WeaponChanged += OnWeaponChanged;
            group.alpha = 0f;
            group.blocksRaycasts = group.interactable = false;
        }

        void OnDestroy()
        {
            if (weapons != null) weapons.WeaponChanged -= OnWeaponChanged;
            if (stage != null) Destroy(stage.gameObject);
            if (rt != null) rt.Release();
        }

        // ------------------------------------------------------------------ open / close

        /// <summary>Opens the menu for the weapon in hand (shows a toast if it has no attachments).</summary>
        public void Open()
        {
            if (IsOpen || Weapon == null) return;
            if (!Weapon.customizable || Weapon.slots.Count == 0 || Weapon.gunsmithPrefab == null)
            {
                toast?.Invoke($"{Weapon.displayName.ToUpperInvariant()} HAS NO ATTACHMENTS", theme.textDim);
                return;
            }
            IsOpen = true;
            group.blocksRaycasts = group.interactable = true;
            EnsureStage();
            SpawnPreview();
            Select(null);
        }

        /// <summary>Closes the menu and removes the preview model.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            group.blocksRaycasts = group.interactable = false;
            if (previewInstance != null) Destroy(previewInstance);
            previewInstance = null; preview = null;
            if (previewCam != null) previewCam.enabled = false;
        }

        void OnWeaponChanged()
        {
            if (!IsOpen) return;
            if (Weapon == null || !Weapon.customizable || Weapon.gunsmithPrefab == null) { Close(); return; }
            SpawnPreview();
            Select(null);
        }

        // ------------------------------------------------------------------ UI

        void BuildUI()
        {
            var go = new GameObject("Field Mod Screen", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = go.AddComponent<CanvasGroup>();
            var root = (RectTransform)go.transform;

            UIFactory.NewPanel("Backdrop", root, Backdrop, false).rectTransform.Stretch();
            content = UIFactory.NewRect("Content", root).Stretch();

            // Weapon view: the preview camera fills the screen, so there is no visible frame around the model.
            viewImage = UIFactory.NewRect("View", content).gameObject.AddComponent<RawImage>();
            view = viewImage.rectTransform.Stretch();
            var drag = viewImage.gameObject.AddComponent<DragArea>();
            // Dragging up tilts the weapon's top toward the viewer, like grabbing the model itself.
            drag.onDrag = d => { yawTarget += d.x * 0.25f; pitchTarget = Mathf.Clamp(pitchTarget + d.y * 0.15f, -25f, 40f); };

            // Darkened corners only; nothing is drawn over the weapon so it stays crisp.
            Overlay("Vignette", content, Vignette, new Color(0, 0, 0, 0.55f)).rectTransform.Stretch();
            Brackets(content);

            tagsLayer = UIFactory.NewRect("Tags", content).Stretch();

            BuildTopBar();
            BuildBottomBar();
        }

        void BuildTopBar()
        {
            var shade = Overlay("Top Shade", content, Fade, new Color(0, 0, 0, 0.85f));
            topBar = shade.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, TopBar));

            UIFactory.NewPanel("Accent", topBar, theme.accent, false).rectTransform
                .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -44), new Vector2(4, 86));
            var kicker = UIFactory.NewText("Kicker", topBar, "FIELD MODIFICATION", 13, theme.accent, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            kicker.characterSpacing = 8;
            kicker.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(76, -42), new Vector2(600, 20));
            title = UIFactory.NewText("Weapon", topBar, "", 42, theme.text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            title.characterSpacing = 3;
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(74, -62), new Vector2(1000, 50));
            summary = UIFactory.NewText("Summary", topBar, "", 13, theme.textDim, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            summary.characterSpacing = 4;
            summary.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(76, -112), new Vector2(800, 20));

            var save = UIFactory.NewButton("Save", topBar, theme.accent, Save);
            save.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, -44), new Vector2(190, 50));
            UIFactory.NewText("Label", save.transform, "SAVE LOADOUT", 14, Dark, TextAlignmentOptions.Center, FontStyles.Bold).rectTransform.Stretch();
            saveState = UIFactory.NewText("State", topBar, "", 12, theme.textDim, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            saveState.characterSpacing = 4;
            saveState.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, -104), new Vector2(400, 20));
        }

        void BuildBottomBar()
        {
            var shade = Overlay("Bottom Shade", content, Fade, new Color(0, 0, 0, 0.92f));
            bottomBar = shade.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(0, BottomBar * 0.5f), new Vector2(0, BottomBar));
            bottomBar.localScale = new Vector3(1, -1, 1);   // flipped in place: opaque at the bottom edge, fading upwards
            drawer = UIFactory.NewRect("Drawer", content).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, BottomBar));

            // Header row: slot name on the left, option count on the right, hairline under both.
            UIFactory.NewPanel("Accent", drawer, theme.accent, false).rectTransform
                .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -52), new Vector2(18, 3));
            drawerTitle = UIFactory.NewText("Slot", drawer, "", 20, theme.text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            drawerTitle.characterSpacing = 6;
            drawerTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -40), new Vector2(800, 28));
            drawerCount = UIFactory.NewText("Count", drawer, "", 12, theme.textDim, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            drawerCount.characterSpacing = 5;
            drawerCount.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, -44), new Vector2(400, 20));
            UIFactory.NewPanel("Line", drawer, new Color(1, 1, 1, 0.08f), false).rectTransform
                .Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -76), new Vector2(-128, 1));

            drawerHint = UIFactory.NewText("Hint", drawer, "", 15, theme.textDim, TextAlignmentOptions.Center, FontStyles.Bold);
            drawerHint.characterSpacing = 5;
            drawerHint.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(0, 60));
            cardRow = UIFactory.NewRect("Cards", drawer).Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(1792, 176));

            KeyHints(drawer, new[] { ("DRAG", "ROTATE"), ("X", "REMOVE"), ("ENTER", "SAVE"), ("G", "GUNSMITH"), ("TAB", "CLOSE") });
        }

        // Key caps + labels along the bottom edge.
        void KeyHints(RectTransform parent, (string key, string label)[] items)
        {
            float x = 64f;
            foreach (var (key, label) in items)
            {
                var k = UIFactory.NewText("Key", parent, key, 11, theme.text, TextAlignmentOptions.Center, FontStyles.Bold);
                float kw = Mathf.Max(28f, k.GetPreferredValues(key).x + 16f);
                var cap = UIFactory.NewPanel("Cap", parent, new Color(1, 1, 1, 0.1f));
                cap.raycastTarget = false;
                cap.rectTransform.Place(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(x, 24), new Vector2(kw, 24));
                k.transform.SetParent(cap.transform, false); k.rectTransform.Stretch();
                var l = UIFactory.NewText("Label", parent, label, 11, theme.textDim, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                l.characterSpacing = 4;
                float lw = l.GetPreferredValues(label).x + 8f;
                l.rectTransform.Place(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(x + kw + 10f, 24), new Vector2(lw, 24));
                x += kw + 10f + lw + 26f;
            }
        }

        // Thin corner brackets around the weapon area.
        void Brackets(RectTransform parent)
        {
            var c = new Color(1, 1, 1, 0.14f);
            const float w = 1500f, h = 560f, len = 34f, th = 2f;
            var area = UIFactory.NewRect("Frame", parent).Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, FrameLift * 1080f), new Vector2(w, h));
            // Anchor and pivot on the corner itself, so each bar grows inwards from it.
            foreach (var corner in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) })
            {
                var a = UIFactory.NewPanel("H", area, c, false); a.raycastTarget = false;
                a.rectTransform.Place(corner, corner, corner, Vector2.zero, new Vector2(len, th));
                var b = UIFactory.NewPanel("V", area, c, false); b.raycastTarget = false;
                b.rectTransform.Place(corner, corner, corner, Vector2.zero, new Vector2(th, len));
            }
        }

        static Image Overlay(string name, Transform parent, Sprite sprite, Color color)
        {
            var img = UIFactory.NewRect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false; img.type = Image.Type.Simple;
            return img;
        }

        // ------------------------------------------------------------------ generated sprites

        static Sprite Fade => fade != null ? fade : fade = MakeSprite(4, 128, (u, v) => Mathf.SmoothStep(0f, 1f, v));
        static Sprite Vignette => vignette != null ? vignette : vignette = MakeSprite(128, 128, (u, v) =>
        {
            float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.85f) / 0.6f));
        });

        static Sprite MakeSprite(int w, int h, Func<float, float, float> alpha)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha((x + 0.5f) / w, (y + 0.5f) / h)) * 255));
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        // ------------------------------------------------------------------ preview stage

        void EnsureStage()
        {
            if (stage == null)
            {
                stage = new GameObject("LPWK Field Preview").transform;
                stage.position = StagePosition;
                previewCam = new GameObject("Preview Camera").AddComponent<Camera>();
                previewCam.transform.SetParent(stage, false);
                previewCam.clearFlags = CameraClearFlags.SolidColor;
                previewCam.backgroundColor = Backdrop;
                previewCam.fieldOfView = 22f;
                previewCam.nearClipPlane = 0.01f; previewCam.farClipPlane = 20f;
                foreach (var (offset, intensity, color) in new[] {
                    (new Vector3(-1.2f, 1.4f, -1.4f), 2.2f, new Color(1f, 0.96f, 0.9f)),
                    (new Vector3(1.4f, 0.4f, 1.2f), 1.1f, new Color(0.75f, 0.83f, 1f)),
                    (new Vector3(0f, -1.2f, 0.6f), 0.6f, Color.white) })
                {
                    var l = new GameObject("Preview Light").AddComponent<Light>();
                    l.transform.SetParent(stage, false); l.transform.localPosition = offset;
                    l.type = LightType.Point; l.range = 5f; l.intensity = intensity; l.color = color; l.shadows = LightShadows.None;
                }
            }
            int w = Mathf.Max(256, Screen.width), h = Mathf.Max(144, Screen.height);
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) rt.Release();
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "LPWK Field Preview" };
            }
            previewCam.targetTexture = rt;
            previewCam.aspect = (float)w / h;
            previewCam.enabled = true;
            viewImage.texture = rt;
        }

        void SpawnPreview()
        {
            if (previewInstance != null) Destroy(previewInstance);
            var def = Weapon;
            previewInstance = Instantiate(def.gunsmithPrefab, stage, false);
            previewInstance.transform.localPosition = Vector3.zero;
            preview = previewInstance.AddComponent<WeaponCustomizer>();
            preview.loadSavedLoadout = false;
            preview.Setup(def, previewInstance.transform);
            preview.ApplyLoadout(Live.GetLoadout());

            previewBounds = Bounds(previewInstance);
            var muzzle = FindDeep(previewInstance.transform, "Muzzle_Point");
            var fwd = muzzle != null ? Vector3.ProjectOnPlane(muzzle.position - previewBounds.center, Vector3.up).normalized : Vector3.forward;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            // Side-on view with the muzzle pointing to the right of the screen.
            viewSide = Vector3.Cross(Vector3.up, fwd).normalized;
            var look = Quaternion.LookRotation(-viewSide, Vector3.up);
            if (Vector3.Dot(look * Vector3.right, fwd) < 0f) viewSide = -viewSide;
            yaw = yawTarget = -18f; pitch = pitchTarget = 8f;
            title.text = def.displayName.ToUpperInvariant();
            BuildTags();
            PlaceCamera(true);
            RefreshState();
        }

        // Frames the weapon into the area between the top and bottom bars (FrameW x FrameH of the screen, lifted by FrameLift).
        void PlaceCamera(bool instant)
        {
            float t = instant ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f);
            yaw = Mathf.Lerp(yaw, yawTarget, t); pitch = Mathf.Lerp(pitch, pitchTarget, t);
            float radius = previewBounds.extents.magnitude;
            float tanV = Mathf.Tan(previewCam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * previewCam.aspect;
            float fit = Mathf.Min(Mathf.Atan(tanV * FrameH), Mathf.Atan(tanH * FrameW));
            float dist = radius / Mathf.Sin(fit);
            var right = Vector3.Cross(Vector3.up, viewSide);
            var dir = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(pitch, right) * viewSide;
            var rot = Quaternion.LookRotation(-dir, Vector3.up);
            // Shift the camera down along its own up axis so the weapon sits above the screen center.
            var lift = rot * Vector3.down * (FrameLift * 2f * tanV * dist);
            previewCam.transform.SetPositionAndRotation(previewBounds.center + dir * dist + lift, rot);
        }

        // ------------------------------------------------------------------ tags

        void BuildTags()
        {
            foreach (Transform t in tagsLayer) Destroy(t.gameObject);
            tags.Clear();
            foreach (var def in Weapon.slots)
            {
                var socket = preview.FindPart(def.socketName);
                if (socket == null) continue;
                var root = UIFactory.NewRect(def.slot + " Tag", tagsLayer);
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f); root.sizeDelta = Vector2.zero;
                var line = UIFactory.NewPanel("Line", root, new Color(1, 1, 1, 0.28f), false);
                line.raycastTarget = false; line.rectTransform.pivot = new Vector2(0, 0.5f);
                var ring = UIFactory.NewPanel("Ring", root, new Color(theme.accent.r, theme.accent.g, theme.accent.b, 0.3f));
                ring.sprite = UIFactory.Circle; ring.raycastTarget = false; ring.rectTransform.sizeDelta = new Vector2(20, 20);
                var dot = UIFactory.NewPanel("Dot", root, theme.accent);
                dot.sprite = UIFactory.Circle; dot.raycastTarget = false; dot.rectTransform.sizeDelta = new Vector2(8, 8);

                var slotDef = def;
                var pill = UIFactory.NewButton("Pill", root, PillColor, () => Select(selected == slotDef ? null : slotDef));
                var prt = pill.GetComponent<RectTransform>(); prt.sizeDelta = new Vector2(220, 52);
                var strip = UIFactory.NewPanel("Strip", pill.transform, theme.accent, false);
                strip.raycastTarget = false;
                strip.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(3, -14));
                var slotText = UIFactory.NewText("Slot", pill.transform, def.slot.DisplayName().ToUpperInvariant(), 10, theme.textDim, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                slotText.characterSpacing = 6;
                slotText.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -7), new Vector2(-30, 16));
                var value = UIFactory.NewText("Value", pill.transform, "", 15, theme.text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                value.enableWordWrapping = false; value.overflowMode = TextOverflowModes.Ellipsis;
                value.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(16, 7), new Vector2(-30, 22));
                var hover = pill.gameObject.AddComponent<HoverHandler>();
                hover.onEnter = () => UISound.Play(tickSound, 0.3f);
                tags.Add(new Tag { def = def, socket = socket, root = root, dot = dot.rectTransform, ring = ring.rectTransform, line = line.rectTransform,
                                   pill = prt, pillBack = pill.GetComponent<Image>(), strip = strip, slotText = slotText, value = value });
            }
        }

        // Tags sit on a ring around the weapon, pushed apart vertically so they never overlap,
        // and are kept between the top and bottom bars.
        void LayoutTags()
        {
            if (preview == null) return;
            var size = tagsLayer.rect.size;
            Vector2 ToLocal(Vector3 world)
            {
                var vp = previewCam.WorldToViewportPoint(world);
                return new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y);
            }
            float minY = -size.y * 0.5f + BottomBar + 34f, maxY = size.y * 0.5f - TopBar - 10f;
            var center = ToLocal(previewBounds.center);
            var left = new List<(Tag tag, Vector2 dot, Vector2 pill)>();
            var right = new List<(Tag tag, Vector2 dot, Vector2 pill)>();
            foreach (var t in tags)
            {
                var d = ToLocal(t.socket.position);
                var dir = d - center; if (dir.sqrMagnitude < 1f) dir = Vector2.up;
                dir.Normalize();
                var p = d + new Vector2(dir.x * 150f, dir.y * 110f + (dir.y >= 0 ? 70f : -70f));
                p.x = Mathf.Clamp(p.x, -size.x * 0.5f + 130f, size.x * 0.5f - 130f);
                p.y = Mathf.Clamp(p.y, minY, maxY);
                (p.x < center.x ? left : right).Add((t, d, p));
            }
            foreach (var side in new[] { left, right })
            {
                side.Sort((a, b) => b.pill.y.CompareTo(a.pill.y));
                for (int i = 1; i < side.Count; i++)
                {
                    var prev = side[i - 1]; var cur = side[i];
                    if (prev.pill.y - cur.pill.y < 60f) { cur.pill.y = prev.pill.y - 60f; side[i] = cur; }
                }
                // If the stack ran into the bottom bar, push the whole side back up.
                if (side.Count > 0 && side[side.Count - 1].pill.y < minY)
                {
                    float up = minY - side[side.Count - 1].pill.y;
                    for (int i = 0; i < side.Count; i++) { var s = side[i]; s.pill.y += up; side[i] = s; }
                }
                foreach (var (tag, d, p) in side)
                {
                    tag.dot.anchoredPosition = tag.ring.anchoredPosition = d;
                    tag.pill.anchoredPosition = p;
                    // Line ends at the pill's near edge, not its center.
                    var edge = p + new Vector2(p.x >= d.x ? -110f : 110f, 0f);
                    var delta = edge - d;
                    tag.line.anchoredPosition = d;
                    tag.line.sizeDelta = new Vector2(delta.magnitude, 1.5f);
                    tag.line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                }
            }
        }

        // ------------------------------------------------------------------ drawer

        void Select(WeaponSlotDefinition slot)
        {
            EndPreview();
            selected = slot;
            foreach (Transform t in cardRow) Destroy(t.gameObject);
            cards.Clear(); hovered = null;
            if (slot == null)
            {
                drawerTitle.text = "LOADOUT";
                drawerCount.text = "";
                drawerHint.text = "SELECT A SLOT ON THE WEAPON TO CHANGE IT";
            }
            else
            {
                drawerTitle.text = slot.slot.DisplayName().ToUpperInvariant();
                drawerHint.text = "";
                var options = new List<AttachmentDefinition> { null };
                foreach (var a in slot.attachments) if (a != null) options.Add(a);
                drawerCount.text = $"{options.Count} OPTIONS";
                const float gap = 14f;
                float w = Mathf.Min(214f, (cardRow.rect.width - gap * (options.Count - 1)) / options.Count);
                float x0 = -(options.Count * w + (options.Count - 1) * gap) * 0.5f + w * 0.5f;
                for (int i = 0; i < options.Count; i++) AddCard(options[i], x0 + i * (w + gap), w);
                UISound.Play(tickSound, 0.6f);
            }
            RefreshState();
        }

        void AddCard(AttachmentDefinition att, float x, float w)
        {
            const float h = 176f;
            var b = UIFactory.NewButton(att != null ? att.id : "None", cardRow, new Color(0, 0, 0, 0), () => Equip(att));
            var rect = b.GetComponent<RectTransform>();
            rect.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, 0), new Vector2(w, h));
            var frame = UIFactory.NewPanel("Frame", b.transform, theme.accent); frame.raycastTarget = false; frame.rectTransform.Stretch(-2, -2, -2, -2);
            var back = UIFactory.NewPanel("Back", b.transform, CardColor); back.raycastTarget = false; back.rectTransform.Stretch();
            var well = UIFactory.NewPanel("Icon Well", b.transform, CardIconColor); well.raycastTarget = false;
            well.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(-12, 100));
            if (att != null && att.icon != null)
                UIFactory.NewIcon("Icon", well.transform, att.icon).rectTransform.Stretch(10, 10, 6, 6);
            else
            {
                var none = UIFactory.NewText("None", well.transform, "—", 30, theme.textDim, TextAlignmentOptions.Center, FontStyles.Bold);
                none.rectTransform.Stretch();
            }
            var name = UIFactory.NewText("Name", b.transform, att != null ? att.displayName : selected.defaultLabel, 14, theme.text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            name.enableWordWrapping = false; name.overflowMode = TextOverflowModes.Ellipsis;
            name.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(12, 36), new Vector2(-24, 22));
            var fx = UIFactory.NewText("Effect", b.transform, att != null ? Effect(att) : "<color=#888>STOCK PART</color>", 11, theme.textDim, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            fx.richText = true; fx.enableWordWrapping = false; fx.overflowMode = TextOverflowModes.Ellipsis;
            fx.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(12, 14), new Vector2(-24, 18));
            var tag = UIFactory.NewPanel("Equipped", b.transform, theme.accent);
            tag.raycastTarget = false;
            tag.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(74, 18));
            UIFactory.NewText("Label", tag.transform, "EQUIPPED", 9, Dark, TextAlignmentOptions.Center, FontStyles.Bold).rectTransform.Stretch();

            var card = new Card { att = att, frame = frame, tag = tag.gameObject, rect = rect };
            var hover = b.gameObject.AddComponent<HoverHandler>();
            hover.onEnter = () => { hovered = card; BeginPreview(att); UISound.Play(tickSound, 0.3f); };
            hover.onExit = () => { if (hovered == card) hovered = null; EndPreview(); };
            cards.Add(card);
        }

        string Effect(AttachmentDefinition att)
        {
            var sb = new StringBuilder();
            if (att.magnification > 1.05f) sb.Append($"<color=#{Hex(theme.text)}>{att.magnification:0.#}x</color>  ");
            if (att.magazineCapacity > 0) sb.Append($"<color=#{Hex(theme.text)}>{att.magazineCapacity} RDS</color>  ");
            var order = new List<int>();
            for (int i = 0; i < WeaponStats.Count; i++) if (Mathf.Abs(att.statModifiers[i]) > 0.01f) order.Add(i);
            order.Sort((a, b) => Mathf.Abs(att.statModifiers[b]).CompareTo(Mathf.Abs(att.statModifiers[a])));
            for (int k = 0; k < order.Count && k < 2; k++)
            {
                float v = att.statModifiers[order[k]];
                sb.Append($"<color=#{Hex(v > 0 ? theme.positive : theme.negative)}>{(v > 0 ? "+" : "")}{v:0} {Short(order[k])}</color>  ");
            }
            return sb.ToString().TrimEnd();
        }

        static string Short(int i)
        {
            switch (i) { case 0: return "DMG"; case 1: return "RNG"; case 2: return "ACC"; case 3: return "RCL"; case 4: return "HND"; default: return "MOB"; }
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        // ------------------------------------------------------------------ actions

        void BeginPreview(AttachmentDefinition att)
        {
            if (preview == null || selected == null) return;
            if (att == null) preview.Unequip(selected.slot, false); else preview.Equip(att, false);
        }

        void EndPreview()
        {
            if (preview == null || selected == null || Live == null) return;
            var a = Live.GetEquipped(selected.slot);
            if (a == null) preview.Unequip(selected.slot, false); else preview.Equip(a, false);
        }

        void Equip(AttachmentDefinition att)
        {
            var live = Live;
            if (live == null || selected == null) return;
            var before = live.GetEquipped(selected.slot);
            if (att == null) { live.Unequip(selected.slot); preview.Unequip(selected.slot, false); }
            else { live.Equip(att); preview.Equip(att, false); }
            if (att != before) UISound.PlayAttachment(live.Weapon, att);
            RefreshState();
        }

        void Save()
        {
            if (Live == null) return;
            Live.SaveLoadout();
            toast?.Invoke("LOADOUT SAVED", theme.positive);
            RefreshState();
        }

        void RefreshState()
        {
            var live = Live;
            if (live == null) return;
            int modified = 0;
            foreach (var t in tags)
            {
                var a = live.GetEquipped(t.def.slot);
                if (a != null) modified++;
                bool on = t.def == selected;
                t.value.text = a != null ? a.displayName : t.def.defaultLabel;
                t.value.color = on ? Dark : a != null ? theme.text : theme.textDim;
                t.slotText.color = on ? new Color(0.2f, 0.15f, 0.08f) : theme.textDim;
                t.pillBack.color = on ? theme.accent : PillColor;
                t.strip.enabled = !on;
                t.strip.color = a != null ? theme.accent : new Color(1, 1, 1, 0.18f);
            }
            summary.text = $"{tags.Count} SLOTS   ·   {modified} MODIFIED   ·   MAG {live.MagazineCapacity}";
            var current = selected != null ? live.GetEquipped(selected.slot) : null;
            foreach (var c in cards)
            {
                bool eq = c.att == current;
                c.tag.SetActive(eq);
                c.frame.enabled = eq || c == hovered;
                c.frame.color = eq ? theme.accent : new Color(1, 1, 1, 0.35f);
            }
            bool dirty = IsDirty();
            saveState.text = dirty ? "●  UNSAVED CHANGES" : "ALL CHANGES SAVED";
            saveState.color = dirty ? theme.accent : theme.textDim;
        }

        bool IsDirty()
        {
            var c = Live;
            if (c == null || c.Weapon == null) return false;
            var saved = LoadoutStorage.Load(c.Weapon.id) ?? new WeaponLoadout { weaponId = c.Weapon.id };
            var now = c.GetLoadout();
            if (saved.finishIndex != now.finishIndex || saved.entries.Count != now.entries.Count) return true;
            foreach (var e in now.entries) if (saved.Get(e.slot) != e.attachmentId) return true;
            return false;
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            openT = Mathf.MoveTowards(openT, IsOpen ? 1f : 0f, Time.unscaledDeltaTime / OpenTime);
            float e = 1f - (1f - openT) * (1f - openT);
            group.alpha = e;
            content.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, e);
            drawer.anchoredPosition = new Vector2(0f, Mathf.Lerp(-40f, 0f, e));
            if (!IsOpen || preview == null) return;

            if (rt != null && (rt.width != Mathf.Max(256, Screen.width) || rt.height != Mathf.Max(144, Screen.height))) EnsureStage();
            PlaceCamera(false);
            LayoutTags();
            foreach (var t in tags)
            {
                float pulse = 1f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f + t.root.GetSiblingIndex());
                t.ring.localScale = new Vector3(pulse, pulse, 1f);
            }
            foreach (var c in cards)
            {
                float target = c == hovered ? 1.04f : 1f;
                float s = Mathf.Lerp(c.rect.localScale.x, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));
                c.rect.localScale = new Vector3(s, s, 1f);
                if (c == hovered && !c.tag.activeSelf) { c.frame.enabled = true; c.frame.color = new Color(1, 1, 1, 0.35f); }
                else if (c != hovered && !c.tag.activeSelf) c.frame.enabled = false;
            }

            if (Input.GetKeyDown(KeyCode.X) && selected != null) Equip(null);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Save();
            if (Input.GetKeyDown(KeyCode.G)) openGunsmith?.Invoke();
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.one * 0.3f);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static Transform FindDeep(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name) return child;
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }

    /// <summary>Forwards pointer drags (used to turn the weapon preview).</summary>
    public class DragArea : MonoBehaviour, IDragHandler
    {
        /// <summary>Receives the drag delta in pixels.</summary>
        public Action<Vector2> onDrag;
        public void OnDrag(PointerEventData e) => onDrag?.Invoke(e.delta);
    }
}
