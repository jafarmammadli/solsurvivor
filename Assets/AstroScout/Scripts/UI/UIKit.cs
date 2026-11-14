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

        public static readonly Color Ink = new Color(0.04f, 0.06f, 0.15f, 1f);
        public static readonly Color PanelCol = new Color(0.07f, 0.1f, 0.22f, 0.94f);
        public static readonly Color PanelLight = new Color(0.13f, 0.18f, 0.36f, 0.96f);
        public static readonly Color Cyan = Gfx.Hex("#4cc9f0");
        public static readonly Color Yellow = Gfx.Hex("#ffd166");
        public static readonly Color Pink = Gfx.Hex("#ff6b9a");
        public static readonly Color Green = Gfx.Hex("#5ddc8a");
        public static readonly Color Orange = Gfx.Hex("#ff9f43");
        public static readonly Color Red = Gfx.Hex("#ff5d5d");
        public static readonly Color Purple = Gfx.Hex("#a78bfa");
        public static readonly Color Muted = new Color(0.74f, 0.79f, 0.93f, 1f);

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

        public static void Shade(Graphic g, float alpha = 0.55f, float dist = 3f)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, alpha); s.effectDistance = new Vector2(dist * 0.5f, -dist);
        }

        public static Image Icon(Transform parent, string id, Color c, Vector2 anchor, Vector2 pos, float size)
        {
            return Img(parent, "Icon " + id, Icons.Get(id), c, anchor, pos, new Vector2(size, size));
        }

        // Rounded button with optional icon and label.
        public static Button Btn(Transform parent, string name, string label, Color bg, Color fg, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, string icon = null, int fontSize = 40)
        {
            var img = Panel(parent, name, bg, anchor, new Vector2(0.5f, 0.5f), pos, size, Mathf.Min(1.4f, size.y / 70f), true);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f); cb.selectedColor = new Color(0.72f, 0.9f, 1f, 1f); cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
            b.colors = cb; b.targetGraphic = img;
            var nav = b.navigation; nav.mode = Navigation.Mode.Automatic; b.navigation = nav;   // arrows / d-pad move between buttons
            img.gameObject.AddComponent<UIPress>();
            float iconSize = size.y * 0.52f;
            bool hasLabel = label != null;
            if (icon != null)
            {
                float ix = hasLabel ? -size.x * 0.5f + size.y * 0.5f + 6f : 0f;
                Icon(img.transform, icon, fg, new Vector2(0.5f, 0.5f), new Vector2(ix, 0), iconSize);
            }
            if (hasLabel)
            {
                float left = icon != null ? size.y * 0.85f : 18f;
                var tr = Fill(img.transform, "Label", left, 0, 18f, 0);
                var t = TxtOn(tr, label, fontSize, fg, icon != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, Black);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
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
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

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

    // Small press animation for buttons.
    public class UIPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float target = 1f, cur = 1f;
        public void OnPointerDown(PointerEventData e) { target = 0.93f; }
        public void OnPointerUp(PointerEventData e) { target = 1f; }
        public void OnPointerExit(PointerEventData e) { target = 1f; }
        void OnDisable() { cur = target = 1f; transform.localScale = Vector3.one; }
        void Update()
        {
            if (Mathf.Abs(cur - target) < 0.001f) return;
            cur = Mathf.MoveTowards(cur, target, Time.unscaledDeltaTime * 2.5f);
            transform.localScale = new Vector3(cur, cur, 1f);
        }
    }
}
