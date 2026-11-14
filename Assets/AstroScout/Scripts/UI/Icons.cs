using System.Collections.Generic;
using UnityEngine;

namespace AstroScout
{
    // Crisp white icons drawn from signed-distance shapes (tinted by Image.color).
    public static class Icons
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        delegate float Sdf(Vector2 p);

        public static Sprite Get(string id)
        {
            Sprite s;
            if (cache.TryGetValue(id, out s) && s != null) return s;
            s = Raster(Shape(id), 96);
            cache[id] = s;
            return s;
        }

        static Sprite Raster(Sdf f, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color32[size * size];
            float aa = 2f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float a = Mathf.Clamp01(0.5f - f(p) / aa);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.wrapMode = TextureWrapMode.Clamp; tex.Apply(true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // ------------------------------------------------------------ shapes
        static float Circ(Vector2 p, float cx, float cy, float r) { return (p - new Vector2(cx, cy)).magnitude - r; }
        static float Ring(Vector2 p, float cx, float cy, float r, float w) { return Mathf.Abs((p - new Vector2(cx, cy)).magnitude - r) - w; }
        static float Box(Vector2 p, float cx, float cy, float bx, float by, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - cx) - bx + r, Mathf.Abs(p.y - cy) - by + r);
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
        }
        static float Seg(Vector2 p, float ax, float ay, float bx, float by, float w)
        {
            Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by), pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - w;
        }
        static float Poly(Vector2 p, params float[] xy)
        {
            int n = xy.Length / 2;
            float d = float.MaxValue, s = 1f;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                Vector2 vi = new Vector2(xy[i * 2], xy[i * 2 + 1]), vj = new Vector2(xy[j * 2], xy[j * 2 + 1]);
                Vector2 e = vj - vi, w = p - vi;
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= vi.y, c2 = p.y < vj.y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }
        static float U(float a, float b) { return Mathf.Min(a, b); }
        static float Sub(float a, float b) { return Mathf.Max(a, -b); }

        static float Star(Vector2 p, float ro, float ri)
        {
            var pts = new float[20];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = (i % 2 == 0) ? ro : ri;
                pts[i * 2] = Mathf.Cos(a) * r; pts[i * 2 + 1] = Mathf.Sin(a) * r - 0.04f;
            }
            return Poly(p, pts);
        }

        static Sdf Shape(string id)
        {
            switch (id)
            {
                case "o2": return p => U(U(Ring(p, -0.22f, -0.2f, 0.42f, 0.1f), Ring(p, 0.45f, 0.32f, 0.26f, 0.09f)), Ring(p, 0.02f, 0.7f, 0.16f, 0.08f));
                case "power": return p => Poly(p, 0.18f, 0.95f, -0.55f, -0.08f, -0.06f, -0.08f, -0.22f, -0.95f, 0.56f, 0.14f, 0.06f, 0.14f);
                case "rad": return p =>
                {
                    float r = p.magnitude, ang = Mathf.Atan2(p.y, p.x), best = Circ(p, 0, 0, 0.17f);
                    for (int k = 0; k < 3; k++)
                    {
                        float c = Mathf.PI / 2f + k * 2f * Mathf.PI / 3f;
                        float da = Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, c * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                        float wedge = (da - 0.52f) * Mathf.Max(r, 0.25f);
                        float band = Mathf.Abs(r - 0.6f) - 0.3f;
                        best = Mathf.Min(best, Mathf.Max(wedge, band));
                    }
                    return best;
                };
                case "scan": return p => U(U(Ring(p, 0, 0, 0.58f, 0.09f), Circ(p, 0, 0, 0.15f)),
                    U(U(Seg(p, 0, 0.62f, 0, 0.95f, 0.08f), Seg(p, 0, -0.62f, 0, -0.95f, 0.08f)), U(Seg(p, 0.62f, 0, 0.95f, 0, 0.08f), Seg(p, -0.62f, 0, -0.95f, 0, 0.08f))));
                case "jump": return p => Poly(p, 0f, 0.92f, 0.78f, 0.08f, 0.3f, 0.08f, 0.3f, -0.82f, -0.3f, -0.82f, -0.3f, 0.08f, -0.78f, 0.08f);
                case "pause": return p => U(Box(p, -0.32f, 0, 0.16f, 0.62f, 0.08f), Box(p, 0.32f, 0, 0.16f, 0.62f, 0.08f));
                case "play": return p => Poly(p, -0.45f, -0.72f, -0.45f, 0.72f, 0.78f, 0f);
                case "star": return p => Star(p, 0.96f, 0.42f);
                case "check": return p => U(Seg(p, -0.62f, 0.02f, -0.18f, -0.45f, 0.14f), Seg(p, -0.18f, -0.45f, 0.66f, 0.52f, 0.14f));
                case "close": return p => U(Seg(p, -0.58f, -0.58f, 0.58f, 0.58f, 0.13f), Seg(p, -0.58f, 0.58f, 0.58f, -0.58f, 0.13f));
                case "map": return p =>
                {
                    float planet = Circ(p, 0, 0, 0.42f);
                    float c = Mathf.Cos(0.35f), s = Mathf.Sin(0.35f);
                    Vector2 q = new Vector2(p.x * c + p.y * s, (-p.x * s + p.y * c) * 3.2f);
                    float ring = Mathf.Abs(q.magnitude - 0.82f) - 0.14f;
                    ring = Mathf.Max(ring, -(Circ(p, 0, 0, 0.52f)) * (q.y > 0 ? 1f : -1f));
                    return U(planet, ring);
                };
                case "home": return p => Sub(U(Poly(p, -0.85f, 0.05f, 0f, 0.85f, 0.85f, 0.05f), Box(p, 0, -0.38f, 0.62f, 0.48f, 0.06f)), Box(p, 0, -0.5f, 0.18f, 0.36f, 0.05f));
                case "shield": return p => Poly(p, 0f, 0.92f, 0.78f, 0.62f, 0.7f, -0.05f, 0f, -0.95f, -0.7f, -0.05f, -0.78f, 0.62f);
                case "lamp": return p => U(Circ(p, 0, 0.25f, 0.55f), Box(p, 0, -0.55f, 0.26f, 0.28f, 0.06f));
                case "book": return p => U(Poly(p, -0.92f, -0.62f, -0.92f, 0.72f, -0.06f, 0.55f, -0.06f, -0.78f), Poly(p, 0.06f, -0.78f, 0.06f, 0.55f, 0.92f, 0.72f, 0.92f, -0.62f));
                case "globe": return p =>
                {
                    float d = Ring(p, 0, 0, 0.8f, 0.08f);
                    d = U(d, Seg(p, -0.8f, 0, 0.8f, 0, 0.07f));
                    Vector2 q = new Vector2(p.x * 2.3f, p.y);
                    d = U(d, Mathf.Max(Mathf.Abs(q.magnitude - 0.8f) - 0.12f, Mathf.Abs(p.y) - 0.8f));
                    return d;
                };
                case "sound": return p => U(Poly(p, -0.85f, -0.3f, -0.85f, 0.3f, -0.45f, 0.3f, 0.05f, 0.75f, 0.05f, -0.75f, -0.45f, -0.3f),
                    Mathf.Max(Ring(p, 0.05f, 0, 0.62f, 0.08f), -p.x + 0.35f));
                case "mute": return p => U(Poly(p, -0.85f, -0.3f, -0.85f, 0.3f, -0.45f, 0.3f, 0.05f, 0.75f, 0.05f, -0.75f, -0.45f, -0.3f),
                    U(Seg(p, 0.35f, -0.35f, 0.85f, 0.35f, 0.09f), Seg(p, 0.35f, 0.35f, 0.85f, -0.35f, 0.09f)));
                case "arrow": return p => Poly(p, 0f, 0.9f, 0.6f, -0.6f, 0f, -0.25f, -0.6f, -0.6f);
                case "rocket": return p => U(U(Poly(p, 0f, 0.95f, 0.3f, 0.45f, 0.3f, -0.45f, -0.3f, -0.45f, -0.3f, 0.45f),
                    U(Poly(p, 0.3f, -0.05f, 0.62f, -0.5f, 0.62f, -0.75f, 0.3f, -0.45f), Poly(p, -0.3f, -0.05f, -0.62f, -0.5f, -0.62f, -0.75f, -0.3f, -0.45f))),
                    Poly(p, -0.16f, -0.5f, 0.16f, -0.5f, 0f, -0.95f));
                case "info": return p => U(Ring(p, 0, 0, 0.82f, 0.09f), U(Circ(p, 0, 0.4f, 0.11f), Box(p, 0, -0.2f, 0.09f, 0.34f, 0.04f)));
                case "thermo": return p => U(Circ(p, 0, -0.55f, 0.3f), Box(p, 0, 0.15f, 0.14f, 0.75f, 0.14f));
                case "clock": return p => U(Ring(p, 0, 0, 0.8f, 0.09f), U(Seg(p, 0, 0, 0, 0.5f, 0.08f), Seg(p, 0, 0, 0.38f, -0.1f, 0.08f)));
                case "lock": return p => U(Box(p, 0, -0.32f, 0.62f, 0.5f, 0.1f), Mathf.Max(Ring(p, 0, 0.25f, 0.38f, 0.1f), -p.y + 0.2f));
                case "back": return p => Poly(p, -0.85f, 0f, -0.1f, 0.72f, -0.1f, 0.28f, 0.85f, 0.28f, 0.85f, -0.28f, -0.1f, -0.28f, -0.1f, -0.72f);
                case "next": return p => Poly(p, 0.85f, 0f, 0.1f, 0.72f, 0.1f, 0.28f, -0.85f, 0.28f, -0.85f, -0.28f, 0.1f, -0.28f, 0.1f, -0.72f);
                case "refresh": return p =>
                {
                    float d = Ring(p, 0, 0, 0.62f, 0.12f);
                    d = Mathf.Max(d, -(Poly(p, 0f, 0f, 1f, 1f, 1f, 0.1f)));
                    return U(d, Poly(p, 0.45f, 0.95f, 0.95f, 0.4f, 0.35f, 0.3f));
                };
                case "wing": return p => Poly(p, -0.95f, 0.1f, -0.2f, 0.55f, 0f, 0.2f, 0.2f, 0.55f, 0.95f, 0.1f, 0.3f, -0.05f, 0f, -0.35f, -0.3f, -0.05f);
                case "question": return p => U(Mathf.Max(Ring(p, 0, 0.35f, 0.38f, 0.12f), -(p.y - 0.25f) - (p.x < 0 ? 0.0f : 1f)),
                    U(Seg(p, 0.2f, 0.05f, 0f, -0.25f, 0.12f), Circ(p, 0, -0.68f, 0.13f)));
                case "radio": return p => U(U(Box(p, 0, -0.5f, 0.12f, 0.45f, 0.05f), Circ(p, 0, 0.12f, 0.16f)),
                    U(Mathf.Max(Ring(p, 0, 0.12f, 0.45f, 0.08f), -p.y + 0.12f), Mathf.Max(Ring(p, 0, 0.12f, 0.78f, 0.08f), -p.y + 0.12f)));
                case "drop": return p => U(Circ(p, 0, -0.25f, 0.5f), Poly(p, 0f, 0.95f, 0.46f, -0.05f, -0.46f, -0.05f));
                case "dot": return p => Circ(p, 0, 0, 0.5f);
                default: return p => Circ(p, 0, 0, 0.6f);
            }
        }
    }
}
