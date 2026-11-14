using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AstroScout
{
    public enum Ease { Linear, In, Out, InOut, Back }

    // Little 2D animation kit for the explainer cards (all timing uses unscaled time).
    public static class A2
    {
        public static RectTransform Root;

        static RectTransform P(Transform parent) { return (RectTransform)(parent != null ? parent : Root); }

        public static Image Circle(Vector2 pos, float d, Color c, Transform parent = null)
        {
            return UI.Img(P(parent), "Circle", UI.Circle, c, new Vector2(0.5f, 0.5f), pos, new Vector2(d, d));
        }

        public static Image Glow(Vector2 pos, float d, Color c, Transform parent = null)
        {
            return UI.Img(P(parent), "Glow", UI.Soft, c, new Vector2(0.5f, 0.5f), pos, new Vector2(d, d));
        }

        public static Image Ring(Vector2 pos, float d, Color c, Transform parent = null)
        {
            return UI.Img(P(parent), "Ring", UI.RingSprite, c, new Vector2(0.5f, 0.5f), pos, new Vector2(d, d));
        }

        public static Image Box(Vector2 pos, Vector2 size, Color c, float corner = 0.6f, Transform parent = null)
        {
            var img = UI.Img(P(parent), "Box", UI.Round, c, new Vector2(0.5f, 0.5f), pos, size);
            img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.05f, corner);
            return img;
        }

        public static Image Rect(Vector2 pos, Vector2 size, Color c, Transform parent = null)
        {
            return UI.Img(P(parent), "Rect", UI.WhiteSprite, c, new Vector2(0.5f, 0.5f), pos, size);
        }

        public static Image Icon(string id, Vector2 pos, float size, Color c, Transform parent = null)
        {
            return UI.Img(P(parent), "Icon", Icons.Get(id), c, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
        }

        public static Text Label(string text, Vector2 pos, int size, Color c, float width = 420f, TextAnchor align = TextAnchor.MiddleCenter, Transform parent = null)
        {
            var t = UI.Txt(P(parent), "Label", text, size, c, align, new Vector2(0.5f, 0.5f), pos, new Vector2(width, size * 2.6f), UI.Black);
            return t;
        }

        public static Image Line(Vector2 a, Vector2 b, float w, Color c, Transform parent = null)
        {
            var img = Rect((a + b) * 0.5f, new Vector2((b - a).magnitude, w), c, parent);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            return img;
        }

        public static void SetLine(Image img, Vector2 a, Vector2 b)
        {
            var r = img.rectTransform;
            r.anchoredPosition = (a + b) * 0.5f;
            r.sizeDelta = new Vector2((b - a).magnitude, r.sizeDelta.y);
            r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }

        public static RectTransform Group(Vector2 pos, Transform parent = null)
        {
            var r = UI.Box(P(parent), "Group", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, Vector2.zero);
            return r;
        }

        // Tiny astronaut figure (about 70 x 110 at scale 1).
        public static RectTransform Kid(Vector2 pos, float scale, Color suit, Transform parent = null)
        {
            var g = Group(pos, parent);
            Color w = Color.white, grey = Gfx.Hex("#a7b0bf");
            Box(new Vector2(-12, -38), new Vector2(18, 34), w, 0.35f, g);
            Box(new Vector2(12, -38), new Vector2(18, 34), w, 0.35f, g);
            Box(new Vector2(-12, -54), new Vector2(22, 12), grey, 0.25f, g);
            Box(new Vector2(12, -54), new Vector2(22, 12), grey, 0.25f, g);
            Box(new Vector2(-24, 0), new Vector2(16, 40), w, 0.3f, g);
            Box(new Vector2(0, -6), new Vector2(46, 50), w, 0.5f, g);
            Rect(new Vector2(0, -18), new Vector2(46, 6), suit, g);
            Box(new Vector2(24, 0), new Vector2(16, 40), w, 0.3f, g);
            Circle(new Vector2(0, 34), 46, w, g);
            Circle(new Vector2(4, 34), 30, Gfx.Hex("#1d3b6a"), g);
            Circle(new Vector2(9, 40), 8, new Color(1, 1, 1, 0.8f), g);
            g.localScale = Vector3.one * scale;
            return g;
        }

        public static float E(float t, Ease e)
        {
            t = Mathf.Clamp01(t);
            switch (e)
            {
                case Ease.In: return t * t;
                case Ease.Out: return 1f - (1f - t) * (1f - t);
                case Ease.InOut: return t * t * (3f - 2f * t);
                case Ease.Back: { float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f); }
            }
            return t;
        }

        public static IEnumerator Tween(float dur, System.Action<float> f, Ease e = Ease.InOut)
        {
            float t = 0f;
            while (t < dur)
            {
                f(E(t / dur, e));
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            f(1f);
        }

        public static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

        public static IEnumerator Move(Transform tr, Vector2 to, float dur, Ease e = Ease.InOut)
        {
            var r = (RectTransform)tr; Vector2 from = r.anchoredPosition;
            return Tween(dur, k => { if (r != null) r.anchoredPosition = Vector2.LerpUnclamped(from, to, k); }, e);
        }

        public static IEnumerator Scale(Transform tr, float to, float dur, Ease e = Ease.InOut)
        {
            float from = tr.localScale.x;
            return Tween(dur, k => { if (tr != null) tr.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, k); }, e);
        }

        public static IEnumerator Fade(Graphic g, float to, float dur)
        {
            float from = g.color.a;
            return Tween(dur, k => { if (g != null) { var c = g.color; c.a = Mathf.Lerp(from, to, k); g.color = c; } }, Ease.Linear);
        }

        public static IEnumerator FadeGroup(Transform tr, float to, float dur)
        {
            var cg = tr.GetComponent<CanvasGroup>(); if (cg == null) cg = tr.gameObject.AddComponent<CanvasGroup>();
            float from = cg.alpha;
            return Tween(dur, k => { if (cg != null) cg.alpha = Mathf.Lerp(from, to, k); }, Ease.Linear);
        }

        public static void Alpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }

        public static void GroupAlpha(Transform tr, float a)
        {
            var cg = tr.GetComponent<CanvasGroup>(); if (cg == null) cg = tr.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = a;
        }

        public static void Clear()
        {
            if (Root == null) return;
            for (int i = Root.childCount - 1; i >= 0; i--) Object.Destroy(Root.GetChild(i).gameObject);
        }
    }

    // Hosts the coroutine of the running explainer.
    public class AnimHost : MonoBehaviour { }

    // The discovery card: animation on the left, short text and real numbers on the right.
    public class CardUI
    {
        RectTransform root, panel, stageContent, stage;
        Text tag, title, body, dataLbl, dataVal, source, badge; RectTransform bodyBox; float bodyX;
        Image tagImg, dataImg, badgeImg;
        Button cont, replay;
        AnimHost host;
        System.Action onClose;
        WorldDef wdef; DiscoveryDef ddef; int index; bool isNew;
        public bool IsOpen { get { return root != null && root.gameObject.activeSelf; } }

        // Layout grid (panel 1660 x 880): stage on the left, content column on the right with 48 px padding.
        const float PW = 1660f, PH = 880f, X0 = 872f, Pad = 48f, ColW = PW - X0 - Pad;

        public void Build()
        {
            root = UI.Fill(UI.Root, "Card");
            UI.Scrim(root);
            var p = UI.Surface(root, "Panel", PanelStyle.Card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PW, PH), null, Theme.Radius, true);
            panel = (RectTransform)p.transform;

            var st = UI.Surface(panel, "Stage", PanelStyle.Inset, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(800, 812), Theme.Stage, Theme.RadiusSm);
            stage = (RectTransform)st.transform;
            stage.gameObject.AddComponent<RectMask2D>();
            stageContent = UI.Box(stage, "Content", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 720));
            host = stage.gameObject.AddComponent<AnimHost>();

            var tl = new Vector2(0, 1);
            tagImg = UI.Pill(panel, "Tag", "", Theme.Brand, Theme.Ink, tl, new Vector2(0, 0.5f), new Vector2(X0, -64), 48, 0, out tag, 22);
            badgeImg = UI.Pill(panel, "Badge", "", Theme.Primary, Theme.Ink, tl, new Vector2(0, 0.5f), new Vector2(X0 + 300, -64), 48, 0, out badge, 22);

            var tr = UI.Box(panel, "Title", tl, tl, new Vector2(X0, -112), new Vector2(ColW, 136));
            title = UI.TxtOn(tr, "", 54, Theme.Text, TextAnchor.UpperLeft, UI.Black);
            title.lineSpacing = 0.95f;
            var br = UI.Box(panel, "Body", tl, tl, new Vector2(X0, -200), new Vector2(ColW, 270));
            bodyBox = br; bodyX = X0;
            body = UI.TxtOn(br, "", Theme.Size(TextStyle.Body), Theme.Text, TextAnchor.UpperLeft, UI.Bold);
            body.lineSpacing = 1.12f;

            // the real number: a paper card so it reads as "the fact"
            var bl = new Vector2(0, 0);
            dataImg = UI.Surface(panel, "Data", PanelStyle.Paper, bl, bl, new Vector2(X0, 196), new Vector2(ColW, 116), null, Theme.RadiusSm);
            dataLbl = UI.TxtOn(UI.Box(dataImg.transform, "L", tl, tl, new Vector2(24, -10), new Vector2(ColW - 48, 32)), "", 22, Gfx.A(Theme.Ink, 0.6f), TextAnchor.MiddleLeft, UI.Black);
            dataVal = UI.TxtOn(UI.Box(dataImg.transform, "V", bl, bl, new Vector2(24, 10), new Vector2(ColW - 48, 62)), "", Theme.Size(TextStyle.Number), Theme.Ink, TextAnchor.MiddleLeft, UI.Black);
            dataVal.resizeTextForBestFit = true; dataVal.resizeTextMinSize = 22; dataVal.resizeTextMaxSize = Theme.Size(TextStyle.Number); dataVal.verticalOverflow = VerticalWrapMode.Truncate;
            source = UI.TxtOn(UI.Box(panel, "Source", bl, bl, new Vector2(X0, 148), new Vector2(ColW, 30)), "", 20, Theme.TextDim, TextAnchor.MiddleLeft, UI.Semi);

            // one button row: Replay (secondary) | Continue (world colour), 16 px apart
            const float bh = 96f, replayW = 290f, contW = ColW - replayW - Theme.S2;
            replay = UI.Btn(panel, "Replay", "", BtnStyle.Secondary, bl, new Vector2(X0 + replayW * 0.5f, 74), new Vector2(replayW, bh), () => Replay(), "refresh", 28);
            cont = UI.Btn(panel, "Continue", "", BtnStyle.Brand, bl, new Vector2(X0 + replayW + Theme.S2 + contW * 0.5f, 74), new Vector2(contW, bh), () => Close(), "next", 38);
            root.gameObject.SetActive(false);
        }

        public void Show(WorldDef w, DiscoveryDef d, int idx, bool fresh, System.Action closed)
        {
            wdef = w; ddef = d; index = idx; isNew = fresh; onClose = closed;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            Fit();
            Relabel();
            Replay();
            host.StartCoroutine(Pop());
            UI.Focus(cont);
        }

        void Fit()
        {
            float cw = UI.Size.x;
            float s = Mathf.Min(1f, (cw - 60f) / 1660f);
            panel.localScale = Vector3.one * s;
        }

        IEnumerator Pop()
        {
            panel.localScale *= 0.9f; float target = Mathf.Min(1f, (UI.Size.x - 60f) / 1660f);
            yield return A2.Scale(panel, target, 0.3f, Ease.Back);
        }

        public void Relabel()
        {
            if (ddef == null) return;
            tag.text = wdef.name.ToString().ToUpperInvariant() + "  ·  " + (index + 1) + "/" + wdef.disc.Length;
            tagImg.color = wdef.accent;
            UI.FitPill(tagImg, tag);
            badgeImg.gameObject.SetActive(isNew); badge.text = Loc.T("new");
            UI.FitPill(badgeImg, badge);
            badgeImg.rectTransform.anchoredPosition = new Vector2(X0 + tagImg.rectTransform.sizeDelta.x + Theme.S2, -64);
            title.text = ddef.title; body.text = ddef.text;
            // a two-line title pushes the body down so they don't touch
            bodyBox.anchoredPosition = new Vector2(bodyX, title.preferredHeight > 80f ? -290f : -200f);
            dataLbl.text = Loc.T("real_data"); dataVal.text = ddef.data;
            source.text = Loc.T("source") + ": " + ddef.source;
            UI.SetLabel(cont, Loc.T("continue")); UI.SetLabel(replay, Loc.T("replay"));
            UI.SetBtnColor(cont, BtnStyle.Accent, wdef.accent);
        }

        void Replay()
        {
            host.StopAllCoroutines();
            A2.Root = stageContent;
            A2.Clear();
            host.StartCoroutine(Explainers.Run(ddef.kind, wdef, host));
        }

        public void Close()
        {
            host.StopAllCoroutines();
            A2.Clear();
            root.gameObject.SetActive(false);
            var cb = onClose; onClose = null;
            if (cb != null) cb();
        }

        public void Hide() { if (root != null && root.gameObject.activeSelf) { host.StopAllCoroutines(); A2.Clear(); root.gameObject.SetActive(false); onClose = null; } }
    }
}
