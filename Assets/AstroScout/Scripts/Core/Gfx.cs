using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AstroScout
{
    // ------------------------------------------------------------------ noise
    public static class Noise
    {
        static float Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)x * 0x85EBCA6Bu; h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0xC2B2AE35u; h = (h << 17) | (h >> 15);
                h ^= (uint)z * 0x27D4EB2Fu;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        static float S(float t) { return t * t * (3f - 2f * t); }

        public static float Value3(float x, float y, float z, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), iz = Mathf.FloorToInt(z);
            float fx = S(x - ix), fy = S(y - iy), fz = S(z - iz);
            float a = Mathf.Lerp(Hash(ix, iy, iz, seed), Hash(ix + 1, iy, iz, seed), fx);
            float b = Mathf.Lerp(Hash(ix, iy + 1, iz, seed), Hash(ix + 1, iy + 1, iz, seed), fx);
            float c = Mathf.Lerp(Hash(ix, iy, iz + 1, seed), Hash(ix + 1, iy, iz + 1, seed), fx);
            float d = Mathf.Lerp(Hash(ix, iy + 1, iz + 1, seed), Hash(ix + 1, iy + 1, iz + 1, seed), fx);
            return Mathf.Lerp(Mathf.Lerp(a, b, fy), Mathf.Lerp(c, d, fy), fz);
        }

        public static float Fbm3(Vector3 p, int oct, int seed)
        {
            float amp = 0.5f, sum = 0f, norm = 0f;
            for (int i = 0; i < oct; i++)
            {
                sum += amp * Value3(p.x, p.y, p.z, seed + i * 31);
                norm += amp; p *= 2.03f; amp *= 0.5f;
            }
            return sum / norm;
        }

        public static float Perlin(float x, float y, int seed)
        {
            float ox = (seed * 12.9898f) % 913f + 100f, oy = (seed * 78.233f) % 717f + 100f;
            return Mathf.PerlinNoise(x + ox, y + oy);
        }

        public static float Fbm2(float x, float y, int oct, int seed)
        {
            float amp = 0.5f, sum = 0f, norm = 0f;
            for (int i = 0; i < oct; i++)
            {
                sum += amp * Perlin(x, y, seed + i * 17);
                norm += amp; x *= 2.01f; y *= 2.01f; amp *= 0.5f;
            }
            return sum / norm;
        }

        public static float Hash01(int a, int b) { return Hash(a, b, 7, 1234); }
    }

    // --------------------------------------------------------- seeded random
    public class Rand
    {
        uint s;
        public Rand(int seed) { s = (uint)seed * 2654435761u + 1u; if (s == 0) s = 1; }
        public float F()
        {
            unchecked { s ^= s << 13; s ^= s >> 17; s ^= s << 5; }
            return (s & 0xFFFFFF) / 16777216f;
        }
        public float R(float a, float b) { return a + (b - a) * F(); }
        public int I(int a, int b) { return a + Mathf.Min(b - a - 1, (int)(F() * (b - a))); }
        public Vector2 InCircle(float r) { float a = F() * Mathf.PI * 2f, d = Mathf.Sqrt(F()) * r; return new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d); }
        public Vector3 OnSphere() { float z = R(-1f, 1f), a = F() * Mathf.PI * 2f, r = Mathf.Sqrt(1f - z * z); return new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a)); }
    }

    // ------------------------------------------------------------ mesh kit
    public static class MeshKit
    {
        public static Mesh Build(List<Vector3> v, List<int> t, List<Vector2> uv = null, List<Color> c = null, List<Vector3> n = null)
        {
            var m = new Mesh();
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            if (uv != null) m.SetUVs(0, uv);
            if (c != null) m.SetColors(c);
            m.SetTriangles(t, 0);
            if (n != null) m.SetNormals(n); else m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // Adds triangle (a,b,c) so that its front face points along 'outward'.
        public static void Tri(List<int> t, List<Vector3> v, int a, int b, int c, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(n, outward) >= 0) { t.Add(a); t.Add(b); t.Add(c); }
            else { t.Add(a); t.Add(c); t.Add(b); }
        }

        // Turns any mesh into flat-shaded (one normal per triangle).
        public static Mesh Flat(List<Vector3> v, List<int> t, List<Color> c = null)
        {
            var nv = new List<Vector3>(t.Count); var nt = new List<int>(t.Count); var nc = c != null ? new List<Color>(t.Count) : null;
            for (int i = 0; i < t.Count; i++) { nv.Add(v[t[i]]); nt.Add(i); if (nc != null) nc.Add(c[t[i]]); }
            return Build(nv, nt, null, nc);
        }

        static List<Vector3> icoV; static List<int> icoT;
        static void Ico(int subdiv, out List<Vector3> v, out List<int> t)
        {
            float p = (1f + Mathf.Sqrt(5f)) / 2f;
            v = new List<Vector3> {
                new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
                new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
                new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1) };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int s = 0; s < subdiv; s++)
            {
                var cache = new Dictionary<long, int>(); var nf = new List<int>();
                System.Func<int, int, int> mid = null;
                var vv = v;
                mid = (a, b) =>
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    int idx;
                    if (cache.TryGetValue(key, out idx)) return idx;
                    vv.Add(((vv[a] + vv[b]) * 0.5f).normalized); idx = vv.Count - 1; cache[key] = idx; return idx;
                };
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = mid(a, b), bc = mid(b, c), ca = mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            var tt = new List<int>();
            for (int i = 0; i < f.Count; i += 3) Tri(tt, v, f[i], f[i + 1], f[i + 2], v[f[i]] + v[f[i + 1]] + v[f[i + 2]]);
            t = tt;
        }

        // Low-poly rock: jittered icosphere, flat bottom, flat shaded. Size ~1.
        public static Mesh Rock(int seed, float rough = 0.3f, int subdiv = 1)
        {
            List<Vector3> v; List<int> t; Ico(subdiv, out v, out t);
            var r = new Rand(seed);
            Vector3 stretch = new Vector3(r.R(0.8f, 1.3f), r.R(0.55f, 0.9f), r.R(0.8f, 1.3f));
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 p = v[i];
                float k = 1f + (Noise.Fbm3(p * 1.7f, 2, seed) - 0.5f) * rough * 2f + r.R(-rough, rough) * 0.4f;
                p = Vector3.Scale(p * k, stretch) * 0.5f;
                if (p.y < -0.12f) p.y = -0.12f - (p.y + 0.12f) * 0.15f;
                v[i] = p;
            }
            return Flat(v, t);
        }

        public static Mesh IcoSphere(int subdiv, bool flat)
        {
            List<Vector3> v; List<int> t; Ico(subdiv, out v, out t);
            for (int i = 0; i < v.Count; i++) v[i] *= 0.5f;
            if (flat) return Flat(v, t);
            var n = new List<Vector3>(); foreach (var p in v) n.Add(p.normalized);
            return Build(v, t, null, null, n);
        }

        // UV sphere of radius 0.5 with equirectangular UVs.
        public static Mesh Sphere(int lat, int lon)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= lat; i++)
            {
                float th = Mathf.PI * i / lat;
                for (int j = 0; j <= lon; j++)
                {
                    float ph = 2f * Mathf.PI * j / lon;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    v.Add(d * 0.5f); n.Add(d); uv.Add(new Vector2(1f - (float)j / lon, 1f - (float)i / lat));
                }
            }
            int w = lon + 1;
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i * w + j, b = (i + 1) * w + j, c = (i + 1) * w + j + 1, d = i * w + j + 1;
                    Vector3 o = v[a] + v[c];
                    // At the poles each quad collapses to one triangle: on the top row a == d (north pole), so a-c-d is
                    // the empty one; on the bottom row b == c (south pole), so a-b-c is. (These were swapped: holes at both poles.)
                    if (i != lat - 1) Tri(t, v, a, b, c, o.sqrMagnitude > 1e-6f ? o : v[c]);
                    if (i != 0) Tri(t, v, a, c, d, o.sqrMagnitude > 1e-6f ? o : v[a]);
                }
            return Build(v, t, uv, null, n);
        }

        // Flat annulus in the XZ plane, double sided. uv.x = 0 inner .. 1 outer.
        public static Mesh Ring(float inner, float outer, int seg)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = 2f * Mathf.PI * i / seg; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * inner); uv.Add(new Vector2(0, (float)i / seg));
                v.Add(d * outer); uv.Add(new Vector2(1, (float)i / seg));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2, b = a + 1, c = a + 3, d = a + 2;
                Tri(t, v, a, b, c, Vector3.up); Tri(t, v, a, c, d, Vector3.up);
                Tri(t, v, a, c, b, Vector3.down); Tri(t, v, a, d, c, Vector3.down);
            }
            var n = new List<Vector3>(); for (int i = 0; i < v.Count; i++) n.Add(Vector3.up);
            return Build(v, t, uv, null, n);
        }

        public static Mesh Torus(float R, float r, int seg, int side)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = 2f * Mathf.PI * i / seg; var c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j <= side; j++)
                {
                    float b = 2f * Mathf.PI * j / side;
                    var dir = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    v.Add(c * R + dir * r); n.Add(dir);
                }
            }
            int w = side + 1;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = i * w + j, b = (i + 1) * w + j, c = (i + 1) * w + j + 1, d = i * w + j + 1;
                    Tri(t, v, a, b, c, n[a] + n[c]); Tri(t, v, a, c, d, n[a] + n[c]);
                }
            return Build(v, t, null, null, n);
        }

        // Frustum / cylinder along Y from y=0 to y=h.
        public static Mesh Cylinder(float rBottom, float rTop, float h, int seg, bool capBottom, bool capTop, bool flat = false)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int i = 0; i <= seg; i++)
            {
                float a = 2f * Mathf.PI * i / seg; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * rBottom); uv.Add(new Vector2((float)i / seg, 0));
                v.Add(d * rTop + Vector3.up * h); uv.Add(new Vector2((float)i / seg, 1));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2, b = a + 1, c = a + 3, d = a + 2;
                Vector3 o = (v[a] + v[c]); o.y = 0;
                Tri(t, v, a, b, c, o); Tri(t, v, a, c, d, o);
            }
            if (capBottom && rBottom > 0.0001f)
            {
                int ci = v.Count; v.Add(Vector3.zero); uv.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i < seg; i++) Tri(t, v, ci, i * 2, (i + 1) * 2, Vector3.down);
            }
            if (capTop && rTop > 0.0001f)
            {
                int ci = v.Count; v.Add(Vector3.up * h); uv.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i < seg; i++) Tri(t, v, ci, i * 2 + 1, (i + 1) * 2 + 1, Vector3.up);
            }
            if (flat) return Flat(v, t);
            return Build(v, t, uv);
        }

        public static Mesh Cone(float r, float h, int seg) { return Cylinder(r, 0.0001f, h, seg, true, false, true); }

        public static Mesh Octahedron(float r)
        {
            var v = new List<Vector3> { Vector3.up * r * 1.4f, Vector3.down * r * 1.4f, Vector3.right * r, Vector3.left * r, Vector3.forward * r, Vector3.back * r };
            var t = new List<int>();
            int[] ring = { 2, 4, 3, 5 };
            for (int i = 0; i < 4; i++)
            {
                int a = ring[i], b = ring[(i + 1) % 4];
                Tri(t, v, 0, a, b, v[0] + v[a] + v[b]); Tri(t, v, 1, a, b, v[1] + v[a] + v[b]);
            }
            return Flat(v, t);
        }

        public static Mesh Disc(float r, int seg)
        {
            var v = new List<Vector3> { Vector3.zero }; var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) }; var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = 2f * Mathf.PI * i / seg; v.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
                uv.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }
            for (int i = 1; i <= seg; i++) Tri(t, v, 0, i, i + 1, Vector3.up);
            return Build(v, t, uv);
        }

        // Quad in XY plane, facing -Z (towards a default camera), centered, size 1.
        public static Mesh Quad()
        {
            var v = new List<Vector3> { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
            var uv = new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            var t = new List<int>(); Tri(t, v, 0, 1, 2, Vector3.back); Tri(t, v, 0, 2, 3, Vector3.back);
            return Build(v, t, uv);
        }

        // Star field: small quads on a sphere, facing the center. Vertex color = brightness.
        public static Mesh Stars(int count, float radius, int seed, float size)
        {
            var r = new Rand(seed);
            var v = new List<Vector3>(); var t = new List<int>(); var c = new List<Color>(); var uv = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                Vector3 d = r.OnSphere();
                if (d.y < -0.15f) d.y = -d.y;
                Vector3 p = d * radius;
                Vector3 right = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 up = Vector3.Cross(right, d).normalized;
                float s = size * r.R(0.5f, 1.6f) * (r.F() < 0.04f ? 2.2f : 1f);
                int b = v.Count;
                v.Add(p - right * s - up * s); v.Add(p - right * s + up * s); v.Add(p + right * s + up * s); v.Add(p + right * s - up * s);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                float k = r.R(0.35f, 1f); float tint = r.F();
                Color col = tint < 0.15f ? new Color(1f, 0.85f, 0.7f) : tint > 0.85f ? new Color(0.75f, 0.85f, 1f) : Color.white;
                col *= k; col.a = 1;
                for (int q = 0; q < 4; q++) c.Add(col);
                Tri(t, v, b, b + 1, b + 2, -d); Tri(t, v, b, b + 2, b + 3, -d);
            }
            return Build(v, t, uv, c);
        }
    }

    // --------------------------------------------------------------- graphics
    public enum Blend { Opaque, Alpha, Add }

    public static class Gfx
    {
        public static Material LitTemplate, EmissiveTemplate;
        static Shader unlit, sky, holo;
        public static bool Ready;
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

        public static void Init()
        {
            if (Ready) return;
            // Shipped asset first: a primitive's default material is not in Player builds (everything Lit turned pink).
            var lit = Resources.Load<Material>("AstroMats/Lit");
            if (lit != null && lit.shader != null && lit.shader.isSupported) LitTemplate = lit;
            else
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                LitTemplate = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
                Object.Destroy(tmp);
            }
            var em = Resources.Load<Material>("AstroMats/LitEmissive");
            EmissiveTemplate = em != null ? em : LitTemplate;
            unlit = FindShader("AstroScout/Unlit", "AstroMats/Unlit");
            sky = FindShader("AstroScout/Sky", "AstroMats/Sky");
            holo = FindShader("AstroScout/Hologram", "AstroMats/Hologram");
            Ready = true;
        }

        static Shader FindShader(string name, string resMat)
        {
            var m = Resources.Load<Material>(resMat);
            if (m != null && m.shader != null && m.shader.isSupported) return m.shader;
            var s = Shader.Find(name);
            if (s != null && s.isSupported) return s;
            Debug.LogWarning("[AstroScout] shader missing: " + name);
            return null;
        }

        public static Material Lit(Color c, float smooth = 0.2f, float metal = 0f)
        {
            var m = new Material(LitTemplate);
            SetBase(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            return m;
        }

        public static Material LitTex(Texture tex, Color tint, float smooth = 0.1f)
        {
            var m = Lit(tint, smooth);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            return m;
        }

        public static Material Emissive(Color baseColor, Color glow, float intensity = 1f)
        {
            var m = new Material(EmissiveTemplate);
            SetBase(m, baseColor);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.4f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            SetGlow(m, glow, intensity);
            return m;
        }

        public static void SetGlow(Material m, Color glow, float intensity)
        {
            if (m == null) return;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", glow * intensity);
        }

        public static void SetBase(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static Material Unlit(Color c, Blend blend = Blend.Opaque, Texture tex = null, int fog = 1, bool vcol = false, int queueOffset = 0, CullMode cull = CullMode.Back)
        {
            if (unlit == null)
            {
                // fallback: lit material with emission so it still shows something sensible
                var f = Emissive(c, c, 1f);
                if (tex != null && f.HasProperty("_BaseMap")) f.SetTexture("_BaseMap", tex);
                return f;
            }
            var m = new Material(unlit);
            m.SetColor("_BaseColor", c);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Fog", fog);
            m.SetFloat("_VCol", vcol ? 1f : 0f);
            m.SetFloat("_Cull", (float)cull);
            switch (blend)
            {
                case Blend.Opaque:
                    m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    m.SetFloat("_ZWrite", 1f); m.renderQueue = 2000 + queueOffset; m.SetOverrideTag("RenderType", "Opaque");
                    break;
                case Blend.Alpha:
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0f); m.renderQueue = 3000 + queueOffset; m.SetOverrideTag("RenderType", "Transparent");
                    break;
                case Blend.Add:
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
                    m.SetFloat("_ZWrite", 0f); m.renderQueue = 3000 + queueOffset; m.SetOverrideTag("RenderType", "Transparent");
                    break;
            }
            return m;
        }

        public static Material Hologram(Color c, float intensity = 1.5f, float lines = 18f)
        {
            if (holo == null) return Unlit(c * 0.6f, Blend.Add, null, 2);
            var m = new Material(holo);
            m.SetColor("_BaseColor", c); m.SetFloat("_Intensity", intensity); m.SetFloat("_LineDensity", lines); m.SetFloat("_Alpha", 1f);
            return m;
        }

        public static Material Sky(Color top, Color horizon, Color bottom, Vector3 sunDir, Color glow, float glowStrength, float exp)
        {
            if (sky == null) return null;
            var m = new Material(sky);
            m.SetColor("_Top", top); m.SetColor("_Horizon", horizon); m.SetColor("_Bottom", bottom);
            m.SetVector("_SunDir", sunDir.normalized); m.SetColor("_GlowColor", glow); m.SetFloat("_SunGlow", glowStrength); m.SetFloat("_Exp", exp);
            return m;
        }

        // Small cubemap of the same sky gradient (+ horizon haze) for reflections on glossy surfaces.
        // DynamicGI.UpdateEnvironment only refreshes ambient light, so without this, ice and the
        // Titan sea reflect Unity's default blue-grey sky.
        public static Cubemap SkyCube(Color top, Color horizon, Color bottom, float exp, Color haze, float hazeK, int size = 32)
        {
            var cube = new Cubemap(size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                        Vector3 d;
                        switch ((CubemapFace)f)
                        {
                            case CubemapFace.PositiveX: d = new Vector3(1f, -v, -u); break;
                            case CubemapFace.NegativeX: d = new Vector3(-1f, -v, u); break;
                            case CubemapFace.PositiveY: d = new Vector3(u, 1f, v); break;
                            case CubemapFace.NegativeY: d = new Vector3(u, -1f, -v); break;
                            case CubemapFace.PositiveZ: d = new Vector3(u, -v, 1f); break;
                            default: d = new Vector3(-u, -v, -1f); break;
                        }
                        float dy = d.normalized.y;
                        Color c = dy >= 0f ? Color.Lerp(horizon, top, Mathf.Pow(dy, exp)) : Color.Lerp(horizon, bottom, Mathf.Clamp01(-dy * 6f));
                        c = Color.Lerp(c, haze, hazeK * Mathf.Exp(-Mathf.Abs(dy) * 9f));
                        c.a = 1f;
                        px[y * size + x] = c;
                    }
                cube.SetPixels(px, (CubemapFace)f);
            }
            cube.Apply(true, true);
            return cube;
        }

        // ---------------------------------------------------------- objects
        public static GameObject Obj(string name, Transform parent, Vector3 localPos)
        {
            var g = new GameObject(name);
            if (parent != null) g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            return g;
        }

        public static GameObject MeshObj(string name, Mesh mesh, Material mat, Transform parent, Vector3 pos, Vector3 scale, bool castShadows = true, bool receiveShadows = true)
        {
            var g = Obj(name, parent, pos);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = receiveShadows;
            return g;
        }

        public static GameObject Prim(PrimitiveType type, Material mat, Transform parent, Vector3 pos, Vector3 scale, bool castShadows = true)
        {
            var g = GameObject.CreatePrimitive(type);
            var col = g.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            if (parent != null) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return g;
        }

        // Thin bar between two local points.
        public static GameObject Bar(Vector3 a, Vector3 b, float thick, Material mat, Transform parent, bool castShadows = true)
        {
            var g = Prim(PrimitiveType.Cube, mat, parent, (a + b) * 0.5f, new Vector3(thick, thick, Vector3.Distance(a, b)), castShadows);
            if ((b - a).sqrMagnitude > 1e-6f) g.transform.localRotation = Quaternion.LookRotation(b - a);
            return g;
        }

        public static GameObject Rod(Vector3 a, Vector3 b, float radius, Material mat, Transform parent, bool castShadows = true)
        {
            var g = Prim(PrimitiveType.Cylinder, mat, parent, (a + b) * 0.5f, new Vector3(radius * 2f, Vector3.Distance(a, b) * 0.5f, radius * 2f), castShadows);
            if ((b - a).sqrMagnitude > 1e-6f) g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            return g;
        }

        // ---------------------------------------------------------- textures
        public static Texture2D Tex(int w, int h, System.Func<int, int, Color> f, bool mip = true, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mip);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels32(px);
            t.wrapMode = wrap; t.filterMode = FilterMode.Bilinear; t.anisoLevel = 4;
            t.Apply(mip, false);
            return t;
        }

        // Same as Tex, but rows are painted on all CPU cores (world load hitch: the terrain paint is ~75% of it).
        // f must be a pure function: no Unity object access, no shared writes.
        public static Texture2D TexParallel(int w, int h, System.Func<int, int, Color> f, bool mip = true, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer) return Tex(w, h, f, mip, wrap);   // no threads on the web
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mip);
            var px = new Color32[w * h];
            System.Threading.Tasks.Parallel.For(0, h, y => { for (int x = 0; x < w; x++) px[y * w + x] = f(x, y); });
            t.SetPixels32(px);
            t.wrapMode = wrap; t.filterMode = FilterMode.Bilinear; t.anisoLevel = 4;
            t.Apply(mip, false);
            return t;
        }

        public static Texture2D SoftDot()
        {
            Texture2D t;
            if (texCache.TryGetValue("softdot", out t) && t != null) return t;
            t = Tex(64, 64, (x, y) =>
            {
                float dx = (x + 0.5f) / 32f - 1f, dy = (y + 0.5f) / 32f - 1f; float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                return new Color(1, 1, 1, a);
            }, false);
            texCache["softdot"] = t; return t;
        }

        public static Texture2D VGrad(Color bottom, Color top, int h = 64, float power = 1f)
        {
            return Tex(4, h, (x, y) => Color.Lerp(bottom, top, Mathf.Pow(y / (h - 1f), power)), false);
        }

        public static Color Hex(string hex)
        {
            Color c; return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta;
        }

        public static Color A(Color c, float a) { c.a = a; return c; }
    }
}
