using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AstroScout
{
    public class Poi
    {
        public int index; public DiscoveryDef def; public Vector3 pos; public float radius = 5f;
        public Transform root, gem; public Renderer beam; public bool found;
        public bool firstTime;                 // found for the first time ever (shows the NEW badge)
        public Material gemMat; public Vector3 gemScale;
    }

    public struct Blocker { public Vector2 c; public float r, top; }

    // One explorable world: builds terrain, sky, base, discoveries and runs hazards.
    public class WorldScene : MonoBehaviour
    {
        public WorldDef def;
        public Land land;
        public readonly List<Poi> pois = new List<Poi>();
        public readonly List<Blocker> blockers = new List<Blocker>();
        public Vector3 spawn; public float spawnYaw;
        public Vector2 padCenter = Vector2.zero; public float padR = 7.6f;
        public Vector2 domeCenter = new Vector2(-13f, 4f); public float domeZone = 6.5f;
        public Vector2 vestPos = new Vector2(5.5f, -5.2f);
        public Pit pit; public Crater psr;
        public Renderer padRing; Material padRingMat;
        // set by Game each frame: the pad pulses faster while refilling, the shield bubble lights up in a storm
        public bool refilling; public float shield; float shieldK; Material shieldMat; Transform shieldT;
        public Transform skyRoot, sunDisc;
        Material skyMat; Cubemap reflCube;
        public Billboards bb = new Billboards();
        public Footprints prints;
        public StormStreaks streaks;
        readonly List<DustDevil> devils = new List<DustDevil>();
        readonly List<Plume> plumes = new List<Plume>();
        public RainCloud rain;
        Transform rotorA, rotorB, spinner, lakeT; Material lakeMat, terrainMat;
        public Lake lake;

        // ------------------------------------------------------------ build
        public static WorldScene Create(WorldDef def, Transform parent)
        {
            var go = new GameObject("World " + def.id);
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WorldScene>();
            w.def = def;
            w.BuildAll();
            return w;
        }

        void BuildAll()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Mats.Init();
            land = new Land { seed = def.seed };
            var r = new Rand(def.seed);
            SetupFeatures(r);
            land.Bake();
            PlaceSeaPoi();

            long tLand = sw.ElapsedMilliseconds;
            var terrainTex = PaintTerrain();
            long tPaint = sw.ElapsedMilliseconds - tLand;
            terrainMat = Gfx.LitTex(terrainTex, Color.white, def.groundSmooth);
            Gfx.MeshObj("Terrain", land.BuildMesh(), terrainMat, transform, Vector3.zero, Vector3.one, true, true);

            BuildBase();
            BuildPois();
            ScatterRocks(r);
            BuildSpecials();
            BuildSky();

            spawn = Ground(2.5f, 3.2f); spawnYaw = 20f;
            prints = new Footprints(transform, def.id == "europa" ? Gfx.Hex("#9aa4b0") : def.groundDark * 0.6f, def.id != "moon");
            streaks = new StormStreaks(transform);
            if (Debug.isDebugBuild) Debug.Log("[World] " + def.id + " built in " + sw.ElapsedMilliseconds + " ms (height bake " + tLand + " ms, terrain paint " + tPaint + " ms)");
        }

        public Vector3 Ground(float x, float z) { return new Vector3(x, land.Height(x, z), z); }

        void SetupFeatures(Rand r)
        {
            land.flats.Clear();
            switch (def.id)
            {
                case "moon":
                    land.noiseAmp = 1.1f; land.noiseScale = 0.02f; land.detailAmp = 0.28f;
                    psr = new Crater { c = new Vector2(-62, 28), r = 23f, depth = 8.5f, rim = 0.22f };
                    land.craters.Add(psr);
                    land.craters.Add(new Crater { c = new Vector2(78, 46), r = 8.5f, depth = 2.6f, rim = 0.45f });
                    land.bumps.Add(new Bump { c = new Vector2(30, 50), r = 14f, h = 5f });
                    land.bumps.Add(new Bump { c = new Vector2(-10, 95), r = 30f, h = 9f });
                    land.bumps.Add(new Bump { c = new Vector2(100, -80), r = 35f, h = 12f });
                    pit = new Pit { c = new Vector2(60, -26), r = 10f, depth = 6.5f, rampDir = new Vector2(-0.92f, 0.38f) };
                    land.pits.Add(pit);
                    RandomCraters(r, 28, 4f, 17f, 0.22f);
                    break;
                case "mars":
                    land.noiseAmp = 1.6f; land.noiseScale = 0.018f; land.detailAmp = 0.35f;
                    land.duneAmp = 0.5f; land.duneDir = new Vector2(1f, 0.25f); land.duneLen = 9f;
                    land.fans.Add(new Fan { c = new Vector2(-96, 80), dir = new Vector2(0.72f, -0.69f), len = 56f, h = 7.5f, step = 1.25f });
                    land.bumps.Add(new Bump { c = new Vector2(110, 60), r = 40f, h = 14f });
                    RandomCraters(r, 10, 4f, 12f, 0.16f);
                    break;
                case "europa":
                    land.noiseAmp = 0.7f; land.noiseScale = 0.03f; land.detailAmp = 0.15f;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 a = r.InCircle(130f), dir = r.InCircle(1f).normalized;
                        if (i == 0) { a = new Vector2(-50, -28); dir = new Vector2(0.8f, 0.6f).normalized; }
                        if (i == 1) { a = new Vector2(-50, -28); dir = new Vector2(-0.3f, 0.95f).normalized; }
                        var rd = new Ridge { a = a - dir * 140f, b = a + dir * 140f, w = r.R(5f, 7f), h = r.R(1.8f, 2.8f) };
                        if (DistToSeg(Vector2.zero, rd.a, rd.b) < 16f) continue;
                        land.ridges.Add(rd);
                    }
                    RandomCraters(r, 3, 4f, 9f, 0.18f);
                    break;
                case "titan":
                    land.noiseAmp = 0.9f; land.noiseScale = 0.02f; land.detailAmp = 0.2f;
                    land.duneAmp = 2.4f; land.duneDir = new Vector2(1f, 0.12f); land.duneLen = 30f;
                    land.seaLevel = -1.6f;
                    lake = new Lake { c = new Vector2(-112, 4), r = 48f, depth = 3f };
                    land.lakes.Add(lake);
                    break;
            }
            // flat areas: base and discovery sites
            land.AddFlat(new Vector2(-3, 2), 17f, 8f);
            // Moon and Mars bases are full size: a bigger habitat, and the big lander sets down on its own
            // field away from the habitat (real plans do this so the engine blast does not sandblast the base).
            if (def.id == "moon" || def.id == "mars")
            {
                domeCenter = def.id == "moon" ? new Vector2(-19f, 6f) : new Vector2(-20f, 5f);
                domeZone = def.id == "moon" ? 9f : 8.5f;
                land.AddFlat(domeCenter, 10f, 6f);
                land.AddFlat(LandingField, 10f, 8f);
            }
            foreach (var d in def.disc)
            {
                if (d.auto) continue;
                if (d.kind == "ice" || d.kind == "pit" || d.kind == "crater" || d.kind == "sea") continue;
                land.AddFlat(d.pos, 4.5f, 4f);
            }
        }

        static float DistToSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude;
        }

        void RandomCraters(Rand r, int n, float rMin, float rMax, float depthK)
        {
            int tries = 0;
            while (n > 0 && tries++ < 400)
            {
                var c = r.InCircle(135f); float rad = r.R(rMin, rMax);
                if (c.magnitude < 26f + rad) continue;
                bool bad = false;
                foreach (var d in def.disc) if (!d.auto && (d.pos - c).magnitude < rad + 10f) bad = true;
                if (pit != null && (pit.c - c).magnitude < rad + pit.r + 16f) bad = true;
                if (bad) continue;
                land.craters.Add(new Crater { c = c, r = rad, depth = rad * depthK * r.R(0.7f, 1.2f), rim = 0.3f });
                n--;
            }
        }

        void PlaceSeaPoi()
        {
            if (lake == null) return;
            foreach (var d in def.disc)
            {
                if (d.kind != "sea") continue;
                Vector2 dir = (Vector2.zero - lake.c).normalized;
                Vector2 p = lake.c;
                for (int i = 0; i < 200; i++)
                {
                    p += dir;
                    if (!land.InLake(p.x, p.y) && land.Height(p.x, p.y) > land.seaLevel + 0.25f) break;
                }
                d.pos = p + dir * 3f;
            }
        }

        // --------------------------------------------------------- painting
        // Painter colors as constants: Gfx.Hex parses a string, and the painters run per pixel.
        static readonly Color SunCoreHdr = new Color(4f, 4f, 4f, 1f);                // brighter than white: stays pure white after tonemapping
        static readonly Color MoonShadowFloor = new Color(0.075f, 0.090f, 0.130f);   // cold blue-black
        static readonly Color EarthGlow = new Color(0.40f, 0.65f, 1.00f, 0.35f);       // thin blue atmosphere halo
        static readonly Color MarsDeltaDark = new Color(0.541f, 0.290f, 0.173f);   // #8a4a2c
        static readonly Color MarsDeltaLight = new Color(0.851f, 0.627f, 0.439f);   // #d9a070
        static readonly Color EuropaRidge = new Color(0.604f, 0.376f, 0.251f);   // #9a6040
        static readonly Color EuropaRidgeCore = new Color(0.369f, 0.212f, 0.141f);   // #5e3624
        static readonly Color EuropaChaos = new Color(0.690f, 0.502f, 0.376f);   // #b08060
        static readonly Color EuropaSlope = new Color(0.788f, 0.847f, 0.910f);   // #c9d8e8
        static readonly Color EuropaIce = new Color(0.72f, 0.85f, 1.00f);        // clean water ice reads blue-white
        static readonly Color EuropaFrost = new Color(0.93f, 0.97f, 1.00f);      // fresh plume fallout
        static readonly Vector2[] EuropaVents = { new Vector2(-95f, 62f), new Vector2(88f, 78f) };
        static readonly Color TitanWet = new Color(0.180f, 0.118f, 0.063f);   // #2e1e10
        static readonly Color TitanSeaDark = new Color(0.165f, 0.102f, 0.047f);   // #2a1a0c
        static readonly Color TitanSeaTint = new Color(0.22f, 0.15f, 0.09f);
        static readonly Color TitanSeaLight = new Color(0.478f, 0.290f, 0.133f);   // #7a4a22

        Texture2D PaintTerrain()
        {
            var fresh = def.id == "moon" ? land.craters[1] : null;
            return land.BuildTexture(512, (x, z, h, n) =>
            {
                float big = Noise.Fbm2(x * 0.012f, z * 0.012f, 3, def.seed + 40);
                float fine = Noise.Fbm2(x * 0.35f, z * 0.35f, 2, def.seed + 41);
                float slope = 1f - n.y;
                Color c = Color.Lerp(def.groundDark, def.ground, Mathf.Clamp01(big * 1.6f - 0.15f));
                c = Color.Lerp(c, def.groundLight, Mathf.Clamp01((fine - 0.55f) * 1.4f));
                switch (def.id)
                {
                    case "moon":
                        {
                            float rim; float inside = land.CraterMask(x, z, out rim);
                            c = Color.Lerp(c, def.groundDark, inside * 0.35f);
                            c = Color.Lerp(c, def.groundLight, rim * 0.6f);   // bright rims vs dark floors
                            if (fresh != null)
                            {
                                Vector2 q = new Vector2(x, z) - fresh.c; float d = q.magnitude / fresh.r;
                                float ang = Mathf.Atan2(q.y, q.x);
                                float ray = Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 7f + Mathf.Sin(ang * 3f) * 2f)), 11f);   // thinner, sharper rays
                                float fall = d > 0.9f ? Mathf.Clamp01(1f - (d - 0.9f) / 3.2f) : 0.6f;
                                c = Color.Lerp(c, Color.white * 0.95f, ray * fall * 0.9f + (d < 1.2f ? 0.25f : 0f));
                            }
                            if (psr != null)
                            {
                                // permanently shadowed crater: near-black floor with a cold blue tint, so it reads as "special"
                                float pd = (new Vector2(x, z) - psr.c).magnitude / psr.r;
                                // whole bowl stays dark (walls too: the low sun never reaches inside), only the rim stays lit
                                float shade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1.02f, pd));
                                c = Color.Lerp(c, MoonShadowFloor, shade * 0.85f);
                            }
                            break;
                        }
                    case "mars":
                        {
                            var f = land.fans[0]; Vector2 q = new Vector2(x, z) - f.c;
                            float fanAng = Vector2.Angle(f.dir, q);
                            if (q.magnitude < f.len && fanAng < 70f)
                            {
                                // sedimentary layers: alternating bands by height, thin dark line at each layer boundary
                                float edge = (1f - Mathf.InverseLerp(50f, 70f, fanAng)) * (1f - Mathf.InverseLerp(0.8f * f.len, f.len, q.magnitude));
                                float k = h / 0.6f; int layer = Mathf.FloorToInt(k); float t = k - layer;
                                Color band = (layer & 1) == 0 ? MarsDeltaDark : MarsDeltaLight;
                                if (t < 0.12f) band *= 0.75f;
                                c = Color.Lerp(c, band, 0.8f * edge);
                            }
                            c = Color.Lerp(c, def.groundDark, Mathf.Clamp01(slope * 2.2f) * 0.4f);
                            // wind ripples across the sand, perpendicular to the dune wind
                            Vector2 wd = land.duneDir.normalized;
                            float rip = Mathf.Sin((x * wd.x + z * wd.y) * (Mathf.PI * 2f / 2.4f) + fine * 6f);
                            c *= 1f + rip * 0.06f * (1f - Mathf.Clamp01(slope * 3f));
                            break;
                        }
                    case "europa":
                        {
                            c = Color.Lerp(c, EuropaIce, 0.7f);
                            float rd = land.RidgeDist(x, z);
                            if (rd < 1.6f) c = Color.Lerp(c, EuropaRidge, Mathf.Clamp01(1.6f - rd) * 0.75f);
                            if (rd < 0.35f) c = Color.Lerp(c, EuropaRidgeCore, 0.6f);
                            float chaos = Noise.Fbm2(x * 0.03f, z * 0.03f, 3, def.seed + 50);
                            if (chaos > 0.62f) c = Color.Lerp(c, EuropaChaos, (chaos - 0.62f) * 2.2f);
                            c = Color.Lerp(c, EuropaSlope, Mathf.Clamp01(slope * 3f) * 0.35f);
                            // ice crystals fallen from the plumes: bright frost around each vent
                            foreach (var v in EuropaVents)
                            {
                                float vd = (new Vector2(x, z) - v).magnitude;
                                if (vd < 16f) c = Color.Lerp(c, EuropaFrost, (1f - vd / 16f) * (0.6f + 0.4f * fine));
                            }
                            break;
                        }
                    case "titan":
                        {
                            float dune = Mathf.Clamp01((h + 1.5f) / 4f);
                            c = Color.Lerp(def.groundDark, def.ground, dune);
                            if (land.seaLevel > -900f)
                            {
                                float wet = 1f - Mathf.Clamp01((h - land.seaLevel) / 1.2f);
                                c = Color.Lerp(c, TitanWet, wet * 0.8f);
                            }
                            break;
                        }
                }
                // darker inside the Moon pit
                if (pit != null)
                {
                    float d = (new Vector2(x, z) - pit.c).magnitude;
                    if (d < pit.r) c = Color.Lerp(c, def.groundDark * 0.7f, 0.5f);
                }
                c.a = 1f;
                return c;
            });
        }

        // --------------------------------------------------------- base
        void BuildBase()
        {
            var bt = Gfx.Obj("Base", transform, Ground(0, 0)).transform;
            Models.RefillPad(bt, out padRing);
            padRingMat = padRing.sharedMaterial = Gfx.Emissive(Gfx.Hex("#4cc9f0"), Gfx.Hex("#4cc9f0"), 2f);
            // each base follows the real NASA plan or concept for its world
            // Near real size (1 unit = 1 m). The habitat door faces the pad.
            Models.Hab h; Vector3 shieldSize = new Vector3(13f, 10f, 13f);
            Vector2 c = domeCenter;
            switch (def.id)
            {
                case "moon":   // Artemis Base Camp: crew lander, surface habitat, solar mast, terrain vehicle, fission power
                    Prop(Models.MoonLander(transform, def.accent), LandingField, 49f, 6.6f, 51f, "hw_hls");
                    h = Models.MoonHab(transform, def.accent, def.ground);
                    shieldSize = new Vector3(21f, 12f, 14f);
                    Prop(Models.SolarMast(transform), new Vector2(-14f, -6f), 30f, 1.2f, 19f, "hw_vsat");
                    Prop(Models.Rover(transform, def.accent), new Vector2(-6f, 14f), 70f, 2.2f, 2.6f, "hw_ltv");
                    Prop(Models.FissionPower(transform), new Vector2(-22f, 38f), 0f, 2.8f, 11f, "hw_fsp");
                    break;
                case "mars":   // crewed Mars Ascent Vehicle, Mars Dune Alpha (CHAPEA), solar field
                    Prop(Models.MarsMav(transform, def.accent), LandingField, 50f, 6.2f, 15f, "hw_mav");
                    h = Models.DuneAlpha(transform, def.accent);
                    shieldSize = new Vector3(16f, 11f, 17f);
                    var field = new Vector2(-4f, -18f);
                    Prop(Models.SolarField(transform), field, 0f, 2.8f, 2f);
                    blockers.Add(new Blocker { c = field + new Vector2(-4.5f, 0), r = 2.8f, top = 2f });
                    blockers.Add(new Blocker { c = field + new Vector2(4.5f, 0), r = 2.8f, top = 2f });
                    break;
                case "europa": // Europa Lander concept on the pad
                    OnPad(Models.EuropaLander(bt, def.accent), 3.5f, "hw_eul");
                    h = Models.DomeHab(transform, def.accent);
                    break;
                case "titan":  // Dragonfly rotorcraft on the pad
                    OnPad(Models.Dragonfly(bt, def.accent), 2f, "hw_df");
                    h = Models.DomeHab(transform, def.accent);
                    break;
                default:
                    OnPad(Models.Lander(bt, def.accent), 6f);
                    h = Models.DomeHab(transform, def.accent);
                    break;
            }
            PlaceHab(h, c, def.id == "moon" ? "hw_moonhab" : def.id == "mars" ? "hw_dune" : null);
            // storm shield over the habitat: hidden until particles hit
            shieldMat = Gfx.Hologram(Gfx.Hex("#4cc9f0"), 1.6f, 22f);
            shieldT = Gfx.MeshObj("Shield", MeshKit.Sphere(24, 32), shieldMat, transform, Ground(c.x, c.y), shieldSize, false, false).transform;
            shieldT.gameObject.SetActive(false);

            // the shield vest only matters where radiation is the hazard
            if (!HasVest) return;
            var vest = Models.VestRack(transform);
            vest.position = Ground(vestPos.x, vestPos.y);
            vest.rotation = Quaternion.Euler(0, -40f, 0);
            blockers.Add(new Blocker { c = vestPos, r = 0.5f, top = 2.2f });
        }

        // Moon and Mars: the big lander's own field, about 45 m from the pad
        static readonly Vector2 LandingField = new Vector2(-40f, -12f);

        void OnPad(Transform lander, float top, string key = null)
        {
            lander.localPosition = new Vector3(-4f, 0, -2f);
            lander.localRotation = Quaternion.Euler(0, 160f, 0);
            blockers.Add(new Blocker { c = new Vector2(-4f, -2f), r = 2.3f, top = top });
            StaticBatchingUtility.Combine(lander.gameObject);
            Mark(lander.position, top, key);
        }

        void Prop(Transform t, Vector2 at, float yaw, float r, float top, string key = null)
        {
            t.position = Ground(at.x, at.y);
            t.rotation = Quaternion.Euler(0, yaw, 0);
            blockers.Add(new Blocker { c = at, r = r, top = top });
            StaticBatchingUtility.Combine(t.gameObject);
            Mark(t.position, top, key);
        }

        // real NASA hardware: the HUD tags it and Bip says one sourced line when you first walk near
        public struct Landmark { public Vector3 pos; public string key; }
        public readonly List<Landmark> landmarks = new List<Landmark>();
        void Mark(Vector3 ground, float top, string key)
        {
            if (key != null) landmarks.Add(new Landmark { pos = ground + Vector3.up * (Mathf.Min(top, 6f) + 1f), key = key });
        }

        // ---- walk-in habitat: walls from the outline, furniture as blockers, roof hides and door slides while you are near
        struct Wall { public Vector2 a, b; public float top; }
        readonly List<Wall> walls = new List<Wall>();
        Models.Hab hab; Vector3 doorShut, doorLocal; float doorK; bool roofHidden;
        // storm shelter targets: 1.5 m outside the airlock door, and the middle of the habitat
        public Vector3 HabDoor, HabInside;

        void PlaceHab(Models.Hab h, Vector2 c, string key)
        {
            hab = h;
            h.root.position = Ground(c.x, c.y) - Vector3.up * 0.3f;
            h.root.rotation = Quaternion.Euler(0, -90f, 0);   // the door (local -z) faces the pad
            float top = h.root.position.y + h.wallTop;
            for (int i = 0; i < h.poly.Length; i++)
            {
                if (i == h.doorEdge) continue;
                walls.Add(new Wall { a = Flat(h.root.TransformPoint(X0Z(h.poly[i]))), b = Flat(h.root.TransformPoint(X0Z(h.poly[(i + 1) % h.poly.Length]))), top = top });
            }
            foreach (var p in h.props) blockers.Add(new Blocker { c = Flat(h.root.TransformPoint(new Vector3(p.x, 0, p.y))), r = p.z, top = 2.2f });
            var d = (h.poly[h.doorEdge] + h.poly[h.doorEdge + 1]) * 0.5f; doorLocal = new Vector3(d.x, 0, d.y);
            // the door moves, so it leaves the static batch
            h.door.SetParent(transform, true); doorShut = h.door.position;
            StaticBatchingUtility.Combine(h.root.gameObject);
            var out1 = h.root.TransformPoint(doorLocal + Vector3.back * 1.5f);
            HabDoor = Ground(out1.x, out1.z); HabInside = Ground(c.x, c.y);
            Mark(HabInside, 4f, key);
        }

        static Vector3 X0Z(Vector2 v) { return new Vector3(v.x, 0, v.y); }
        static Vector2 Flat(Vector3 v) { return new Vector2(v.x, v.z); }

        // inside the habitat outline (airlock included) and under its roof
        public bool Indoors(Vector3 p)
        {
            if (hab == null) return false;
            var l = hab.root.InverseTransformPoint(p);
            if (l.y > hab.wallTop) return false;
            bool inside = false; var poly = hab.poly;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > l.z) != (poly[j].y > l.z) && l.x < (poly[j].x - poly[i].x) * (l.z - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
            return inside;
        }

        void TickHab(float dt, Vector3 player)
        {
            if (hab == null) return;
            bool inside = Indoors(player);
            if (inside != roofHidden) { roofHidden = inside; hab.roof.gameObject.SetActive(!inside); }
            var l = hab.root.InverseTransformPoint(player);
            // outside it opens as you walk up; inside only right by the door, so it shuts behind you as you go in
            bool near = (new Vector2(l.x - doorLocal.x, l.z - doorLocal.z)).magnitude < (inside ? 2f : 3.5f) && l.y < hab.wallTop;
            if (near && doorK <= 0f) Sfx.Whoosh();
            float was = doorK;
            doorK = Mathf.MoveTowards(doorK, near ? 1f : 0f, dt * 2.5f);
            if (was > 0f && doorK <= 0f && inside) Sfx.Land(0.8f);   // sealed in
            hab.door.position = doorShut + Vector3.up * (Mathf.SmoothStep(0f, 1f, doorK) * 2.3f);
        }

        public bool InBase(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            return (q - padCenter).magnitude < padR || (q - domeCenter).magnitude < domeZone || Indoors(p);
        }

        bool HasVest { get { return def.hazard == Hazard.Radiation; } }

        public bool AtVest(Vector3 p) { return HasVest &&  (new Vector2(p.x, p.z) - vestPos).magnitude < 2.4f; }

        public bool InPit(Vector3 p)
        {
            if (pit == null) return false;
            float d = (new Vector2(p.x, p.z) - pit.c).magnitude;
            return d < pit.r * 0.82f && p.y < land.RawBase(pit.c.x + pit.r * 1.5f, pit.c.y) - 3f;
        }

        public bool InDark(Vector3 p)
        {
            if (psr != null && (new Vector2(p.x, p.z) - psr.c).magnitude < psr.r * 0.78f) return true;
            if (pit != null && InPit(p)) return true;
            return false;
        }

        public bool Sheltered(Vector3 p) { return Indoors(p) || InPit(p); }   // only walls and rock block radiation; the pad just refills

        // Base or cave, whichever is closer (for the storm compass).
        public Vector3 NearestShelter(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            if (pit != null && (pit.c - q).sqrMagnitude < (Flat(HabDoor) - q).sqrMagnitude) return Ground(pit.c.x, pit.c.y);
            return HabDoor;
        }

        // --------------------------------------------------------- discoveries
        void BuildPois()
        {
            for (int i = 0; i < def.disc.Length; i++)
            {
                var d = def.disc[i];
                var poi = new Poi { index = i, def = d };   // every visit starts fresh; the save only feeds the journal
                pois.Add(poi);
                if (d.auto) continue;
                Vector3 at = Ground(d.pos.x, d.pos.y);
                poi.pos = at;
                var holder = Gfx.Obj("POI " + d.kind, transform, at).transform;
                poi.root = holder;
                Transform model = null;
                switch (d.kind)
                {
                    case "antenna": model = Models.Antenna(holder, def.accent); blockers.Add(new Blocker { c = d.pos, r = 1.2f, top = 3.5f }); break;
                    case "ice": model = Models.IceCrystals(holder, def.seed); poi.radius = 6f; break;
                    case "pit": model = Models.PitMarker(holder); model.localPosition = new Vector3(-2.5f, 0, 1.5f); poi.radius = 6.5f; break;
                    case "dust": model = Models.SampleKit(holder, def.accent); break;
                    case "crater": model = Models.Meteorite(holder); break;
                    case "rust": model = Models.RedRock(holder); blockers.Add(new Blocker { c = d.pos, r = 1.3f, top = 1.6f }); break;
                    case "delta": model = Models.LayeredRock(holder); blockers.Add(new Blocker { c = d.pos, r = 1.9f, top = 2.3f }); break;
                    case "moxie": model = Models.Moxie(holder); blockers.Add(new Blocker { c = d.pos, r = 1.0f, top = 1.2f }); break;
                    case "heli": model = Models.Helicopter(holder, out rotorA, out rotorB); break;
                    case "ocean": model = Models.Borehole(holder); break;
                    case "cracks": model = Models.Sparkles(holder); model.gameObject.SetActive(false); break;
                    case "oxygen": model = Models.Sparkles(holder); break;
                    case "vault": model = Models.Vault(holder); blockers.Add(new Blocker { c = d.pos, r = 1.1f, top = 1.3f }); break;
                    case "sea": model = Models.SeaMarker(holder); break;
                    case "rain": model = Models.RainGauge(holder); break;
                    case "haze": model = Models.HazeMast(holder, out spinner); blockers.Add(new Blocker { c = d.pos, r = 0.5f, top = 5f }); break;
                    case "pebbles": model = Models.HuygensProbe(holder, def.seed); break;
                }
                if (model != null && d.kind != "pit") model.localRotation = Quaternion.Euler(0, Noise.Hash01(i, def.seed) * 360f, 0);
                var beacon = Models.Beacon(holder, def.accent, out poi.beam, out poi.gem);
                if (d.kind == "ice" || d.kind == "pit") beacon.localPosition = Vector3.up * 0.2f;
                poi.gemMat = poi.gem.GetComponent<Renderer>().sharedMaterial; poi.gemScale = poi.gem.localScale;
            }
        }

        static Material foundMat;

        public void SetFoundLook(Poi p)
        {
            if (p.root == null) return;
            p.beam.gameObject.SetActive(!p.found);
            p.gem.localScale = p.found ? Vector3.one * 0.55f : p.gemScale;
            if (foundMat == null) foundMat = Gfx.Hologram(UI.Green, 1.4f, 30f);
            p.gem.GetComponent<Renderer>().sharedMaterial = p.found ? foundMat : p.gemMat;
        }

        // Worlds are built once and reused, so each visit resets what the last one changed.
        public void ResetRun()
        {
            foreach (var p in pois) { p.found = false; p.firstTime = false; SetFoundLook(p); }
            if (prints != null) prints.Clear();
            if (streaks != null) streaks.Clear();
            dustLvl = 0f; wetK = 0f; ApplyWet();
            shield = 0f; shieldK = 0f; refilling = false; if (shieldT != null) shieldT.gameObject.SetActive(false);
            if (def.hazard == Hazard.SolarStorm) { stormLvl = 0f; stormFlash = 0f; stormWas = false; ApplySolarStorm(SpaceWeather.Strength, 0f); }
            if (rain != null && rain.raining) rain.SetRain(false);
        }

        public Poi NearestUnfound(Vector3 from)
        {
            Poi best = null; float bd = float.MaxValue;
            foreach (var p in pois)
            {
                if (p.found || p.def.auto) continue;
                float d = (p.pos - from).sqrMagnitude;
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        public Poi ScanCandidate(Vector3 from)
        {
            foreach (var p in pois)
            {
                if (p.found || p.def.auto) continue;
                Vector2 d = new Vector2(p.pos.x - from.x, p.pos.z - from.z);
                if (d.magnitude < p.radius && Mathf.Abs(p.pos.y - from.y) < 5f) return p;
            }
            return null;
        }

        public int FoundCount() { int n = 0; foreach (var p in pois) if (p.found) n++; return n; }

        // --------------------------------------------------------- rocks
        void ScatterRocks(Rand r)
        {
            var meshes = new Mesh[6];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = MeshKit.Rock(def.seed * 10 + i, def.id == "titan" ? 0.12f : 0.32f, def.id == "titan" ? 2 : 1);
            var mat = Gfx.Lit(def.rock, def.id == "europa" ? 0.6f : def.id == "titan" ? 0.5f : 0.12f);
            var mat2 = Gfx.Lit(def.rock * 0.8f, def.id == "europa" ? 0.5f : 0.1f);
            int count = def.id == "europa" ? 90 : def.id == "titan" ? 110 : def.id == "mars" ? 210 : 170;
            var parent = Gfx.Obj("Rocks", transform, Vector3.zero).transform;
            int placed = 0, tries = 0;
            while (placed < count && tries++ < count * 8)
            {
                var p = r.InCircle(132f);
                if (p.magnitude < 18f) continue;
                bool bad = false;
                foreach (var d in def.disc) if (!d.auto && (d.pos - p).magnitude < 7f) bad = true;
                if (pit != null && (p - pit.c).magnitude < pit.r + 14f) bad = true;
                if (land.InLake(p.x, p.y)) bad = true;
                if (bad) continue;
                float s = r.F() < 0.12f ? r.R(1.6f, 3.4f) : r.R(0.25f, 1.1f);
                if (def.id == "europa") s *= 1.5f;
                var go = Gfx.MeshObj("Rock", meshes[r.I(0, meshes.Length)], r.F() < 0.5f ? mat : mat2, parent,
                    Ground(p.x, p.y) + Vector3.down * s * 0.12f, new Vector3(s * r.R(0.8f, 1.3f), s * r.R(0.6f, 1.1f), s * r.R(0.8f, 1.3f)), s > 0.5f, true);
                go.transform.rotation = Quaternion.Euler(def.id == "europa" ? r.R(-25f, 25f) : 0f, r.R(0f, 360f), def.id == "europa" ? r.R(-20f, 20f) : 0f);
                if (s > 1.2f) blockers.Add(new Blocker { c = p, r = s * 0.55f, top = s * 0.6f });
                placed++;
            }
            StaticBatchingUtility.Combine(parent.gameObject);   // rocks never move: one batch instead of ~200 draws
        }

        // --------------------------------------------------------- specials
        void BuildSpecials()
        {
            switch (def.id)
            {
                case "mars":
                    for (int i = 0; i < 2; i++) devils.Add(new DustDevil(transform, land, def.seed + i * 7, Gfx.Hex("#e3b58a")));
                    break;
                case "europa":
                    for (int i = 0; i < EuropaVents.Length; i++) plumes.Add(new Plume(transform, Ground(EuropaVents[i].x, EuropaVents[i].y), bb, 3 + i));
                    break;
                case "titan":
                    {
                        var tex = Gfx.Tex(64, 64, (x, y) =>
                        {
                            float n = Noise.Fbm2(x * 0.15f, y * 0.15f, 3, 5);
                            return Color.Lerp(TitanSeaDark, TitanSeaLight, n * 0.9f);
                        }, true, TextureWrapMode.Repeat);
                        lakeMat = Gfx.LitTex(tex, TitanSeaTint, 0.97f);   // dark liquid methane: mostly a mirror of the orange sky
                        lakeMat.SetTextureScale("_BaseMap", new Vector2(18f, 18f));
                        lakeT = Gfx.MeshObj("Methane sea", MeshKit.Disc(lake.r * 1.9f, 64), lakeMat, transform,
                            new Vector3(lake.c.x, land.seaLevel, lake.c.y), Vector3.one, false, false).transform;
                        rain = new RainCloud(transform, bb, 9);
                        rain.avoid = InBase;   // puddles stay off the base pad
                        var rp = def.disc[3].pos; rain.root.position = Ground(rp.x, rp.y);
                        break;
                    }
            }
        }

        // --------------------------------------------------------- sky & light
        void BuildSky()
        {
            skyRoot = Gfx.Obj("Sky objects", transform, Vector3.zero).transform;
            Vector3 sunDir = SunDir();
            if (def.stars && (def.starMap <= 0f || StarMapTex() == null))   // the real star map replaces the random dots
            {
                var sm = Gfx.Unlit(Color.white, Blend.Add, Gfx.SoftDot(), 0, true, -50);
                Gfx.MeshObj("Stars", MeshKit.Stars(1400, 1500f, def.seed, 2.2f), sm, skyRoot, Vector3.zero, Vector3.one, false, false);
            }
            // sun: disc + glow
            // Moon/Mars use the Sun's real angular size (the soft dot reads ~60% of its quad as the disc).
            bool realSun = def.id == "moon" || def.id == "mars";
            float sunSize = realSun ? 2f * 1450f * Mathf.Tan(def.sunDeg * 0.5f * Mathf.Deg2Rad) / 0.9f
                          : def.id == "europa" ? 10f : def.id == "titan" ? 40f : 30f;
            // Glow: Moon has no air, so only a small camera glare; Mars' aureole is drawn by the sky shader.
            float glowA = def.id == "titan" ? 0.35f : def.id == "moon" ? 0.25f : def.id == "mars" ? 0.45f : 0.9f;
            float glowK = def.id == "moon" ? 3f : def.id == "mars" ? 4f : 7f;
            var glowMat = Gfx.Unlit(Gfx.A(def.sunColor, glowA), Blend.Add, Gfx.SoftDot(), 0, false, -40);
            var q = MeshKit.Quad();
            sunDisc = Gfx.Obj("Sun", skyRoot, sunDir * 1450f).transform;
            var core = Gfx.MeshObj("Core", q, Gfx.Unlit(def.id == "titan" ? Gfx.A(def.sunColor, 0.6f) : realSun ? SunCoreHdr : Color.white, Blend.Add, realSun ? SunDiscTex() : Gfx.SoftDot(), 0, false, -39), sunDisc, Vector3.zero, Vector3.one * sunSize, false, false);
            sunGlow = Gfx.MeshObj("Glow", q, glowMat, sunDisc, Vector3.zero, Vector3.one * sunSize * glowK, false, false).transform;
            sunGlowMat = glowMat; sunGlowColor = Gfx.A(def.sunColor, glowA); sunGlowScale = sunGlow.localScale;
            bb.items.Add(sunDisc);

            if (def.id == "moon")
            {
                var em = Gfx.LitTex(PlanetTex.Get("earth", 256), Color.white, 0.3f);
                // Earth from the Moon: 1.9° wide (~4x the Moon seen from Earth), low on the south-pole horizon.
                // Its phase comes out right by itself: the sphere is lit by the same Sun light.
                float earthSize = 2f * 1400f * Mathf.Tan(0.95f * Mathf.Deg2Rad);
                Vector3 earthPos = Dir(35f, 6f) * 1400f;
                var e = Gfx.MeshObj("Earth", MeshKit.Sphere(32, 48), em, skyRoot, earthPos, Vector3.one * earthSize, false, false);
                e.transform.rotation = Quaternion.Euler(10f, 40f, 15f);
                var halo = Gfx.MeshObj("Earth glow", MeshKit.Quad(), Gfx.Unlit(EarthGlow, Blend.Add, Gfx.SoftDot(), 0, false, -38), skyRoot, earthPos, Vector3.one * earthSize * 1.35f, false, false);
                bb.items.Add(halo.transform);   // thin atmosphere rim; the opaque Earth hides the middle
            }
            if (def.id == "europa")
            {
                // Jupiter from Europa is ~12° wide (24x the Moon from Earth) and never moves in the sky (tidally locked).
                // Placed just left of the spawn view so it dominates the first look; Io (~0.8°) beside it.
                var jm = Gfx.LitTex(PlanetTex.Get("jupiter", 512), new Color(1.7f, 1.7f, 1.7f), 0.2f);   // >1: Jupiter is bright (albedo ~0.5) next to Europa's dark sky
                var j = Gfx.MeshObj("Jupiter", MeshKit.Sphere(48, 64), jm, skyRoot, Dir(2f, 15f) * 1400f, Vector3.one * 2f * 1400f * Mathf.Tan(6f * Mathf.Deg2Rad), false, false);
                j.transform.rotation = Quaternion.Euler(0f, 20f, 3f);
                var io = Gfx.LitTex(PlanetTex.Get("io", 64), Color.white, 0.2f);
                Gfx.MeshObj("Io", MeshKit.Sphere(16, 24), io, skyRoot, Dir(28f, 23f) * 1400f, Vector3.one * 2f * 1400f * Mathf.Tan(0.4f * Mathf.Deg2Rad), false, false);
            }
            if (def.id == "titan")
            {
                // Saturn (~5.5° from Titan) only shows faintly through the haze: unlit, mostly transparent, no fog.
                Vector3 sp = Dir(150f, 28f) * 1400f;
                float ss = 2f * 1400f * Mathf.Tan(2.75f * Mathf.Deg2Rad);
                var sm = Gfx.Unlit(new Color(1f, 0.9f, 0.7f, 0.3f), Blend.Alpha, PlanetTex.Get("saturn", 256), 0, false, -42);
                var sat = Gfx.MeshObj("Saturn", MeshKit.Sphere(32, 48), sm, skyRoot, sp, Vector3.one * ss, false, false);
                sat.transform.rotation = Quaternion.Euler(0f, 0f, 18f);
                var rm = Gfx.Unlit(new Color(1f, 0.92f, 0.75f, 0.16f), Blend.Alpha, PlanetTex.Rings(), 0, false, -41, CullMode.Off);
                var ring = Gfx.MeshObj("Saturn rings", MeshKit.Ring(0.62f, 1.18f, 96), rm, sat.transform, Vector3.zero, Vector3.one, false, false);
                ring.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
            }
            if (def.id == "mars")
            {
                var pm = Gfx.Lit(Gfx.Hex("#6e6258"), 0.1f);
                var ph = Gfx.MeshObj("Phobos", MeshKit.Rock(5, 0.35f), pm, skyRoot, Dir(250f, 38f) * 1400f, new Vector3(16f, 12f, 13f), false, false);
                ph.transform.rotation = Quaternion.Euler(30f, 10f, 0);
            }
        }

        // Real stars (NASA SVS Deep Star Maps 2020, see Resources/Sky/README.md), shared by every world.
        static Texture2D starMapTex; static bool starMapTried;
        static Texture2D StarMapTex()
        {
            if (!starMapTried) { starMapTried = true; starMapTex = Resources.Load<Texture2D>("Sky/starmap_2020"); }
            return starMapTex;
        }

        // Turns the sky so this world's zenith points at (zenithRA, zenithDec) on the celestial sphere.
        // Celestial axes in the shader: y = north celestial pole, x = RA 0h, z = RA 6h.
        void ApplyStarMap(Material m)
        {
            var tex = def.starMap > 0f ? StarMapTex() : null;
            m.SetFloat("_StarAmt", tex != null ? def.starMap : 0f);
            if (tex == null) return;
            m.SetTexture("_StarTex", tex);
            float ra = def.zenithRA * Mathf.Deg2Rad, dec = def.zenithDec * Mathf.Deg2Rad;
            var zenith = new Vector3(Mathf.Cos(dec) * Mathf.Cos(ra), Mathf.Sin(dec), Mathf.Cos(dec) * Mathf.Sin(ra));
            var r = Matrix4x4.Rotate(Quaternion.FromToRotation(Vector3.up, zenith) * Quaternion.AngleAxis(def.skySpin, Vector3.up));
            m.SetVector("_StarR0", r.GetRow(0)); m.SetVector("_StarR1", r.GetRow(1)); m.SetVector("_StarR2", r.GetRow(2));
        }

        // Hard-edged disc (solid to 90% radius): at the Sun's real size it is only ~10 px wide,
        // and a soft dot would blur to grey instead of a blinding white disc.
        static Texture2D sunDiscTex;
        static Texture2D SunDiscTex()
        {
            if (sunDiscTex == null)
                sunDiscTex = Gfx.Tex(32, 32, (x, y) =>
                {
                    float dx = (x + 0.5f) / 16f - 1f, dy = (y + 0.5f) / 16f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    return new Color(1, 1, 1, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.9f, 1f, d)));
                }, false);
            return sunDiscTex;
        }

        static Vector3 Dir(float az, float el)
        {
            return Quaternion.Euler(-el, az, 0) * Vector3.forward;
        }

        public Vector3 SunDir() { return Dir(def.sunAz, def.sunElev); }

        public void ApplyEnvironment(Camera cam, Light sun)
        {
            Vector3 sd = SunDir();
            sun.transform.rotation = Quaternion.LookRotation(-sd);
            sun.color = def.sunColor; sun.intensity = def.sunIntensity;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = def.id == "moon" || def.id == "europa" ? 0.92f : 0.75f;
            sun.enabled = true;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = def.ambSky; RenderSettings.ambientEquatorColor = def.ambEquator; RenderSettings.ambientGroundColor = def.ambGround;
            RenderSettings.fog = def.fog;
            RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = def.fogColor;
            RenderSettings.fogStartDistance = def.fogStart; RenderSettings.fogEndDistance = def.fogEnd;
            if (skyMat == null)
            {
                skyMat = Gfx.Sky(def.skyTop, def.skyHorizon, def.skyBottom, sd, def.skyGlow, def.glowStrength, def.skyExp);
                if (skyMat != null)
                {
                    skyMat.SetFloat("_GlowExp", def.glowExp); skyMat.SetFloat("_GlowMix", def.glowMix);
                    skyMat.SetColor("_HazeColor", def.hazeColor); skyMat.SetFloat("_Haze", def.haze);
                    ApplyStarMap(skyMat);
                }
            }
            if (skyMat != null) { RenderSettings.skybox = skyMat; cam.clearFlags = CameraClearFlags.Skybox; }
            else { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = def.skyHorizon; }
            // reflections: this world's own sky (see Gfx.SkyCube), built once per world
            if (reflCube == null) reflCube = Gfx.SkyCube(def.skyTop, def.skyHorizon, def.skyBottom, def.skyExp, def.hazeColor, def.haze);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = reflCube;
            // Titan: at full strength the methane sea mirrors the bright haze and reads pale beige from the shore.
            // Half keeps it a dark, glossy liquid that still stands apart from the wet sand.
            RenderSettings.reflectionIntensity = def.id == "titan" ? 0.5f : 1f;
            DynamicGI.UpdateEnvironment();
            cam.farClipPlane = 4000f; cam.nearClipPlane = 0.1f; cam.fieldOfView = 55f;
            Sfx.Ambient(def.ambient, def.ambientVol);
        }

        // --------------------------------------------------------- runtime
        // Linear fog breaks when start > end (everything near the camera turns solid fog, far things clear),
        // so pull the start in with the end. The dust storm sets end to 55 m while Mars' start is 60 m.
        public void SetFog(float end)
        {
            RenderSettings.fogEndDistance = end;
            RenderSettings.fogStartDistance = Mathf.Min(def.fogStart, end * 0.2f);
        }

        public void Collide(ref Vector3 p, float radius)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                var b = blockers[i];
                Vector2 d = new Vector2(p.x - b.c.x, p.z - b.c.y);
                float min = b.r + radius;
                if (d.sqrMagnitude < min * min && p.y < land.Height(b.c.x, b.c.y) + b.top)
                {
                    float m = d.magnitude;
                    Vector2 n = m > 0.0001f ? d / m : Vector2.right;
                    p.x = b.c.x + n.x * min; p.z = b.c.y + n.y * min;
                }
            }
            // habitat walls: push out of a thin segment on whichever side you are
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i]; if (p.y >= w.top) continue;
                Vector2 q = new Vector2(p.x, p.z), ab = w.b - w.a;
                Vector2 near = w.a + ab * Mathf.Clamp01(Vector2.Dot(q - w.a, ab) / ab.sqrMagnitude);
                Vector2 d = q - near; float min = radius + 0.1f;
                if (d.sqrMagnitude >= min * min) continue;
                Vector2 n = d.sqrMagnitude > 1e-8f ? d.normalized : new Vector2(-ab.y, ab.x).normalized;
                p.x = near.x + n.x * min; p.z = near.y + n.y * min;
            }
            Vector2 flat = new Vector2(p.x, p.z);
            if (flat.magnitude > 128f) { flat = flat.normalized * 128f; p.x = flat.x; p.z = flat.y; }
        }

        static readonly Color PadGlow = new Color(0.298f, 0.788f, 0.941f);   // #4cc9f0

        public void Tick(float dt, Camera cam, Vector3 playerPos)
        {
            float t = Time.time;
            if (skyRoot != null && cam != null) skyRoot.position = cam.transform.position;
            bb.Face(cam);
            foreach (var p in pois)
            {
                if (p.gem == null) continue;
                p.gem.localRotation = Quaternion.Euler(0, t * 60f, 0);
                p.gem.localPosition = Vector3.up * ((p.found ? 2.6f : 3.6f) + Mathf.Sin(t * 2f + p.index) * 0.25f);
                if (!p.found && p.beam != null)   // gentle pulse, each beam on its own phase
                    Gfx.SetBase(p.beam.sharedMaterial, Gfx.A(def.accent, Models.BeamAlpha + Mathf.Sin(t * 2.2f + p.index) * 0.1f));
            }
            if (padRingMat != null) Gfx.SetGlow(padRingMat, PadGlow, refilling ? 2.6f + Mathf.Sin(t * 10f) * 1.2f : 1.4f + Mathf.Sin(t * 3f) * 0.6f);
            shieldK = Mathf.MoveTowards(shieldK, shield, dt * 1.5f);
            if (shieldT != null)
            {
                shieldT.gameObject.SetActive(shieldK > 0.01f);
                if (shieldK > 0.01f)
                {
                    // flickers as storm particles hit it
                    float a = shieldK * (0.55f + 0.25f * Mathf.PerlinNoise(t * 6f, 0.3f) + (Random.value < 0.04f ? 0.4f : 0f));
                    if (shieldMat.HasProperty("_Alpha")) shieldMat.SetFloat("_Alpha", a);
                    else Gfx.SetBase(shieldMat, Gfx.A(Gfx.Hex("#4cc9f0"), a * 0.6f));
                }
            }
            foreach (var d in devils) d.Tick(dt, land);
            foreach (var pl in plumes) pl.Tick(dt);
            if (rain != null) { rain.Tick(dt, land); TickWet(dt); }
            if (rotorA != null) { rotorA.localRotation = Quaternion.Euler(0, t * 40f, 0); rotorB.localRotation = Quaternion.Euler(0, -t * 40f, 0); }
            if (spinner != null) spinner.localRotation = Quaternion.Euler(0, t * 120f, 0);
            if (lakeMat != null) lakeMat.SetTextureOffset("_BaseMap", new Vector2(t * 0.004f, t * 0.002f));
            if (prints != null) prints.Tick();
            TickSolarStorm(dt, cam);
            TickHab(dt, playerPos);
            if (streaks != null) streaks.Tick(dt, playerPos, cam);
            TintSkyForDust();
        }

        // Titan: ground darkens and turns glossy while the methane shower falls, dries slowly after.
        float wetK, wetShown = -1f;
        void TickWet(float dt)
        {
            if (terrainMat == null) return;
            wetK = Mathf.MoveTowards(wetK, rain.raining ? 1f : 0f, dt / (rain.raining ? 4f : 12f));
            ApplyWet();
        }
        void ApplyWet()
        {
            if (terrainMat == null || Mathf.Abs(wetK - wetShown) < 0.005f) return;
            wetShown = wetK;
            Gfx.SetBase(terrainMat, Color.Lerp(Color.white, new Color(0.62f, 0.58f, 0.55f), wetK));
            if (terrainMat.HasProperty("_Smoothness")) terrainMat.SetFloat("_Smoothness", Mathf.Lerp(def.groundSmooth, 0.62f, wetK));
        }

        // --------------------------------------------------------- solar storm (Moon)
        // Driven by the live NASA DONKI flare (SpaceWeather.Strength: C ~0.25, M ~0.55, X 0.8..1; the built-in
        // or saved flare when offline, so it looks the same either way). Read every frame, so a live result
        // that arrives mid-storm takes over at once.
        //   C: faint violet sky tint.  M: stronger tint + particle streaks.  X: white-violet flash, heavy streaks, pulsing sun glow.
        // Level creeps up during the warning, peaks in the storm, fades over 2.5 s after it.
        Transform sunGlow, flashQuad; Material sunGlowMat, flashMat; Color sunGlowColor; Vector3 sunGlowScale;
        float stormLvl, stormFlash, stormApplied = -1f, stormAppliedS; bool stormWas;
        static readonly Color StormViolet = new Color(0.50f, 0.32f, 0.95f);      // weak flare: deep violet
        static readonly Color StormWhite = new Color(0.86f, 0.82f, 1.00f);       // X flare: harsh white-violet
        static readonly Color StreakWarm = new Color(1.00f, 0.85f, 0.62f);

        void TickSolarStorm(float dt, Camera cam)
        {
            if (def.hazard != Hazard.SolarStorm) return;
            var m = Game.I != null ? Game.I.mission : null;
            bool mine = m != null && m.w == this;
            bool active = mine && m.stormActive, warn = mine && m.hazardPhase == 1;
            float s = Mathf.Clamp01(SpaceWeather.Strength);

            float target = active ? 1f : warn ? 0.2f : 0f;
            float rate = target < stormLvl ? 0.4f : active ? 1.5f : 0.012f;   // 2.5 s fade; fast onset; ~17 s creep in the warning
            stormLvl = Mathf.MoveTowards(stormLvl, target, rate * dt);

            if (active && !stormWas) stormFlash = s >= 0.78f ? Mathf.Lerp(0.75f, 1f, Mathf.InverseLerp(0.8f, 1f, s)) : 0f;   // X only
            stormWas = active;
            stormFlash = Mathf.MoveTowards(stormFlash, 0f, dt * 1.1f);

            // X storms flicker: a short pulse every ~1.3 s while active
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.8f);
            ApplySolarStorm(s, pulse);
            if (cam != null) PlaceFlash(cam);
        }

        void ApplySolarStorm(float s, float pulse)
        {
            float lvl = stormLvl;
            // sky + ambient tint (black sky, so "tint" means adding light)
            if (skyMat != null && (Mathf.Abs(lvl - stormApplied) > 0.002f || s != stormAppliedS))
            {
                stormApplied = lvl; stormAppliedS = s;
                Color tint = Color.Lerp(StormViolet, StormWhite, Mathf.InverseLerp(0.3f, 0.95f, s)) * (lvl * Mathf.Lerp(0.06f, 0.42f, s));
                skyMat.SetColor("_Top", def.skyTop + tint * 0.45f);
                skyMat.SetColor("_Horizon", def.skyHorizon + tint);
                skyMat.SetColor("_Bottom", def.skyBottom + tint * 0.3f);
                RenderSettings.ambientSkyColor = def.ambSky + tint * 0.5f;
            }
            // streaks: none for C, some for M, heavy for X
            if (streaks != null)
            {
                streaks.driven = true;
                streaks.Shape(-SunDir(), Mathf.Lerp(45f, 95f, s), 0f, 18f, Mathf.Lerp(2.5f, 6f, s), Mathf.Lerp(0.04f, 0.09f, s));
                streaks.SetColor(Gfx.A(Color.Lerp(StreakWarm, StormWhite, Mathf.InverseLerp(0.5f, 1f, s)), 0.75f * Mathf.Clamp01(lvl * 1.5f)));
                streaks.SetAmount(lvl * Mathf.InverseLerp(0.32f, 0.85f, s));
            }
            // sun glow swells with the flare; X pulses
            if (sunGlow != null)
            {
                float xk = Mathf.InverseLerp(0.6f, 1f, s);
                float grow = lvl * (s * 2.5f + xk * 4f * pulse);
                sunGlow.localScale = sunGlowScale * (1f + grow);
                Gfx.SetBase(sunGlowMat, Gfx.A(Color.Lerp(sunGlowColor, StormWhite, lvl * xk), Mathf.Min(1f, sunGlowColor.a + lvl * s * (0.35f + 0.3f * xk * pulse))));
            }
        }

        // X-flare flash: a full-screen white-violet veil right in front of the camera
        void PlaceFlash(Camera cam)
        {
            if (stormFlash <= 0.001f) { if (flashQuad != null && flashQuad.gameObject.activeSelf) flashQuad.gameObject.SetActive(false); return; }
            if (flashQuad == null)
            {
                flashMat = Gfx.Unlit(Gfx.A(StormWhite, 0f), Blend.Add, null, 0, false, 900, CullMode.Off);
                flashQuad = Gfx.MeshObj("Flare flash", MeshKit.Quad(), flashMat, transform, Vector3.zero, new Vector3(2f, 2f, 1f), false, false).transform;
            }
            flashQuad.gameObject.SetActive(true);
            var ct = cam.transform;
            flashQuad.SetPositionAndRotation(ct.position + ct.forward * (cam.nearClipPlane + 0.2f), ct.rotation);
            float f = stormFlash * stormFlash;   // sharp attack, soft tail
            Gfx.SetBase(flashMat, Gfx.A(StormWhite, f * 0.9f));
        }

        // Dust storm: Mission pulls the fog in (fogEnd -> 55 m) and dims the Sun; the sky follows the fog toward
        // the dust color, and wind-blown dust streaks hug the ground. Visual level creeps in during the warning,
        // peaks while the storm drags the player, fades over 2.5 s after. Fog start stays near the camera
        // (SetFog), so the player and the beacons (fog-proof) stay readable.
        float skyDust = -1f, dustLvl;
        static readonly Color DustStreak = new Color(1.00f, 0.80f, 0.60f);
        void TintSkyForDust()
        {
            if (skyMat == null || def.hazard != Hazard.DustStorm || !def.fog) return;
            var m = Game.I != null ? Game.I.mission : null;
            bool mine = m != null && m.w == this;
            float target = mine && m.dustActive ? 1f : mine && m.hazardPhase == 1 ? 0.25f : 0f;
            float rate = target < dustLvl ? 0.4f : target >= 1f ? 0.6f : 0.03f;
            dustLvl = Mathf.MoveTowards(dustLvl, target, rate * Time.deltaTime);
            if (streaks != null)
            {
                streaks.driven = true;
                Vector2 wd = land.duneDir.normalized;
                streaks.Shape(new Vector3(wd.x, -0.04f, wd.y), Mathf.Lerp(10f, 26f, dustLvl), 0.2f, Mathf.Lerp(2f, 7f, dustLvl), 2.2f, 0.07f);
                streaks.SetColor(Gfx.A(DustStreak, 0.22f + 0.3f * dustLvl));
                streaks.SetAmount(dustLvl * 0.85f);
            }
            float k = Mathf.Max(Mathf.Clamp01(Mathf.InverseLerp(def.fogEnd, 55f, RenderSettings.fogEndDistance)), dustLvl * 0.3f);
            if (Mathf.Abs(k - skyDust) < 0.003f) return;
            skyDust = k;
            float w = k * 0.85f;
            skyMat.SetColor("_Top", Color.Lerp(def.skyTop, def.fogColor * 0.8f, w));
            skyMat.SetColor("_Horizon", Color.Lerp(def.skyHorizon, def.fogColor, w));
            skyMat.SetColor("_Bottom", Color.Lerp(def.skyBottom, def.fogColor, w));
        }

        public DustDevil DevilAt(Vector3 p)
        {
            foreach (var d in devils)
            {
                Vector2 q = new Vector2(d.root.position.x - p.x, d.root.position.z - p.z);
                if (q.magnitude < 4f && d.cooldown <= 0f) return d;
            }
            return null;
        }

        public bool AnyPlumeErupting(Vector3 p, float range)
        {
            foreach (var pl in plumes)
                if (pl.erupting && (pl.root.position - p).magnitude < range) return true;
            return false;
        }
    }
}
