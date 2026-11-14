using System.Collections.Generic;
using UnityEngine;

namespace AstroScout
{
    // Procedural planet textures (equirectangular) for the sky and the solar-system map.
    public static class PlanetTex
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Get(string id, int w = 256)
        {
            string key = id + w;
            Texture2D t;
            if (cache.TryGetValue(key, out t) && t != null) return t;
            t = Make(id, w, w / 2);
            cache[key] = t;
            return t;
        }

        // Called per pixel, from several threads (TexParallel): parse each "#rrggbb" once, in plain C#
        // (ColorUtility is a native call and dominated the Jupiter texture build).
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Color> hex = new System.Collections.Concurrent.ConcurrentDictionary<string, Color>();
        static readonly System.Func<string, Color> parseHex = s =>
        {
            uint v = System.Convert.ToUInt32(s.Substring(s[0] == '#' ? 1 : 0, 6), 16);
            return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        };
        static Color H(string s) { return hex.GetOrAdd(s, parseHex); }

        static Texture2D Make(string id, int w, int h)
        {
            return Gfx.TexParallel(w, h, (x, y) =>   // pure per-pixel function (H is thread-safe)
            {
                float lon = (x + 0.5f) / w * Mathf.PI * 2f, lat = ((y + 0.5f) / h - 0.5f) * Mathf.PI;
                var p = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                float alat = Mathf.Abs(lat) * Mathf.Rad2Deg;
                switch (id)
                {
                    case "earth":
                        {
                            float n = Noise.Fbm3(p * 2.1f + Vector3.one * 3f, 5, 4);
                            Color c;
                            if (n > 0.52f)
                            {
                                float dry = Noise.Fbm3(p * 4f, 3, 9);
                                c = Color.Lerp(H("#3f8f46"), H("#c9a96a"), Mathf.Clamp01((dry - 0.45f) * 3f + (alat < 32f && alat > 15f ? 0.4f : 0f)));
                            }
                            else c = Color.Lerp(H("#0f3d8c"), H("#2c74c9"), Mathf.Clamp01((n - 0.3f) * 4f));
                            if (alat > 70f) c = Color.Lerp(c, Color.white, Mathf.Clamp01((alat - 70f) / 6f));
                            float cl = Noise.Fbm3(p * 3.2f + Vector3.one * 7f, 4, 13);
                            c = Color.Lerp(c, Color.white, Mathf.Clamp01((cl - 0.55f) * 4f) * 0.85f);
                            return c;
                        }
                    case "mars":
                        {
                            float n = Noise.Fbm3(p * 2.5f, 5, 21);
                            Color c = Color.Lerp(H("#7a3a22"), H("#d27a48"), Mathf.Clamp01((n - 0.35f) * 2.4f));
                            if (alat > 76f) c = Color.Lerp(c, Color.white, Mathf.Clamp01((alat - 76f) / 5f));
                            return c;
                        }
                    case "jupiter":
                        {
                            // cream zones and rust-brown belts with turbulent edges; a few thin dark belts
                            float warp = Noise.Fbm3(p * 3f, 4, 31) * 2.2f;
                            float b = Mathf.Sin(lat * 16f + warp);
                            Color c = Color.Lerp(H("#9a6440"), H("#f2e6cc"), Mathf.SmoothStep(0f, 1f, b * 0.5f + 0.5f));
                            float thin = Mathf.Sin(lat * 41f + warp * 1.6f);
                            if (thin > 0.85f) c = Color.Lerp(c, H("#6e4630"), (thin - 0.85f) * 3f);
                            if (alat > 60f) c = Color.Lerp(c, H("#8a7c70"), Mathf.Clamp01((alat - 60f) / 20f));
                            c = Color.Lerp(c, H("#c99a6a"), Mathf.Clamp01(Noise.Fbm3(p * 8f, 3, 33) - 0.4f));
                            float dlon = Mathf.DeltaAngle(lon * Mathf.Rad2Deg, 60f) / 22f, dlat = (lat * Mathf.Rad2Deg + 22f) / 7f;
                            float spot = dlon * dlon + dlat * dlat;
                            if (spot < 1f) c = Color.Lerp(c, H("#c0563a"), (1f - spot) * 0.9f);
                            return c;
                        }
                    case "saturn":
                        {
                            float b = Mathf.Sin(lat * 12f + Noise.Fbm3(p * 2f, 3, 41) * 1.2f);
                            return Color.Lerp(H("#cdb07a"), H("#f3e3b5"), b * 0.5f + 0.5f);
                        }
                    case "uranus": return Color.Lerp(H("#86d4dc"), H("#b5ecee"), Mathf.Sin(lat * 6f) * 0.25f + 0.5f);
                    case "neptune":
                        {
                            Color c = Color.Lerp(H("#2f4fc7"), H("#5b7ff0"), Mathf.Sin(lat * 9f + Noise.Fbm3(p * 3f, 3, 51)) * 0.3f + 0.5f);
                            float dl = Mathf.DeltaAngle(lon * Mathf.Rad2Deg, 200f) / 14f, dt = (lat * Mathf.Rad2Deg + 20f) / 6f;
                            if (dl * dl + dt * dt < 1f) c = Color.Lerp(c, H("#1a2a7a"), 0.7f);
                            return c;
                        }
                    case "mercury":
                        {
                            float n = Noise.Fbm3(p * 5f, 5, 61);
                            float cr = Noise.Value3(p.x * 14f, p.y * 14f, p.z * 14f, 62);
                            Color c = Color.Lerp(H("#5f5a55"), H("#b0aaa2"), n);
                            if (cr > 0.82f) c *= 0.8f;
                            return c;
                        }
                    case "venus":
                        {
                            float n = Noise.Fbm3(p * 2f + new Vector3(Mathf.Sin(lat * 5f), 0, 0), 5, 71);
                            return Color.Lerp(H("#c99e58"), H("#f2dca6"), n);
                        }
                    case "moon":
                        {
                            float n = Noise.Fbm3(p * 2.3f, 5, 81);
                            Color c = Color.Lerp(H("#6d6e72"), H("#c3c4c7"), Mathf.Clamp01((n - 0.38f) * 2.5f));
                            return c;
                        }
                    case "europa":
                        {
                            float n = Noise.Fbm3(p * 2f, 4, 91);
                            Color c = Color.Lerp(H("#d9cbb2"), H("#f4f0e8"), n);
                            float l1 = Mathf.Abs(Noise.Fbm3(p * 3.5f, 4, 92) - 0.5f);
                            float l2 = Mathf.Abs(Noise.Fbm3(p * 6f, 3, 93) - 0.5f);
                            if (l1 < 0.025f) c = Color.Lerp(c, H("#8a5034"), 0.8f);
                            if (l2 < 0.018f) c = Color.Lerp(c, H("#9c6040"), 0.6f);
                            return c;
                        }
                    case "io":
                        {
                            // sulfur yellow with orange flows and black volcano spots
                            float n = Noise.Fbm3(p * 3f, 4, 95);
                            Color c = Color.Lerp(H("#d9b23a"), H("#f4e88a"), n);
                            c = Color.Lerp(c, H("#c8642a"), Mathf.Clamp01((Noise.Fbm3(p * 5f, 3, 96) - 0.55f) * 3f));
                            if (Noise.Value3(p.x * 18f, p.y * 18f, p.z * 18f, 97) > 0.9f) c = Color.Lerp(c, H("#2a1a10"), 0.8f);
                            return c;
                        }
                    case "titan":
                        {
                            float n = Noise.Fbm3(p * 1.5f, 3, 101);
                            return Color.Lerp(H("#c47a2c"), H("#e8a85a"), n * 0.6f + Mathf.Sin(lat * 3f) * 0.1f);
                        }
                    case "sun":
                        {
                            float n = Noise.Fbm3(p * 12f, 3, 111);
                            return Color.Lerp(H("#ff9a1a"), H("#fff1a8"), n);
                        }
                }
                return Color.gray;
            }, true, TextureWrapMode.Repeat);
        }

