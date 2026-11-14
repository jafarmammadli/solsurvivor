using System.Collections.Generic;
using UnityEngine;

namespace AstroScout
{
    public class Crater { public Vector2 c; public float r, depth, rim = 0.35f; }
    public class Bump { public Vector2 c; public float r, h; }
    public class FlatZone { public Vector2 c; public float r, edge, h; }
    public class Pit { public Vector2 c; public float r, depth; public Vector2 rampDir; public float rampW = 3.2f, rampLen = 12f; }
    public class Ridge { public Vector2 a, b; public float w, h; }
    public class Lake { public Vector2 c; public float r, depth; }
    public class Fan { public Vector2 c, dir; public float len, h, step = 1.1f; }

    // Height field for one world. Heights are baked into a grid; the mesh and all height
    // queries use the same triangles, so feet always touch the ground exactly.
    public class Land
    {
        public float Size = 280f;
        public int N = 128;
        public int seed;
        public float noiseAmp = 1.2f, noiseScale = 0.022f, detailAmp = 0.3f;
        public float duneAmp; public Vector2 duneDir = new Vector2(1, 0.3f); public float duneLen = 24f;
        public float seaLevel = -999f;

        public readonly List<Crater> craters = new List<Crater>();
        public readonly List<Bump> bumps = new List<Bump>();
        public readonly List<FlatZone> flats = new List<FlatZone>();
        public readonly List<Pit> pits = new List<Pit>();
        public readonly List<Ridge> ridges = new List<Ridge>();
        public readonly List<Lake> lakes = new List<Lake>();
        public readonly List<Fan> fans = new List<Fan>();

        public float[] H;
        public float Half { get { return Size * 0.5f; } }
        public float Cell { get { return Size / N; } }

        static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        public float RawBase(float x, float z)
        {
            float h = (Noise.Fbm2(x * noiseScale, z * noiseScale, 4, seed) - 0.5f) * 2f * noiseAmp;
            h += (Noise.Fbm2(x * 0.11f, z * 0.11f, 2, seed + 5) - 0.5f) * detailAmp;
            var p = new Vector2(x, z);
            if (duneAmp > 0f)
            {
                float ph = Vector2.Dot(p, duneDir.normalized) / duneLen * Mathf.PI * 2f + Noise.Perlin(x * 0.015f, z * 0.015f, seed + 9) * 5f;
                float s = 0.5f + 0.5f * Mathf.Sin(ph);
                h += duneAmp * s * s * (0.55f + 0.45f * Noise.Perlin(x * 0.01f, z * 0.01f, seed + 3));
            }
            for (int i = 0; i < bumps.Count; i++)
            {
                var b = bumps[i]; float d = (p - b.c).magnitude / b.r;
                if (d < 3f) h += b.h * Mathf.Exp(-d * d);
            }
            for (int i = 0; i < craters.Count; i++)
            {
                var c = craters[i]; float d = (p - c.c).magnitude / c.r;
                if (d > 2.2f) continue;
                if (d < 1f) h += c.depth * (d * d - 1f);
                float rr = (d - 1f) / 0.28f;
                h += c.depth * c.rim * Mathf.Exp(-rr * rr);
            }
            for (int i = 0; i < ridges.Count; i++)
            {
                var r = ridges[i];
                Vector2 ab = r.b - r.a, ap = p - r.a;
                float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
                float d = (ap - ab * t).magnitude;
                if (d > r.w * 3.5f) continue;
                float a = (d - r.w) / (r.w * 0.55f), c2 = d / (r.w * 0.35f);
                h += r.h * Mathf.Exp(-a * a) - r.h * 0.75f * Mathf.Exp(-c2 * c2);
            }
            for (int i = 0; i < fans.Count; i++)
            {
                var f = fans[i]; Vector2 q = p - f.c; float d = q.magnitude;
                if (d > f.len) continue;
                float ang = Vector2.Angle(f.dir, q);
                float side = d < 3f ? 1f : 1f - SS(45f, 70f, ang);
                float prof = f.h * (1f - Mathf.Pow(d / f.len, 1.4f)) * side;
                if (prof <= 0f) continue;
                float k = prof / f.step, fl = Mathf.Floor(k);
                h += f.step * (fl + SS(0.72f, 1f, k - fl));
            }
            for (int i = 0; i < lakes.Count; i++)
            {
                var lk = lakes[i]; Vector2 q = p - lk.c;
                float ang = Mathf.Atan2(q.y, q.x);
                float rr = lk.r * (1f + 0.22f * (Noise.Perlin(Mathf.Cos(ang) * 1.6f + 3f, Mathf.Sin(ang) * 1.6f + 3f, seed + 21) - 0.5f) * 2f);
                float d = q.magnitude / rr;
                if (d > 1.7f) continue;
                float bed = seaLevel - 0.35f - lk.depth * (1f - SS(0.55f, 1f, d));
                float w = 1f - SS(1.0f, 1.65f, d);
                h = Mathf.Lerp(h, Mathf.Min(h, bed), w);
            }
            for (int i = 0; i < pits.Count; i++)
            {
                var pt = pits[i]; Vector2 q = p - pt.c; float d = q.magnitude;
                if (d > pt.r + pt.rampLen + 4f) continue;
                float pit = -pt.depth * (1f - SS(pt.r * 0.72f, pt.r, d));
                Vector2 rd = pt.rampDir.normalized, perp = new Vector2(-rd.y, rd.x);
                float along = Vector2.Dot(q, rd), across = Mathf.Abs(Vector2.Dot(q, perp));
                float carve = pit;
                if (along > pt.r * 0.4f)
                {
                    float t = Mathf.Clamp01((along - pt.r * 0.4f) / (pt.r * 0.6f + pt.rampLen));
                    float ramp = -pt.depth * (1f - t);
                    float wa = 1f - SS(pt.rampW * 0.65f, pt.rampW, across);
                    carve = Mathf.Lerp(pit, Mathf.Min(0f, ramp), wa);
                    if (wa > 0.01f) carve = Mathf.Lerp(pit, ramp, wa);
                }
                h += carve;
            }
            return h;
        }

