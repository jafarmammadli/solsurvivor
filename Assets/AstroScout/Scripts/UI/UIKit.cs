using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AstroScout
{
    // Builds uGUI from code: fonts, procedural sprites and small factory helpers.
    public static class UI
    {
        public static Font Bold, Black, Semi;
        public static Sprite Round, Circle, Soft, RingSprite, WhiteSprite;
        public static Canvas Canvas;
        public static RectTransform Root;
        public static CanvasScaler Scaler;

        // Old colour names, kept so existing code compiles. New code uses Theme.* directly.
        public static Color Ink { get { return Theme.Ink; } }
        public static Color PanelCol { get { return Theme.Panel; } }
        public static Color Cyan { get { return Theme.Brand; } }
        public static Color Yellow { get { return Theme.Primary; } }
        public static readonly Color Pink = Gfx.Hex("#ff6b9a");     // explainer art only
        public static Color Green { get { return Theme.Good; } }
        public static Color Orange { get { return Theme.Warn; } }
        public static Color Red { get { return Theme.Danger; } }
        public static readonly Color Purple = Gfx.Hex("#a78bfa");   // explainer art only
        public static Color Muted { get { return Theme.TextDim; } }

        // Round sprite corner radius in reference units -> the Panel "corner" multiplier.
        public static float R(float radius) { return radius / 26f; }

        public static void Init()
        {
            Bold = Resources.Load<Font>("Fonts/Nunito-Bold");
            Black = Resources.Load<Font>("Fonts/Nunito-Black");
            Semi = Resources.Load<Font>("Fonts/Nunito-SemiBold");
            if (Bold == null) Bold = Font.CreateDynamicFontFromOSFont("Arial", 32);
            if (Black == null) Black = Bold;
            if (Semi == null) Semi = Bold;

            Round = MakeRound(64, 26);
            Circle = MakeDisc(128, false);
            Soft = MakeDisc(128, true);
            RingSprite = MakeRing(128, 0.16f);
            WhiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);

            var go = new GameObject("UI Canvas");
            UnityEngine.Object.DontDestroyOnLoad(go);
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            Scaler = go.AddComponent<CanvasScaler>();
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.referenceResolution = new Vector2(1920, 1080);
            Scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            Scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            Root = (RectTransform)go.transform;

            if (EventSystem.current == null && UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                UnityEngine.Object.DontDestroyOnLoad(es);
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        // Canvas size in reference units (height is always 1080).
        public static Vector2 Size { get { return Root.rect.size; } }

        // -------------------------------------------------------------- nodes
        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var r = Node(parent, name);
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        public static RectTransform Fill(Transform parent, string name, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            var r = Node(parent, name);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
            return r;
        }

        public static Image Img(Transform parent, string name, Sprite s, Color c, Vector2 anchor, Vector2 pos, Vector2 size, bool raycast = false)
        {
            var r = Box(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = s; img.color = c; img.raycastTarget = raycast;
            if (s == Round) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
            return img;
        }

        public static Image Panel(Transform parent, string name, Color c, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, float corner = 1f, bool raycast = true)
        {
            var r = Box(parent, name, anchor, pivot, pos, size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = Round; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, corner);
            img.color = c; img.raycastTarget = raycast;
            return img;
        }

        public static Image Backdrop(Transform parent, Color c, bool raycast = true)
        {
            var r = Fill(parent, "Backdrop");
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = WhiteSprite; img.color = c; img.raycastTarget = raycast;
            return img;
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color c, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, Font font = null)
        {
            var r = Box(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, box);
            return TxtOn(r, text, size, c, align, font);
        }

        public static Text TxtOn(RectTransform r, string text, int size, Color c, TextAnchor align, Font font = null)
        {
            var t = r.gameObject.AddComponent<Text>();
            t.font = font ?? Bold; t.fontSize = size; t.color = c; t.alignment = align; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true; t.raycastTarget = false; t.lineSpacing = 1.05f;
            return t;
        }

        // Text over the 3D world: ink outline plus a short drop (the profile's rule, replaces soft shadows).
        public static void Shade(Graphic g, float alpha = 0.55f, float dist = 3f)
        {
            Chunk(g, Theme.TextOutline, 0f, dist);
        }

        public static Image Icon(Transform parent, string id, Color c, Vector2 anchor, Vector2 pos, float size)
        {
            return Img(parent, "Icon " + id, Icons.Get(id), c, anchor, pos, new Vector2(size, size));
        }

        // ------------------------------------------------------------ profile components (see UI_STYLE.md)

        // A styled surface. Card: navy, ink outline, drop shadow. Paper: light card. Inset: dark well with a thin
        // outline (tracks, stages). Flat: plain rounded fill for rows inside a card.
        public static Image Surface(Transform parent, string name, PanelStyle style, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
            Color? color = null, float radius = Theme.Radius, bool raycast = false)
        {
            Color c = color ?? (style == PanelStyle.Card ? Theme.Panel : style == PanelStyle.Paper ? Theme.Paper : style == PanelStyle.Inset ? Theme.PanelLo : Theme.PanelHi);
            var img = Panel(parent, name, c, anchor, pivot, pos, size, R(radius), raycast);
            if (style == PanelStyle.Card || style == PanelStyle.Paper) Chunk(img, Theme.Outline, 0f, Theme.Drop);
            else if (style == PanelStyle.Inset) Chunk(img, Theme.OutlineSm, 0f, 0f);
            return img;
        }

        public static Chunky Chunk(Graphic g, float outline, float lip, float drop)
        {
            var c = g.gameObject.GetComponent<Chunky>();
            if (c == null) c = g.gameObject.AddComponent<Chunky>();
            c.Set(outline, lip, drop);
            return c;
        }

        // Text in the type scale. onWorld: drawn straight over the 3D scene, so it gets an ink outline.
        public static Text Label(Transform parent, string name, string text, TextStyle style, Color c, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, bool onWorld = false)
        {
            var t = Txt(parent, name, text, Theme.Size(style), c, align, anchor, pos, box, Theme.Font(style));
            if (style == TextStyle.Body) t.lineSpacing = 1.12f;
            if (style == TextStyle.Display) Chunk(t, 6f, 0f, 9f);
            else if (onWorld) Chunk(t, Theme.TextOutline, 0f, 3f);
            return t;
        }

        // Small rounded tag: "LIVE NASA DATA", "NEW!", "MOON · 1/6". width 0 = fit the text.
        public static Image Pill(Transform parent, string name, string text, Color bg, Color fg, Vector2 anchor, Vector2 pivot, Vector2 pos, float height, float width, out Text label, int fontSize = 22)
        {
            var img = Panel(parent, name, bg, anchor, pivot, pos, new Vector2(Mathf.Max(width, height), height), R(height * 0.5f), false);
            Chunk(img, Theme.OutlineSm, 0f, 3f);
            label = TxtOn(Fill(img.transform, "T", 4, 0, 4, 0), text, fontSize, fg, TextAnchor.MiddleCenter, Black);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (width <= 0f) FitPill(img, label);
            return img;
        }

        public static void FitPill(Image pill, Text label, float pad = 18f)
        {
            var r = pill.rectTransform;
            r.sizeDelta = new Vector2(Mathf.Max(r.sizeDelta.y, TextWidth(label) + pad * 2f), r.sizeDelta.y);
        }

        // Width of a text on one line, at its full font size.
        public static float TextWidth(Text t, string s = null)
        {
            var set = t.GetGenerationSettings(Vector2.zero);
            set.resizeTextForBestFit = false; set.fontSize = t.fontSize; set.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t.cachedTextGeneratorForLayout.GetPreferredWidth(s ?? t.text, set) / t.pixelsPerUnit;
        }

        // A meter track (inset, outlined) with a fill. Set it with SetFill.
        public static Image Track(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color fillCol, out Image fill)
        {
            var bg = Panel(parent, name, Theme.PanelLo, anchor, pivot, pos, size, R(size.y * 0.5f), false);
            Chunk(bg, Theme.OutlineSm, 0f, 4f);
            fill = Panel(bg.transform, "Fill", fillCol, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, size, R(size.y * 0.5f), false);
            var fr = fill.rectTransform; fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(0, 1); fr.sizeDelta = new Vector2(size.x, 0);
            return bg;
        }

        public static void SetFill(Image fill, float k)
        {
            var r = fill.rectTransform; var w = ((RectTransform)r.parent).sizeDelta;
            k = Mathf.Clamp01(k);
            fill.enabled = k > 0.005f;
            r.sizeDelta = new Vector2(Mathf.Max(w.y, w.x * k), 0);
        }

        // Square coloured chip holding an icon (meters, info rows).
        public static Image IconChip(Transform parent, string id, Color bg, Color fg, Vector2 anchor, Vector2 pos, float size, out Image icon)
        {
            var img = Panel(parent, "Chip " + id, bg, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), R(Theme.RadiusSm), false);
            Chunk(img, Theme.OutlineSm, 0f, 4f);
            icon = Icon(img.transform, id, fg, new Vector2(0.5f, 0.5f), Vector2.zero, size * 0.66f);
            return img;
        }

        // A full-screen scrim behind a modal.
        public static Image Scrim(Transform parent) { return Backdrop(parent, Theme.Scrim, true); }

        // Chunky button in one of the profile styles. accent is used by BtnStyle.Accent (world colour).
        public static Button Btn(Transform parent, string name, string label, BtnStyle style, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, string icon = null, int fontSize = 36, Color accent = default(Color))
        {
            return Btn(parent, name, label, Theme.BtnBg(style, accent), Theme.BtnFg(style, accent), anchor, pos, size, onClick, icon, fontSize);
        }

        // Chunky button with any colours: rounded face, darker lip, ink outline, drop shadow; icon and label centred together.
        public static Button Btn(Transform parent, string name, string label, Color bg, Color fg, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, string icon = null, int fontSize = 40)
        {
            float lip = size.y >= 80f ? Theme.Lip : 6f;
            var img = Panel(parent, name, bg, anchor, new Vector2(0.5f, 0.5f), pos, size, R(Mathf.Min(Theme.Radius, size.y * 0.5f)), true);
            Chunk(img, Theme.Outline, lip, Theme.Drop);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.07f, 1.07f, 1.07f, 1f);
            cb.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f); cb.selectedColor = Color.white; cb.disabledColor = Color.white;
            cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
            b.colors = cb; b.targetGraphic = img;
            var nav = b.navigation; nav.mode = Navigation.Mode.Automatic; b.navigation = nav;   // arrows / d-pad move between buttons
            var face = Fill(img.transform, "Face");
            var lay = img.gameObject.AddComponent<BtnLayout>();
            lay.size = size;
            if (icon != null)
            {
                lay.iconSize = size.y * 0.5f;
                lay.icon = Icon(face, icon, fg, new Vector2(0.5f, 0.5f), Vector2.zero, lay.iconSize).rectTransform;
            }
            if (label != null)
            {
                var tr = Box(face, "Label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x - 40f, size.y));
                lay.label = TxtOn(tr, label, fontSize, fg, TextAnchor.MiddleCenter, Black);
                lay.label.resizeTextForBestFit = true; lay.label.resizeTextMaxSize = fontSize; lay.label.resizeTextMinSize = Mathf.RoundToInt(fontSize * 0.62f);
                lay.label.verticalOverflow = VerticalWrapMode.Truncate; lay.label.lineSpacing = 0.95f;
            }
            lay.Apply();
            var press = img.gameObject.AddComponent<UIPress>();
            press.face = face; press.lip = lip;
            if (onClick != null) b.onClick.AddListener(() =>
            {
                Sfx.Click();
                // a mouse or finger click shouldn't leave the button highlighted; keep focus for gamepad / keyboard
                if (!GameInput.UsingPad && EventSystem.current != null && Mouse0Down()) EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });
            return b;
        }

        static bool Mouse0Down()
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current; var t = UnityEngine.InputSystem.Touchscreen.current;
            return (m != null && m.leftButton.wasReleasedThisFrame) || (t != null && t.primaryTouch.press.wasReleasedThisFrame);
#else
            return Input.GetMouseButtonUp(0) || Input.touchCount > 0;
#endif
        }

        // Gives a button keyboard / gamepad focus so Enter or the A button presses it.
        public static void Focus(Selectable b)
        {
            if (b != null && b.isActiveAndEnabled && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
        }

        public static void SetLabel(Button b, string text)
        {
            var lay = b.GetComponent<BtnLayout>();
            if (lay != null) { lay.SetText(text); return; }
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        // Recolours a button face (and its icon and label) after it was built: quiz answers, vest toggle.
        public static void SetBtnColor(Button b, Color bg, Color fg)
        {
            ((Image)b.targetGraphic).color = bg;
            var lay = b.GetComponent<BtnLayout>();
            if (lay == null) return;
            if (lay.label != null) lay.label.color = fg;
            if (lay.icon != null) lay.icon.GetComponent<Image>().color = fg;
        }

        public static void AlignLeft(Button b)
        {
            var lay = b.GetComponent<BtnLayout>();
            if (lay != null) { lay.left = true; lay.Apply(); }
        }

        public static void SetBtnColor(Button b, BtnStyle style, Color accent = default(Color)) { SetBtnColor(b, Theme.BtnBg(style, accent), Theme.BtnFg(style, accent)); }

        // ------------------------------------------------------------- sprites
        static Sprite MakeRound(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.wrapMode = TextureWrapMode.Clamp; tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        static Sprite MakeDisc(int size, bool soft)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color32[size * size]; float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = soft ? Mathf.Pow(Mathf.Clamp01(1f - d / r), 1.6f) : Mathf.Clamp01(r - 1f - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.wrapMode = TextureWrapMode.Clamp; tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeRing(int size, float width)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color32[size * size]; float r = size * 0.5f, w = width * r;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(Mathf.Min(r - 1f - d, d - (r - 1f - w)) + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.wrapMode = TextureWrapMode.Clamp; tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    // Press animation for chunky buttons: the face sinks onto its lip. Keyboard / pad focus turns the outline white.
    public class UIPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public RectTransform face; public float lip;
        float target, cur; Chunky fx;
        void Awake() { fx = GetComponent<Chunky>(); }
        public void OnPointerDown(PointerEventData e) { target = 1f; }
        public void OnPointerUp(PointerEventData e) { target = 0f; }
        public void OnPointerExit(PointerEventData e) { target = 0f; }
        public void OnSelect(BaseEventData e) { if (fx != null) { fx.ink = Color.white; GetComponent<Graphic>().SetVerticesDirty(); } }
        public void OnDeselect(BaseEventData e) { if (fx != null) { fx.ink = Theme.Ink; GetComponent<Graphic>().SetVerticesDirty(); } }
        void OnDisable() { cur = target = 0f; Apply(); }
        void Update()
        {
            if (Mathf.Abs(cur - target) < 0.001f) return;
            cur = Mathf.MoveTowards(cur, target, Time.unscaledDeltaTime * 14f);
            Apply();
        }
        void Apply()
        {
            if (fx != null) fx.Press = cur;
            if (face != null) face.anchoredPosition = new Vector2(0, -lip * cur);
        }
    }

    // Centres a button's icon and label as one group, and re-fits when the label changes.
    public class BtnLayout : MonoBehaviour
    {
        public RectTransform icon; public Text label; public float iconSize; public Vector2 size;
        public bool left;   // list items (journal): icon + label start at the left edge instead of centring
        const float Gap = 14f, Pad = 22f;

        public void SetText(string s)
        {
            if (label == null || label.text == s) return;
            label.text = s; Apply();
        }

        public void Apply()
        {
            float avail = size.x - Pad * 2f;
            bool hasText = label != null && !string.IsNullOrEmpty(label.text);
            if (icon != null && !hasText) { icon.anchoredPosition = Vector2.zero; return; }
            if (label == null) return;
            var lr = label.rectTransform;
            if (icon == null)
            {
                lr.sizeDelta = new Vector2(avail, size.y - 8f); lr.anchoredPosition = Vector2.zero;
                label.alignment = TextAnchor.MiddleCenter; return;
            }
            // Best fit wraps before it shrinks, so a short button got a two-line label ("Real Sun:" / "on").
            // Cap the size so the label fits on one line instead.
            float full = UI.TextWidth(label) + 2f, room = avail - iconSize - Gap;
            if (size.y < 100f && label.resizeTextForBestFit)
                label.resizeTextMaxSize = full > room ? Mathf.Max(label.resizeTextMinSize, Mathf.FloorToInt(label.fontSize * room / full * 0.97f)) : label.fontSize;
            float tw = Mathf.Min(full, room);
            float group = iconSize + Gap + tw, x0 = left ? -size.x * 0.5f + Pad : -group * 0.5f;
            icon.anchoredPosition = new Vector2(x0 + iconSize * 0.5f, 0);
            lr.sizeDelta = new Vector2(tw, size.y - 8f);
            lr.anchoredPosition = new Vector2(x0 + iconSize + Gap + tw * 0.5f, 0);
            label.alignment = TextAnchor.MiddleLeft;
        }
    }

    // Modal panels pop in (0.22 s, back ease) every time they are shown.
    public class PopIn : MonoBehaviour
    {
        public float delay, from = 0.9f, time = 0.22f;
        float t;
        void OnEnable() { t = -delay / time; transform.localScale = Vector3.one * (delay > 0f ? 0f : from); }
        void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / time);
            if (t < 0f) return;
            float c1 = 1.70158f, c3 = c1 + 1f, x = t - 1f;
            float k = 1f + c3 * x * x * x + c1 * x * x;   // easeOutBack
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, k);
        }
    }
}
