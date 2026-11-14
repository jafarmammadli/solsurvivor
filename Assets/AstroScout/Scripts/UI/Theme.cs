using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AstroScout
{
    // The UI profile in code: every colour, size and spacing the interface uses comes from here.
    // The written version (with the rules and the HUD zone map) is UI_STYLE.md at the repo root.
    public static class Theme
    {
        // ---------------------------------------------------------------- colour
        public static readonly Color Ink = Gfx.Hex("#0b1026");       // outlines, shadows, text on light surfaces
        public static readonly Color Panel = Gfx.Hex("#1b2350");     // default surface (opaque, never glass)
        public static readonly Color PanelHi = Gfx.Hex("#2b377a");   // raised rows, secondary buttons
        public static readonly Color PanelLo = Gfx.Hex("#121836");   // inset: meter tracks, stage, locked cards
        public static readonly Color Stage = Gfx.Hex("#081028");     // the discovery card's animation stage (explainer sky)
        public static readonly Color Paper = Gfx.Hex("#f6f2e7");     // light surface: Bip, real-data box, key caps
        public static readonly Color Text = Color.white;             // text on dark
        public static readonly Color TextDim = Gfx.Hex("#aab6e0");   // secondary text on dark
        public static readonly Color TextOff = Gfx.Hex("#5d6896");   // disabled / not yet found
        public static readonly Color Primary = Gfx.Hex("#ffd166");   // the main action, rewards, stars (Ink text on it)
        public static readonly Color Brand = Gfx.Hex("#4cc9f0");     // cyan: scan, O2, info
        public static readonly Color Good = Gfx.Hex("#5ddc8a");      // success, live data, radiation ok
        public static readonly Color Warn = Gfx.Hex("#ff9f43");      // warnings
        public static readonly Color Danger = Gfx.Hex("#ff5d5d");    // danger, wrong answer
        public static readonly Color Scrim = new Color(Ink.r, Ink.g, Ink.b, 0.78f);  // behind every modal

        // ---------------------------------------------------------------- shape
        public const float Outline = 4f;       // ink outline round panels and buttons
        public const float OutlineSm = 3f;     // pills, meter tracks, small chips
        public const float TextOutline = 2.5f; // text drawn straight on the 3D world
        public const float Drop = 6f;          // hard drop shadow (straight down)
        public const float DropAlpha = 0.5f;
        public const float Lip = 8f;           // the darker bottom edge of a button
        public const float LipDark = 0.68f;    // lip colour = face colour * this
        public const float Radius = 20f;       // panels and buttons
        public const float RadiusSm = 12f;     // inner boxes, icon chips

        // ---------------------------------------------------------------- spacing (8-point grid)
        public const float S1 = 8f, S2 = 16f, S3 = 24f, S4 = 32f, S6 = 48f;
        public const float Margin = 32f;       // distance from the screen edge to any HUD element

        // ---------------------------------------------------------------- type scale
        public static int Size(TextStyle s)
        {
            switch (s)
            {
                case TextStyle.Display: return 124;
                case TextStyle.H1: return 60;
                case TextStyle.H2: return 40;
                case TextStyle.Body: return 30;
                case TextStyle.Small: return 24;
                case TextStyle.Tag: return 22;
                case TextStyle.Number: return 38;
                default: return 30;
            }
        }

        public static Font Font(TextStyle s)
        {
            switch (s)
            {
                case TextStyle.Body: return UI.Bold;
                case TextStyle.Small: return UI.Semi;
                default: return UI.Black;
            }
        }

        // ---------------------------------------------------------------- buttons
        public static Color BtnBg(BtnStyle s, Color accent)
        {
            switch (s)
            {
                case BtnStyle.Primary: return Primary;
                case BtnStyle.Secondary: return PanelHi;
                case BtnStyle.Ghost: return Panel;
                case BtnStyle.Danger: return Danger;
                case BtnStyle.Good: return Good;
                case BtnStyle.Brand: return Brand;
                default: return accent;
            }
        }

        public static Color BtnFg(BtnStyle s, Color accent)
        {
            switch (s)
            {
                case BtnStyle.Secondary:
                case BtnStyle.Ghost: return Text;
                default: return Ink;   // every bright button gets dark text
            }
        }

        public static Color Darker(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }
    }

    public enum TextStyle { Display, H1, H2, Body, Small, Tag, Number }
    public enum PanelStyle { Card, Flat, Paper, Inset }
    public enum BtnStyle { Primary, Secondary, Ghost, Danger, Good, Brand, Accent }

    // The "chunky toy" look in one mesh effect: a darker lip under the face, a thick ink outline round
    // face + lip, and a hard drop shadow under all of it. Colours follow the graphic's own colour and
    // alpha, so a recoloured or faded Image keeps a matching lip and outline. No extra GameObjects.
    [DisallowMultipleComponent]
    public class Chunky : BaseMeshEffect
    {
        public float outline = Theme.Outline, lip, drop = Theme.Drop;
        public Color ink = Theme.Ink;   // outline colour (white = keyboard / pad focus)
        public float dropAlpha = Theme.DropAlpha;
        float press;   // 0..1: the face sinks onto its lip

        static readonly Vector2[] Dirs8 =
        {
            new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1),
            new Vector2(0.7071f, 0.7071f), new Vector2(-0.7071f, 0.7071f), new Vector2(0.7071f, -0.7071f), new Vector2(-0.7071f, -0.7071f),
        };
        static readonly List<UIVertex> src = new List<UIVertex>(), dst = new List<UIVertex>();

        public float Press
        {
            get { return press; }
            set { if (Mathf.Approximately(press, value)) return; press = value; if (graphic != null) graphic.SetVerticesDirty(); }
        }

        public void Set(float outlineW, float lipH, float dropH)
        {
            outline = outlineW; lip = lipH; drop = dropH;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            src.Clear(); dst.Clear();
            vh.GetUIVertexStream(src);
            float faceY = -lip * press;

            // drop shadow: the outlined silhouette, pushed down
            if (drop > 0f && dropAlpha > 0f)
            {
                float ex = outline * 0.75f;
                Copy(new Vector2(0, -lip - drop), Theme.Ink, dropAlpha, false);
                if (ex > 0f)
                    for (int d = 4; d < 8; d++) Copy(Dirs8[d] * ex + new Vector2(0, -lip - drop), Theme.Ink, dropAlpha, false);
            }
            // outline round lip and face
            if (outline > 0f)
                for (int d = 0; d < 8; d++)
                {
                    Copy(Dirs8[d] * outline + new Vector2(0, faceY), ink, 1f, false);
                    if (lip > 0f) Copy(Dirs8[d] * outline + new Vector2(0, -lip), ink, 1f, false);
                }
            if (lip > 0f) Copy(new Vector2(0, -lip), Color.white, 1f, true);
            // the face itself
            for (int i = 0; i < src.Count; i++)
            {
                var v = src[i]; v.position.y += faceY; dst.Add(v);
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(dst);
        }

        void Copy(Vector2 off, Color c, float alpha, bool lipCopy)
        {
            for (int i = 0; i < src.Count; i++)
            {
                var v = src[i];
                v.position.x += off.x; v.position.y += off.y;
                if (lipCopy)
                {
                    Color32 o = v.color;
                    v.color = new Color32((byte)(o.r * Theme.LipDark), (byte)(o.g * Theme.LipDark), (byte)(o.b * Theme.LipDark), o.a);
                }
                else
                {
                    Color32 o = v.color;
                    v.color = new Color(c.r, c.g, c.b, c.a * alpha * (o.a / 255f));
                }
                dst.Add(v);
            }
        }
    }
}