        public static Texture2D Rings()
        {
            Texture2D t;
            if (cache.TryGetValue("rings", out t) && t != null) return t;
            t = Gfx.Tex(256, 4, (x, y) =>
            {
                float r = x / 255f;
                float a = (0.55f + 0.45f * Mathf.Sin(r * 60f) * Noise.Value3(r * 40f, 0, 0, 5)) * Mathf.Clamp01(r * 8f) * Mathf.Clamp01((1f - r) * 8f);
                if (r > 0.62f && r < 0.67f) a *= 0.1f;
                return new Color(0.95f, 0.88f, 0.72f, Mathf.Clamp01(a));
            }, false);
            cache["rings"] = t;
            return t;
        }
    }

    // Quads that always face the camera.
    public class Billboards
    {
        public readonly List<Transform> items = new List<Transform>();
        public void Face(Camera cam)
        {
            if (cam == null) return;
            Quaternion r = cam.transform.rotation;
            for (int i = 0; i < items.Count; i++) if (items[i] != null && items[i].gameObject.activeSelf) items[i].rotation = r;
        }
    }

    // Mars dust devil: a twisting translucent funnel that wanders around.
    public class DustDevil
    {
        public Transform root; Transform[] rings; Vector2 target; float speed, h;
        Rand rnd; public float cooldown;

        public DustDevil(Transform parent, Land land, int seed, Color dust)
        {
            rnd = new Rand(seed);
            root = Gfx.Obj("Dust devil", parent, Vector3.zero).transform;
            // Two-tone swirl streaks (light dust / dark dust) so the funnel reads against both the butterscotch
            // sky and the red ground. No fade inside the texture: each segment would leave a see-through gap.
            Color light = Color.Lerp(dust, Color.white, 0.12f), dark = new Color(dust.r * 0.68f, dust.g * 0.55f, dust.b * 0.45f);   // warm, reddish shadow side
            var tex = Gfx.Tex(64, 64, (x, y) =>
            {
                float u = x / 64f * Mathf.PI * 2f;
                float s = 0.5f + 0.5f * Mathf.Sin(u * 4f + y * 0.12f);
                float s2 = 0.5f + 0.5f * Mathf.Sin(u * 9f - y * 0.2f + 1.3f);
                Color c = Color.Lerp(dark, light, s * 0.7f + s2 * 0.3f);
                c.a = 0.55f + 0.45f * Mathf.Max(s, s2);
                return c;
            }, false, TextureWrapMode.Repeat);
            h = rnd.R(22f, 34f);
            rings = new Transform[7];
            for (int i = 0; i < rings.Length; i++)
            {
                if (i == 0)
                {
                    // dust skirt: wide, dense debris cloud where the vortex lifts the dust off the ground
                    // same streaks, but fading out toward the top so the skirt melts into the funnel (no hard rim)
                    var skirtTex = Gfx.Tex(64, 64, (x, y) =>
                    {
                        float u = x / 64f * Mathf.PI * 2f, v = y / 63f;
                        float s = 0.5f + 0.5f * Mathf.Sin(u * 4f + y * 0.12f);
                        Color c = Color.Lerp(dark, light, s);
                        c.a = (0.6f + 0.4f * s) * Mathf.Pow(1f - v, 1.4f);
                        return c;
                    }, false, TextureWrapMode.Repeat);
                    var skirt = Gfx.Unlit(new Color(1f, 1f, 1f, 0.6f), Blend.Alpha, skirtTex, 1, false, 10, UnityEngine.Rendering.CullMode.Off);
                    rings[0] = Gfx.MeshObj("Skirt", MeshKit.Cylinder(2.6f, 1.0f, 1.8f, 24, false, false), skirt, root, Vector3.zero, Vector3.one, false, false).transform;
                    continue;
                }
                int k = i - 1, n = rings.Length - 1;
                float y0 = h * k / n, y1 = h * (k + 1) / n;   // segments meet exactly: an overlap doubles the alpha into dark bands
                float r0 = 0.9f + Mathf.Pow(y0 / h, 1.5f) * 7f, r1 = 0.9f + Mathf.Pow(Mathf.Min(1f, y1 / h), 1.5f) * 7f;
                // densest near the ground, thinning out as the funnel widens
                float a = Mathf.Lerp(0.85f, 0.22f, (float)k / (n - 1));
                var mat = Gfx.Unlit(new Color(1f, 1f, 1f, a), Blend.Alpha, tex, 1, false, 10 + k, UnityEngine.Rendering.CullMode.Off);
                rings[i] = Gfx.MeshObj("Funnel", MeshKit.Cylinder(r0, r1, y1 - y0, 24, false, false), mat, root, new Vector3(0, y0, 0), Vector3.one, false, false).transform;
            }
            var p = rnd.InCircle(80f);
            root.position = new Vector3(p.x, land.Height(p.x, p.y), p.y);
            target = rnd.InCircle(90f); speed = rnd.R(2.2f, 3.6f);
        }

        public void Tick(float dt, Land land)
        {
            Vector2 cur = new Vector2(root.position.x, root.position.z);
            if ((target - cur).magnitude < 3f) target = rnd.InCircle(95f);
            cur = Vector2.MoveTowards(cur, target, speed * dt);
            root.position = new Vector3(cur.x, land.Height(cur.x, cur.y) - 0.2f, cur.y);
            float t = Time.time;
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i].localRotation = Quaternion.Euler(0, t * (220f + i * 40f), 0);
                float sway = Mathf.Sin(t * 0.8f + i * 0.6f) * i * 0.18f;
                rings[i].localPosition = new Vector3(sway, rings[i].localPosition.y, Mathf.Cos(t * 0.7f + i) * i * 0.13f);
            }
            cooldown -= dt;
        }
    }

    // Europa water-vapor plume: puffs rise from a vent and fade.
    public class Plume
    {
        public Transform root; Transform[] puffs; float[] age; Vector3[] vel; Material mat, glowMat; Transform glow; float timer, power;
        Rand rnd; public bool erupting;
        static readonly Color PuffColor = new Color(0.85f, 0.93f, 1f);

        public Plume(Transform parent, Vector3 pos, Billboards bb, int seed)
        {
            rnd = new Rand(seed);
            root = Gfx.Obj("Plume", parent, pos).transform;
            mat = Gfx.Unlit(new Color(0.85f, 0.93f, 1f, 0.35f), Blend.Add, Gfx.SoftDot(), 2, false, 20);
            var q = MeshKit.Quad();
            puffs = new Transform[48]; age = new float[48]; vel = new Vector3[48];
            for (int i = 0; i < puffs.Length; i++)
            {
                puffs[i] = Gfx.MeshObj("Puff", q, mat, root, Vector3.zero, Vector3.zero, false, false).transform;
                age[i] = 99f; bb.items.Add(puffs[i]);
            }
            Gfx.MeshObj("Vent", MeshKit.Disc(2.2f, 20), Gfx.Lit(Gfx.Hex("#6a4a3a"), 0.2f), root, Vector3.up * 0.05f, Vector3.one, false);
            // soft blue-white glow over the vent while it erupts (sunlit ice crystals)
            glowMat = Gfx.Unlit(Gfx.A(PuffColor, 0f), Blend.Add, Gfx.SoftDot(), 0, false, 21);
            glow = Gfx.MeshObj("Vent glow", q, glowMat, root, Vector3.up * 4f, Vector3.zero, false, false).transform;
            bb.items.Add(glow);
            timer = rnd.R(2f, 8f);
        }

        public void Tick(float dt)
        {
            timer -= dt;
            if (timer <= 0f) { erupting = !erupting; timer = erupting ? rnd.R(9f, 14f) : rnd.R(10f, 18f); }
            // power ramps over ~3 s: the column grows taller and brighter, then sinks back when it stops
            float was = power;
            power = Mathf.MoveTowards(power, erupting ? 1f : 0f, dt / 3f);
            if (power != was || power > 0f)
            {
                Gfx.SetBase(mat, Gfx.A(PuffColor, 0.22f + 0.2f * power));
                Gfx.SetBase(glowMat, Gfx.A(PuffColor, 0.45f * power * (0.85f + 0.15f * Mathf.Sin(Time.time * 3f))));
                glow.localScale = Vector3.one * (6f + 10f * power) * Mathf.Min(1f, power * 4f);
            }
            for (int i = 0; i < puffs.Length; i++)
            {
                age[i] += dt;
                if (age[i] > 6f)
                {
                    if (power > 0.05f && rnd.F() < dt * 10f * power)
                    {
                        age[i] = 0f; puffs[i].localPosition = new Vector3(rnd.R(-0.6f, 0.6f), 0.5f, rnd.R(-0.6f, 0.6f));
                        vel[i] = new Vector3(rnd.R(-1.2f, 1.2f), rnd.R(16f, 24f) * Mathf.Lerp(0.45f, 1.25f, power), rnd.R(-1.2f, 1.2f));
                    }
                    else { puffs[i].localScale = Vector3.zero; continue; }
                }
                vel[i].y -= 1.31f * dt;
                puffs[i].localPosition += vel[i] * dt;
                float k = age[i] / 6f, s = 2f + k * 16f;
                puffs[i].localScale = Vector3.one * s * (1f - k * k);
            }
        }
    }

    // Boot prints left in the dust. On the Moon they stay; on Mars the wind slowly erases them.
    public class Footprints
    {
        readonly Transform[] prints; readonly Material mat; int next; readonly bool fade;
        readonly float[] born;

        public Footprints(Transform parent, Color c, bool fade, int count = 260)
        {
            this.fade = fade;
            var tex = Gfx.Tex(32, 64, (x, y) =>
            {
                float dx = (x - 15.5f) / 12f, dy = (y - 31.5f) / 28f;
                float d = dx * dx + dy * dy;
                float a = Mathf.Clamp01((1f - d) * 3f) * (((y / 4) % 2 == 0) ? 0.85f : 0.65f);
                return new Color(1, 1, 1, a);
            }, true);
            mat = Gfx.Unlit(Gfx.A(c, 0.55f), Blend.Alpha, tex, 1, false, -1);
            var q = MeshKit.Quad();
            var root = Gfx.Obj("Footprints", parent, Vector3.zero).transform;
            prints = new Transform[count]; born = new float[count];
            for (int i = 0; i < count; i++)
            {
                prints[i] = Gfx.MeshObj("Print", q, mat, root, Vector3.zero, new Vector3(0.18f, 0.34f, 1f), false, false).transform;
                prints[i].gameObject.SetActive(false);
            }
        }

        public void Clear() { foreach (var t in prints) t.gameObject.SetActive(false); next = 0; }

        public void Add(Vector3 p, float yaw, Vector3 normal)
        {
            int i = next;
            var t = prints[next]; next = (next + 1) % prints.Length;
            t.gameObject.SetActive(true);
            t.position = p + normal * 0.03f;
            t.rotation = Quaternion.LookRotation(-normal, Quaternion.Euler(0, yaw, 0) * Vector3.forward);
            t.localScale = new Vector3(0.18f, 0.34f, 1f);
            born[i] = Time.time;
        }

        public void Tick()
        {
            if (!fade) return;
            float now = Time.time;
            for (int i = 0; i < prints.Length; i++)
            {
                if (!prints[i].gameObject.activeSelf) continue;
                float k = 1f - Mathf.Clamp01((now - born[i]) / 70f);
                if (k <= 0f) prints[i].gameObject.SetActive(false);
                else prints[i].localScale = new Vector3(0.18f * k + 0.02f, 0.34f * k + 0.04f, 1f);
            }
        }
    }

    // Fast streaks: particles from the Sun (solar storm) or blowing dust (Mars dust storm).
    // The world drives them every frame with SetAmount so they can ramp in and fade out;
    // Mission's Set(true/false) is ignored while driven (it would cut the fade short).
    public class StormStreaks
    {
        public const int Max = 140;
        readonly Transform root; readonly Transform[] s; readonly Material mat; readonly Rand rnd = new Rand(77);
        int active; Color color = new Color(1f, 0.85f, 0.6f, 0.7f);
        Vector3 dir = Vector3.down; float speed = 60f, yMin = 0f, yMax = 18f, len = 3.5f, width = 0.05f;
        public bool driven;
        public StormStreaks(Transform parent)
        {
            root = Gfx.Obj("Storm streaks", parent, Vector3.zero).transform;
            mat = Gfx.Unlit(color, Blend.Add, Gfx.SoftDot(), 2, false, 25);
            s = new Transform[Max];
            var q = MeshKit.Quad();
            for (int i = 0; i < s.Length; i++)
            {
                s[i] = Gfx.MeshObj("Streak", q, mat, root, Vector3.zero, new Vector3(width, len, 1f), false, false).transform;
                s[i].gameObject.SetActive(false);
            }
            root.gameObject.SetActive(false);
        }

        public void Set(bool on) { if (!driven) SetAmount(on ? 0.6f : 0f); }
        public void Clear() { SetAmount(0f); }

        // How they fly: direction of travel, speed (m/s), spawn height band, streak length and width (m).
        public void Shape(Vector3 travelDir, float spd, float y0, float y1, float length, float w)
        {
            dir = travelDir.normalized; speed = spd; yMin = y0; yMax = y1;
            if (!Mathf.Approximately(length, len) || !Mathf.Approximately(w, width))
            {
                len = length; width = w;
                for (int i = 0; i < s.Length; i++) s[i].localScale = new Vector3(width, len, 1f);
            }
        }

        public void SetColor(Color c)
        {
            if (c == color) return;
            color = c; Gfx.SetBase(mat, c);
        }

        // 0..1 share of the streaks that fly
        public void SetAmount(float k)
        {
            int n = Mathf.RoundToInt(Mathf.Clamp01(k) * Max);
            if (n == active) return;
            for (int i = Mathf.Min(n, active); i < Mathf.Max(n, active); i++)
            {
                s[i].gameObject.SetActive(i < n);
                if (i >= active) s[i].position = new Vector3(0f, -9999f, 0f);   // respawn next Tick
            }
            active = n;
            root.gameObject.SetActive(n > 0);
        }

        public void Tick(float dt, Vector3 center, Camera cam)
        {
            if (active == 0) return;
            Vector3 camPos = cam != null ? cam.transform.position : center + Vector3.back * 10f;
            for (int i = 0; i < active; i++)
            {
                var p = s[i].position + dir * speed * dt;
                if ((p - center).sqrMagnitude > 900f || Random.value < 0.002f)
                    p = center + new Vector3(rnd.R(-25f, 25f), rnd.R(yMin, yMax), rnd.R(-25f, 25f)) - dir * 20f;
                s[i].position = p;
                s[i].rotation = Quaternion.LookRotation(p - camPos, dir);
            }
        }
    }

    // Discovery burst: glowing chips fly out of a found site and fall back, shrinking. Runs on unscaled
    // time so it still moves during the hit-stop.
    public class Burst : MonoBehaviour
    {
        readonly List<Transform> bits = new List<Transform>();
        readonly List<Vector3> vel = new List<Vector3>();
        float t, gravity;
        Material mat;

        public static void At(Vector3 pos, Color c, float gravity)
        {
            var g = new GameObject("Burst");
            g.transform.position = pos;
            var b = g.AddComponent<Burst>();
            b.gravity = Mathf.Max(1.2f, gravity);
            b.mat = Gfx.Emissive(c, c, 3f);
            for (int i = 0; i < 22; i++)
            {
                var bit = Gfx.Prim(PrimitiveType.Cube, b.mat, g.transform, Vector3.zero, Vector3.one * Random.Range(0.12f, 0.26f), false).transform;
                bit.rotation = Random.rotation;
                b.bits.Add(bit);
                var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 1.6f + 0.4f;
                b.vel.Add(d.normalized * Random.Range(3.5f, 7.5f));
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            t += dt;
            float k = 1f - t / 1.1f;
            for (int i = 0; i < bits.Count; i++)
            {
                var v = vel[i]; v.y -= gravity * 1.6f * dt; v *= 1f - dt * 1.2f; vel[i] = v;
                bits[i].position += v * dt;
                bits[i].Rotate(v * 90f * dt, Space.World);
                bits[i].localScale = Vector3.one * Mathf.Max(0f, k) * 0.22f;
            }
            if (t > 1.1f) { Destroy(mat); Destroy(gameObject); }
        }
    }
}