        public float Raw(float x, float z)
        {
            float h = RawBase(x, z);
            var p = new Vector2(x, z);
            for (int i = 0; i < flats.Count; i++)
            {
                var f = flats[i]; float d = (p - f.c).magnitude;
                if (d > f.r + f.edge) continue;
                float w = 1f - SS(f.r, f.r + f.edge, d);
                h = Mathf.Lerp(h, f.h, w);
            }
            return h;
        }

        public void AddFlat(Vector2 c, float r, float edge)
        {
            flats.Add(new FlatZone { c = c, r = r, edge = edge, h = RawBase(c.x, c.y) });
        }

        public void Bake()
        {
            int n1 = N + 1; H = new float[n1 * n1];
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                    H[j * n1 + i] = Raw(-Half + i * Cell, -Half + j * Cell);
        }

        float G(int i, int j) { i = Mathf.Clamp(i, 0, N); j = Mathf.Clamp(j, 0, N); return H[j * (N + 1) + i]; }

        public float Height(float x, float z)
        {
            float fx = (x + Half) / Cell, fz = (z + Half) / Cell;
            fx = Mathf.Clamp(fx, 0f, N - 0.0001f); fz = Mathf.Clamp(fz, 0f, N - 0.0001f);
            int i = (int)fx, j = (int)fz; float tx = fx - i, tz = fz - j;
            float h00 = G(i, j), h10 = G(i + 1, j), h01 = G(i, j + 1), h11 = G(i + 1, j + 1);
            if (tx >= tz) return h00 + (h10 - h00) * tx + (h11 - h10) * tz;
            return h00 + (h01 - h00) * tz + (h11 - h01) * tx;
        }

        public Vector3 Normal(float x, float z)
        {
            float e = Cell * 0.5f;
            float hl = Height(x - e, z), hr = Height(x + e, z), hd = Height(x, z - e), hu = Height(x, z + e);
            return new Vector3(hl - hr, 2f * e, hd - hu).normalized;
        }

        public bool InLake(float x, float z) { return seaLevel > -900f && Height(x, z) < seaLevel - 0.08f; }

        public Mesh BuildMesh()
        {
            var v = new List<Vector3>(N * N * 6); var uv = new List<Vector2>(N * N * 6); var t = new List<int>(N * N * 6);
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    float x0 = -Half + i * Cell, z0 = -Half + j * Cell, x1 = x0 + Cell, z1 = z0 + Cell;
                    var a = new Vector3(x0, G(i, j), z0); var b = new Vector3(x0, G(i, j + 1), z1);
                    var c = new Vector3(x1, G(i + 1, j + 1), z1); var d = new Vector3(x1, G(i + 1, j), z0);
                    // triangles (a,b,c) and (a,c,d) share the diagonal a-c (matches Height())
                    AddV(v, uv, t, a); AddV(v, uv, t, b); AddV(v, uv, t, c);
                    AddV(v, uv, t, a); AddV(v, uv, t, c); AddV(v, uv, t, d);
                }
            return MeshKit.Build(v, t, uv);
        }

        void AddV(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 p)
        {
            t.Add(v.Count); v.Add(p); uv.Add(new Vector2(p.x / Size + 0.5f, p.z / Size + 0.5f));
        }

        // Texture painted from a per-world color function: (x, z, height, normal) -> color.
        // Painted in parallel: colorAt must be pure (read-only land/def data, no Unity objects).
        public Texture2D BuildTexture(int res, System.Func<float, float, float, Vector3, Color> colorAt)
        {
            return Gfx.TexParallel(res, res, (px, py) =>
            {
                float x = -Half + (px + 0.5f) / res * Size, z = -Half + (py + 0.5f) / res * Size;
                float h = Height(x, z);
                return colorAt(x, z, h, Normal(x, z));
            }, true, TextureWrapMode.Clamp);
        }

        // Distance-to-feature helpers used by the painters.
        public float CraterMask(float x, float z, out float rimMask)
        {
            float inside = 0f; rimMask = 0f; var p = new Vector2(x, z);
            foreach (var c in craters)
            {
                float d = (p - c.c).magnitude / c.r;
                if (d > 1.6f) continue;   // rim term < 2e-5 beyond here; called per pixel when painting
                if (d < 1f) inside = Mathf.Max(inside, (1f - d) * Mathf.Clamp01(c.depth / 2f));
                float rr = (d - 1f) / 0.18f; rimMask = Mathf.Max(rimMask, Mathf.Exp(-rr * rr) * Mathf.Clamp01(c.depth / 2f));
            }
            return inside;
        }

        public float RidgeDist(float x, float z)
        {
            float best = 9999f; var p = new Vector2(x, z);
            foreach (var r in ridges)
            {
                Vector2 ab = r.b - r.a, ap = p - r.a;
                float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (ap - ab * t).magnitude / r.w);
            }
            return best;
        }
    }
}
