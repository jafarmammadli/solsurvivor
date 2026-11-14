using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AstroScout
{
    // Billboard smoke puffs from a fixed pool: each grows, drifts, slows down and fades out.
    public class Puffs
    {
        readonly Transform[] t; readonly Renderer[] r; readonly Vector3[] vel; readonly float[] age, life, s0, s1, drag;
        readonly Color[] col; readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        int next;

        public Puffs(Transform parent, Billboards bb, int count, Material mat)
        {
            t = new Transform[count]; r = new Renderer[count]; vel = new Vector3[count];
            age = new float[count]; life = new float[count]; s0 = new float[count]; s1 = new float[count]; drag = new float[count]; col = new Color[count];
            var q = MeshKit.Quad();
            for (int i = 0; i < count; i++)
            {
                var go = Gfx.MeshObj("Puff", q, mat, parent, Vector3.zero, Vector3.one, false, false);
                t[i] = go.transform; r[i] = go.GetComponent<Renderer>();
                go.SetActive(false); bb.items.Add(t[i]);
            }
        }

        public void Spawn(Vector3 worldPos, Vector3 v, float lifetime, float sizeFrom, float sizeTo, Color c, float drg = 1.2f)
        {
            int i = next; next = (next + 1) % t.Length;
            t[i].position = worldPos; vel[i] = v; age[i] = 0f; life[i] = lifetime; s0[i] = sizeFrom; s1[i] = sizeTo; col[i] = c; drag[i] = drg;
            t[i].localScale = Vector3.one * sizeFrom;
            t[i].gameObject.SetActive(true);
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < t.Length; i++)
            {
                if (!t[i].gameObject.activeSelf) continue;
                age[i] += dt;
                float k = age[i] / life[i];
                if (k >= 1f) { t[i].gameObject.SetActive(false); continue; }
                vel[i] *= Mathf.Max(0f, 1f - drag[i] * dt);
                t[i].position += vel[i] * dt;
                t[i].localScale = Vector3.one * Mathf.Lerp(s0[i], s1[i], Mathf.Sqrt(k));
                var c = col[i]; c.a *= Mathf.Min(1f, age[i] * 8f) * (1f - k) * (1f - k);
                mpb.SetColor(BaseColor, c); r[i].SetPropertyBlock(mpb);
            }
        }

        public void Clear() { foreach (var x in t) x.gameObject.SetActive(false); }
    }


    // The trip to the chosen world, modelled on NASA's Artemis I launch (16 Nov 2022): the Space Launch System
    // (SLS Block 1) with Orion on top, on Mobile Launcher 1 at Launch Complex 39B, Kennedy Space Center.
    // Order of events and mission-clock captions follow the real flight; the times are compressed.
    // Scale: 1 unit = 10 m. SLS is 98 m tall, the core stage 8.4 m wide, the launcher tower ~105 m above its deck.
    public class Travel
    {
        Transform root, padRoot, spaceRoot, earth, target, streaks;
        Transform rocket, core, las, icps, orion, armCaa, armIcps, armFwd, armMid;
        readonly Transform[] srb = new Transform[2], panels = new Transform[3], wings = new Transform[4];
        readonly Vector3[] srbHome = new Vector3[2], panelHome = new Vector3[3];
        Vector3 coreHome, lasHome, icpsHome, orionHome;
        // engine plumes
        readonly Transform[] rs25 = new Transform[4], srbFlame = new Transform[2], srbCore = new Transform[2];
        Transform srbGlow, rs25Glow, vacPlume, rl10, lasFlames;
        Material skyMat, starMat; Image fade; Light engineLight, sunLight; Puffs smoke;
        bool skip;
        readonly Billboards bb = new Billboards();
        static readonly Vector3 Origin = new Vector3(0, 20000f, 0);
        static readonly Vector3 SpaceAt = new Vector3(0, 0, 6000f);   // the orbit part of the trip, far from the pad

        const float DeckTop = 2.76f, StackBase = DeckTop + 0.12f;   // RS-25 and SRB nozzle exits sit on the launcher deck
        // timeline (scene seconds)
        const float RS25On = 0.9f, T0 = 2.0f, Cut = 5.6f, LasOff = 5.95f, Meco = 6.35f, CoreSep = 6.6f,
                    PanelsOff = 6.95f, ArraysOut = 7.15f, TliOn = 7.9f, TliOff = 8.8f, OrionSep = 8.95f, Total = 12.5f;

        static readonly Color SkyTop = new Color(0.22f, 0.45f, 0.82f), SkyHorizon = new Color(0.72f, 0.83f, 0.93f), SkyBottom = new Color(0.62f, 0.72f, 0.8f);
        static readonly Color SpTop = new Color(0.002f, 0.003f, 0.01f), SpHorizon = new Color(0.02f, 0.04f, 0.1f);

        public void Build()
        {
            root = Gfx.Obj("Travel", null, Origin).transform;
            Mats.Init();
            padRoot = Gfx.Obj("Pad 39B", root, Vector3.zero).transform;
            spaceRoot = Gfx.Obj("Orbit", root, SpaceAt).transform;

            starMat = Gfx.Unlit(Color.white, Blend.Add, Gfx.SoftDot(), 0, true, -50);
            Gfx.MeshObj("Stars", MeshKit.Stars(2200, 2500f, 7, 3f), starMat, root, Vector3.zero, Vector3.one, false, false);
            Gfx.MeshObj("Stars2", MeshKit.Stars(1400, 2500f, 8, 3f), starMat, root, Vector3.zero, Vector3.one, false, false).transform.localRotation = Quaternion.Euler(180, 0, 0);
            skyMat = Gfx.Sky(SkyTop, SkyHorizon, SkyBottom, new Vector3(0.6f, 0.35f, -0.4f), new Color(1f, 0.95f, 0.85f), 0.5f, 0.45f);

            BuildGround();
            BuildPad();
            BuildRocket();
            BuildSpace();

            smoke = new Puffs(root, bb, 900, Gfx.Unlit(Color.white, Blend.Alpha, Gfx.SoftDot(), 0, false, 8));

            sunLight = Gfx.Obj("Sun", root, Vector3.zero).AddComponent<Light>();
            sunLight.type = LightType.Directional; sunLight.color = new Color(1f, 0.96f, 0.9f);
            sunLight.shadows = LightShadows.Soft; sunLight.shadowStrength = 0.75f;
            sunLight.enabled = false;

            var f = UI.Fill(UI.Root, "Travel fade");
            fade = f.gameObject.AddComponent<Image>(); fade.color = new Color(0, 0, 0, 0); fade.raycastTarget = false;
            Show(false);
        }

        // ------------------------------------------------------------------ Kennedy Space Center, Florida
        // Flat coastal scrub, wetlands, the crawlerway to the west and the Atlantic to the east (+x, downrange).
        void BuildGround()
        {
            const float R = 280f;
            var sand = Gfx.Hex("#e6d8b2"); var scrubA = Gfx.Hex("#5f6f3c"); var scrubB = Gfx.Hex("#7c8350"); var wet = Gfx.Hex("#3e5a4c");
            var shallow = Gfx.Hex("#4c9fb3"); var deep = Gfx.Hex("#1f4f78"); var gravel = Gfx.Hex("#b7b1a3"); var asphalt = Gfx.Hex("#56585c");
            var tex = Gfx.TexParallel(512, 512, (px, py) =>
            {
                float x = (px + 0.5f) / 512f * 2f * R - R, z = (py + 0.5f) / 512f * 2f * R - R;
                float shore = 60f + Noise.Fbm2(z * 0.02f, 3.1f, 3, 11) * 22f;
                if (x > shore + 5f) return Color.Lerp(shallow, deep, Mathf.Clamp01((x - shore - 5f) / 60f));
                if (x > shore) return sand;
                float n = Noise.Fbm2(x * 0.06f, z * 0.06f, 4, 12), m = Noise.Fbm2(x * 0.018f, z * 0.018f, 3, 13);
                Color c = Color.Lerp(scrubA, scrubB, n);
                if (m < 0.36f) c = Color.Lerp(c, wet, Mathf.Clamp01((0.36f - m) * 6f));
                float d = Mathf.Sqrt(x * x + z * z);
                if (d < 13f) c = Color.Lerp(gravel, c, Mathf.Clamp01(d - 12f));                       // pad clearing
                if (Mathf.Abs(d - 14.5f) < 0.6f) c = asphalt;                                          // perimeter road
                if (x < -8f && Mathf.Abs(z) < 2.2f) c = Mathf.Abs(z) < 0.5f ? Color.Lerp(c, scrubB, 0.6f) : gravel;   // crawlerway lanes
                return c;
            }, true);
            Gfx.MeshObj("Florida", MeshKit.Disc(R, 96), Gfx.LitTex(tex, Color.white, 0.05f), padRoot, Vector3.zero, Vector3.one, false, true);
        }

        // ------------------------------------------------------------------ Launch Complex 39B + Mobile Launcher 1
        void BuildPad()
        {
            var concrete = Gfx.Lit(Gfx.Hex("#bdbab2"), 0.15f);
            var steel = Gfx.Lit(Gfx.Hex("#4b5058"), 0.35f, 0.3f);
            var steelLight = Gfx.Lit(Gfx.Hex("#737a84"), 0.3f, 0.3f);
            var dark = Gfx.Lit(Gfx.Hex("#1c1e22"), 0.2f);
            var white = Gfx.Lit(Gfx.Hex("#eef0f2"), 0.3f);

            // the raised hardstand (the pad sits ~15 m above the marsh) with the flame trench running north (+x here)
            Gfx.MeshObj("Hardstand", MeshKit.Cylinder(9f, 5.8f, 1.4f, 8, false, true, true), concrete, padRoot, Vector3.zero, Vector3.one, false, true);
            Gfx.Prim(PrimitiveType.Cube, dark, padRoot, new Vector3(4.6f, 1.15f, 0), new Vector3(7.5f, 0.55f, 1.9f), false);   // trench, open to the north side
            Gfx.Prim(PrimitiveType.Cube, dark, padRoot, new Vector3(8.3f, 0.55f, 0), new Vector3(1.6f, 1.1f, 2.2f), false);    // trench exit

            // Mobile Launcher 1: deck on six pedestals, exhaust holes for the core and the two boosters
            for (int i = 0; i < 6; i++)
                Gfx.Prim(PrimitiveType.Cube, concrete, padRoot, new Vector3(i < 3 ? -1.8f : 1.8f, 1.7f, -1.4f + (i % 3) * 1.4f), new Vector3(0.5f, 0.6f, 0.5f));
            Gfx.Prim(PrimitiveType.Cube, steel, padRoot, new Vector3(0, DeckTop - 0.38f, 0.3f), new Vector3(5f, 0.76f, 4.6f));
            Gfx.Prim(PrimitiveType.Cube, dark, padRoot, new Vector3(0, DeckTop + 0.002f, 0), new Vector3(2.1f, 0.01f, 0.95f), false);
            for (int i = 0; i < 2; i++)   // tail service mast umbilicals beside the core
                Gfx.Prim(PrimitiveType.Cube, steelLight, padRoot, new Vector3(i == 0 ? -0.35f : 0.35f, DeckTop + 0.35f, -0.75f), new Vector3(0.22f, 0.7f, 0.3f));

            // the launcher tower: square steel lattice beside the rocket, ~10.5 units above the deck
            const float tz = 1.75f, half = 0.6f, top = 10.6f, bay = 0.53f;
            var tower = Gfx.Obj("ML tower", padRoot, new Vector3(0, DeckTop, tz)).transform;
            for (int k = 0; k < 4; k++)
                Gfx.Prim(PrimitiveType.Cube, steel, tower, new Vector3(k % 2 == 0 ? -half : half, top * 0.5f, k < 2 ? -half : half), new Vector3(0.09f, top, 0.09f));
            int levels = Mathf.RoundToInt(top / bay);
            for (int l = 0; l <= levels; l++)
            {
                float y = l * bay;
                Gfx.Prim(PrimitiveType.Cube, l % 4 == 0 ? steelLight : steel, tower, new Vector3(0, y, -half), new Vector3(half * 2f, 0.05f, 0.05f), false);
                Gfx.Prim(PrimitiveType.Cube, steel, tower, new Vector3(0, y, half), new Vector3(half * 2f, 0.05f, 0.05f), false);
                Gfx.Prim(PrimitiveType.Cube, steel, tower, new Vector3(-half, y, 0), new Vector3(0.05f, 0.05f, half * 2f), false);
                Gfx.Prim(PrimitiveType.Cube, steel, tower, new Vector3(half, y, 0), new Vector3(0.05f, 0.05f, half * 2f), false);
                if (l == levels) break;
                // X-bracing on every face: it is what makes the tower read as a real lattice from far away
                float diagLen = Mathf.Sqrt(bay * bay + 4f * half * half), ang = Mathf.Atan2(bay, 2f * half) * Mathf.Rad2Deg;
                for (int f = 0; f < 4; f++)
                {
                    float sgn = (l + f) % 2 == 0 ? 1f : -1f;
                    var d = Gfx.Prim(PrimitiveType.Cube, steel, tower, Vector3.zero, new Vector3(diagLen, 0.03f, 0.03f), false).transform;
                    if (f < 2) { d.localPosition = new Vector3(0, y + bay * 0.5f, f == 0 ? -half : half); d.localRotation = Quaternion.Euler(0, 0, ang * sgn); }
                    else { d.localPosition = new Vector3(f == 2 ? -half : half, y + bay * 0.5f, 0); d.localRotation = Quaternion.Euler(0, 90f, ang * sgn); }
                }
            }
            Gfx.Prim(PrimitiveType.Cube, steelLight, tower, new Vector3(0.6f, top + 0.15f, 0), new Vector3(2.0f, 0.12f, 0.16f));   // jib crane on the roof
            Gfx.Prim(PrimitiveType.Sphere, Mats.GlowRed, tower, new Vector3(0, top + 0.35f, 0), Vector3.one * 0.14f, false);

            // swing arms, tower face -> rocket (heights in stack units above the nozzle exits)
            armCaa = Arm(tower, steelLight, 8.72f, 0.9f, true);    // crew access arm with the white room at Orion's hatch
            armIcps = Arm(tower, steelLight, 7.85f, 0.88f, false);  // upper stage umbilical
            armFwd = Arm(tower, steelLight, 6.65f, 0.73f, false);   // core stage forward skirt umbilical
            armMid = Arm(tower, steelLight, 4.75f, 0.73f, false);   // core stage intertank umbilical

            // three lightning towers (~180 m) joined by catenary wires over the pad
            Vector3[] lt = { new Vector3(10f, 0, -7f), new Vector3(-9.5f, 0, 6.5f), new Vector3(7f, 0, 10.5f) };
            for (int i = 0; i < 3; i++)
            {
                var t = Gfx.Obj("Lightning tower", padRoot, lt[i]).transform;
                Gfx.MeshObj("Mast", MeshKit.Cylinder(0.32f, 0.12f, 15.5f, 8, false, true, true), steelLight, t, Vector3.zero, Vector3.one, true, true);
                Gfx.MeshObj("Rod", MeshKit.Cylinder(0.05f, 0.02f, 2.6f, 6, false, true), white, t, new Vector3(0, 15.5f, 0), Vector3.one, false, false);
                Gfx.Prim(PrimitiveType.Sphere, Mats.GlowRed, t, new Vector3(0, 15.6f, 0), Vector3.one * 0.18f, false);
            }
            var wire = Gfx.Lit(Gfx.Hex("#2b2e33"), 0.2f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 a = lt[i] + Vector3.up * 15.4f, b = lt[(i + 1) % 3] + Vector3.up * 15.4f;
                Catenary(a, b, 4.5f, wire);
                Vector3 anchor = lt[i] + (lt[i] - Vector3.zero).normalized * 9f; anchor.y = 0;   // guy wire out to a ground anchor
                Catenary(a, anchor, 0.6f, wire);
            }

            // the 400 000-gallon water tower that feeds the sound-suppression deluge
            var wt = Gfx.Obj("Water tower", padRoot, new Vector3(-17f, 0, 16f)).transform;
            for (int k = 0; k < 4; k++)
            {
                var leg = Gfx.MeshObj("Leg", MeshKit.Cylinder(0.12f, 0.12f, 7.4f, 6, false, false), steelLight, wt, new Vector3(k % 2 == 0 ? -0.9f : 0.9f, 0, k < 2 ? -0.9f : 0.9f), Vector3.one).transform;
                leg.localRotation = Quaternion.Euler(k < 2 ? 4f : -4f, 0, k % 2 == 0 ? -4f : 4f);
            }
            Gfx.MeshObj("Riser", MeshKit.Cylinder(0.25f, 0.25f, 7.4f, 8, false, false), steelLight, wt, Vector3.zero, Vector3.one);
            Gfx.Prim(PrimitiveType.Sphere, white, wt, new Vector3(0, 8.4f, 0), new Vector3(2.8f, 2.4f, 2.8f));
        }

        Transform Arm(Transform tower, Material m, float stackY, float len, bool whiteRoom)
        {
            // pivot on the tower face nearest the rocket; the arm reaches toward -z (the rocket's axis)
            var pivot = Gfx.Obj("Arm", tower, new Vector3(-0.45f, StackBase - DeckTop + stackY, -0.6f)).transform;
            Gfx.Prim(PrimitiveType.Cube, m, pivot, new Vector3(0.12f, 0, -len * 0.5f), new Vector3(0.16f, 0.14f, len));
            if (whiteRoom) Gfx.Prim(PrimitiveType.Cube, Gfx.Lit(Gfx.Hex("#f4f4f2"), 0.3f), pivot, new Vector3(0.12f, 0.02f, -len + 0.05f), new Vector3(0.32f, 0.3f, 0.26f));
            return pivot;
        }

        // a sagging wire drawn as thin box segments
        void Catenary(Vector3 a, Vector3 b, float sag, Material m)
        {
            const int n = 10; Vector3 prev = a;
            for (int i = 1; i <= n; i++)
            {
                float k = i / (float)n; Vector3 p = Vector3.Lerp(a, b, k) + Vector3.down * sag * 4f * k * (1f - k);
                var s = Gfx.Prim(PrimitiveType.Cube, m, padRoot, (prev + p) * 0.5f, new Vector3(0.035f, 0.035f, (p - prev).magnitude), false).transform;
                s.localRotation = Quaternion.LookRotation(p - prev);
                prev = p;
            }
        }

        // ------------------------------------------------------------------ SLS Block 1 + Orion
        void BuildRocket()
        {
            var orange = Gfx.Lit(Gfx.Hex("#c96a2c"), 0.25f);          // core stage spray-on foam insulation
            var orangeDark = Gfx.Lit(Gfx.Hex("#9c4f20"), 0.3f);
            var white = Gfx.Lit(Gfx.Hex("#eef0f2"), 0.35f);
            var grey = Gfx.Lit(Gfx.Hex("#c4c7cc"), 0.4f, 0.2f);
            var dark = Gfx.Lit(Gfx.Hex("#25272b"), 0.4f, 0.3f);
            var nozzle = Gfx.Lit(Gfx.Hex("#3a3633"), 0.55f, 0.6f);
            var cmSkin = Gfx.Lit(Gfx.Hex("#a9adb3"), 0.45f, 0.3f);   // Orion crew module back shell
            var cells = Gfx.Lit(Gfx.Hex("#1c2a5c"), 0.75f, 0.2f);

            rocket = Gfx.Obj("SLS", root, Vector3.zero).transform;

            // core stage: 64.6 m x 8.4 m, four RS-25 engines in a square
            core = Part("Core stage", 3.4f, out coreHome);
            Add(core, MeshKit.Cylinder(0.42f, 0.42f, 6.65f, 32, true, false), orange, 0.15f);
            Add(core, MeshKit.Cylinder(0.425f, 0.425f, 0.06f, 32, false, false), orangeDark, 0.75f);   // engine section joint
            Add(core, MeshKit.Cylinder(0.428f, 0.428f, 0.34f, 32, false, false), orangeDark, 4.55f);   // intertank
            Add(core, MeshKit.Cylinder(0.42f, 0.27f, 0.82f, 32, false, true), white, 6.8f);             // launch vehicle stage adapter
            Add(core, MeshKit.Cylinder(0.43f, 0.43f, 0.04f, 32, true, false), dark, 0.13f);             // engine heat shield
            var bell = MeshKit.Cylinder(0.11f, 0.05f, 0.3f, 18, false, false);
            var rsFlameMesh = MeshKit.Cone(0.11f, 1f, 16);
            var rsMat = Gfx.Unlit(new Color(0.55f, 0.72f, 1f, 0.5f), Blend.Add, null, 0, false, 11);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.17f : 0.17f, z = i < 2 ? -0.17f : 0.17f;
                AddAt(core, bell, nozzle, new Vector3(x, -0.15f, z));
                var fl = Gfx.MeshObj("RS-25 plume", rsFlameMesh, rsMat, core, new Vector3(x, -0.15f - 3.4f, z), Vector3.one, false, false).transform;
                fl.localRotation = Quaternion.Euler(180, 0, 0); rs25[i] = fl;
            }
            rs25Glow = Glow(core, new Vector3(0, -0.9f - 3.4f, 0), new Color(0.75f, 0.85f, 1f, 0.55f), 1.6f);
            // in vacuum the four plumes merge into one wide, pale bell
            vacPlume = Gfx.MeshObj("Vacuum plume", MeshKit.Cylinder(0.3f, 2.2f, 4.5f, 24, false, false), Gfx.Unlit(new Color(0.55f, 0.65f, 0.95f, 0.09f), Blend.Add, null, 0, false, 10, UnityEngine.Rendering.CullMode.Off), core, new Vector3(0, -0.15f - 3.4f, 0), Vector3.one, false, false).transform;
            vacPlume.localRotation = Quaternion.Euler(180, 0, 0);

            // two five-segment solid rocket boosters, 54 m x 3.7 m
            var srbFlameMesh = MeshKit.Cone(0.2f, 1f, 18); var srbCoreMesh = MeshKit.Cone(0.13f, 1f, 14);
            var srbFlameMat = Gfx.Unlit(new Color(1f, 0.62f, 0.22f, 0.9f), Blend.Add, null, 0, false, 11);
            var srbCoreMat = Gfx.Unlit(new Color(1f, 0.96f, 0.82f), Blend.Add, null, 0, false, 12);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.64f : 0.64f;
                srb[i] = Part("Booster", 3.0f, out srbHome[i]); srb[i].localPosition += new Vector3(x, 0, 0); srbHome[i] = srb[i].localPosition;
                var b = srb[i];
                Add(b, MeshKit.Cylinder(0.25f, 0.19f, 0.4f, 24, true, false), white, 0.1f);    // aft skirt
                Add(b, MeshKit.Cylinder(0.185f, 0.185f, 5.0f, 24, false, false), white, 0.5f);
                for (int j = 1; j < 5; j++) Add(b, MeshKit.Cylinder(0.19f, 0.19f, 0.035f, 24, false, false), grey, 0.5f + j * 1.0f);   // segment joints
                Add(b, MeshKit.Cylinder(0.185f, 0.12f, 0.25f, 24, false, false), white, 5.5f);  // forward skirt
                Add(b, MeshKit.Cylinder(0.12f, 0.012f, 0.42f, 24, false, true), white, 5.75f);  // nose cone
                Add(b, MeshKit.Cylinder(0.14f, 0.07f, 0.22f, 18, false, false), nozzle, -0.12f);
                AddAt(b, null, grey, new Vector3(i == 0 ? 0.16f : -0.16f, 0.7f, 0), new Vector3(0.14f, 0.06f, 0.06f));   // attach struts
                AddAt(b, null, grey, new Vector3(i == 0 ? 0.16f : -0.16f, 5.35f, 0), new Vector3(0.14f, 0.06f, 0.06f));
                srbFlame[i] = Gfx.MeshObj("SRB plume", srbFlameMesh, srbFlameMat, b, new Vector3(0, -0.12f - 3.0f, 0), Vector3.one, false, false).transform;
                srbFlame[i].localRotation = Quaternion.Euler(180, 0, 0);
                srbCore[i] = Gfx.MeshObj("SRB core", srbCoreMesh, srbCoreMat, b, new Vector3(0, -0.12f - 3.0f, 0), Vector3.one, false, false).transform;
                srbCore[i].localRotation = Quaternion.Euler(180, 0, 0);
            }
            srbGlow = Glow(rocket, new Vector3(0, -1.6f, 0), new Color(1f, 0.72f, 0.35f, 0.9f), 6f);

            // interim cryogenic propulsion stage (hidden inside the stage adapter until the core separates)
            icps = Part("ICPS", 7.4f, out icpsHome);
            Add(icps, MeshKit.Cylinder(0.1f, 0.045f, 0.24f, 16, false, false), nozzle, 6.86f);   // RL10 engine
            AddAt(icps, MeshKit.IcoSphere(2, false), white, new Vector3(0, 7.2f, 0), new Vector3(0.36f, 0.24f, 0.36f));   // LOX tank
            Add(icps, MeshKit.Cylinder(0.25f, 0.25f, 0.72f, 28, true, true), white, 7.28f);       // LH2 tank
            Add(icps, MeshKit.Cylinder(0.27f, 0.27f, 0.08f, 28, false, false), grey, 8.0f);       // Orion stage adapter
            rl10 = Gfx.MeshObj("RL10 plume", MeshKit.Cone(0.09f, 1f, 14), Gfx.Unlit(new Color(0.6f, 0.75f, 1f, 0.55f), Blend.Add, null, 0, false, 11), icps, new Vector3(0, 6.86f - 7.4f, 0), Vector3.one, false, false).transform;
            rl10.localRotation = Quaternion.Euler(180, 0, 0);

            // Orion: European service module (inside three adapter panels), crew module, four solar array wings
            orion = Part("Orion", 8.5f, out orionHome);
            Add(orion, MeshKit.Cylinder(0.06f, 0.03f, 0.1f, 12, false, false), nozzle, 7.98f);   // main engine
            Add(orion, MeshKit.Cylinder(0.25f, 0.25f, 0.45f, 28, true, true), Mats.Metal, 8.08f);  // service module
            Add(orion, MeshKit.Cylinder(0.255f, 0.255f, 0.03f, 28, false, false), Gfx.Lit(Gfx.Hex("#4a3a2c"), 0.3f), 8.53f);   // heat shield
            Add(orion, MeshKit.Cylinder(0.25f, 0.1f, 0.33f, 28, false, true), cmSkin, 8.56f);     // crew module
            Add(orion, MeshKit.Cylinder(0.07f, 0.07f, 0.06f, 12, false, true), dark, 8.89f);      // docking hatch
            for (int i = 0; i < 4; i++)
            {
                var w = Gfx.Obj("Solar array", orion, new Vector3(0, 8.14f - 8.5f, 0)).transform;
                w.localRotation = Quaternion.Euler(0, 45f + i * 90f, 0);
                var hinge = Gfx.Obj("Hinge", w, new Vector3(0, 0, 0.26f)).transform;   // on the module wall
                for (int p = 0; p < 3; p++)
                    Gfx.Prim(PrimitiveType.Cube, cells, hinge, new Vector3(0, 0.02f, 0.13f + p * 0.24f), new Vector3(0.2f, 0.012f, 0.22f), false);
                wings[i] = hinge;
            }
            for (int i = 0; i < 3; i++)
            {
                float a0 = i * 120f, a1 = a0 + 120f;
                panels[i] = Part("Adapter panel", 8.3f, out panelHome[i]);
                var pm = ArcPanel(0.285f, 0.52f, a0, a1, 12);
                Gfx.MeshObj("Panel", pm, white, panels[i], new Vector3(0, 8.03f - 8.3f, 0), Vector3.one);
            }

            // launch abort system: ogive fairing over the crew module + abort tower
            las = Part("Launch abort system", 9.2f, out lasHome);
            Add(las, MeshKit.Cylinder(0.29f, 0.12f, 0.5f, 28, false, false), white, 8.53f);
            Add(las, MeshKit.Cylinder(0.12f, 0.07f, 0.12f, 20, false, false), white, 9.03f);
            Add(las, MeshKit.Cylinder(0.07f, 0.07f, 0.42f, 16, false, false), white, 9.15f);      // abort motor
            for (int i = 0; i < 4; i++)
            {
                var n = AddAt(las, MeshKit.Cylinder(0.035f, 0.02f, 0.08f, 8, false, false), dark, Quaternion.Euler(0, i * 90f + 45f, 0) * new Vector3(0, 0, 0.07f) + Vector3.up * 9.42f);
                n.localRotation = Quaternion.Euler(0, i * 90f + 45f, 0) * Quaternion.Euler(-130f, 0, 0);
            }
            Add(las, MeshKit.Cylinder(0.068f, 0.068f, 0.13f, 16, false, false), dark, 9.57f);     // attitude control motor
            Add(las, MeshKit.Cylinder(0.065f, 0.01f, 0.22f, 16, false, true), white, 9.7f);       // jettison motor + nose
            lasFlames = Gfx.Obj("Jettison motor", las, new Vector3(0, 9.66f - 9.2f, 0)).transform;
            var jm = Gfx.Unlit(new Color(1f, 0.75f, 0.4f, 0.9f), Blend.Add, null, 0, false, 12);
            for (int i = 0; i < 4; i++)
            {
                var j = Gfx.MeshObj("Jet", MeshKit.Cone(0.03f, 0.35f, 8), jm, lasFlames, Vector3.zero, Vector3.one, false, false).transform;
                j.localRotation = Quaternion.Euler(0, i * 90f, 0) * Quaternion.Euler(150f, 0, 0);
            }

            engineLight = Gfx.Obj("Engine light", rocket, new Vector3(0, -1.0f, 0)).AddComponent<Light>();
            engineLight.type = LightType.Point; engineLight.color = new Color(1f, 0.7f, 0.38f); engineLight.range = 30f; engineLight.intensity = 0f; engineLight.shadows = LightShadows.None;
        }

        // A detachable part: its pivot sits at stack height pivotY so it tumbles about its own middle.
        Transform Part(string name, float pivotY, out Vector3 home)
        {
            var t = Gfx.Obj(name, rocket, new Vector3(0, pivotY, 0)).transform; home = t.localPosition; return t;
        }
        // child mesh whose base sits at stack height y
        Transform Add(Transform part, Mesh m, Material mat, float y)
        {
            return Gfx.MeshObj("Mesh", m, mat, part, new Vector3(0, y - part.localPosition.y, 0), Vector3.one).transform;
        }
        Transform AddAt(Transform part, Mesh m, Material mat, Vector3 stackPos, Vector3? scale = null)
        {
            var p = stackPos - new Vector3(0, part.localPosition.y, 0);
            if (m == null) return Gfx.Prim(PrimitiveType.Cube, mat, part, p, scale ?? Vector3.one).transform;
            return Gfx.MeshObj("Mesh", m, mat, part, p, scale ?? Vector3.one).transform;
        }
        Transform Glow(Transform parent, Vector3 pos, Color c, float size)
        {
            var g = Gfx.MeshObj("Glow", MeshKit.Quad(), Gfx.Unlit(c, Blend.Add, Gfx.SoftDot(), 0, false, 13), parent, pos, Vector3.one * size, false, false).transform;
            bb.items.Add(g); return g;
        }

        // curved shell panel (part of a cylinder), outward-facing, base at y = 0
        static Mesh ArcPanel(float r, float h, float a0, float a1, int seg)
        {
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad;
                v.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); v.Add(new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2; Vector3 o = (v[a] + v[a + 2]) * 0.5f; o.y = 0;
                MeshKit.Tri(t, v, a, a + 1, a + 3, o); MeshKit.Tri(t, v, a, a + 3, a + 2, o);
                MeshKit.Tri(t, v, a, a + 3, a + 1, -o); MeshKit.Tri(t, v, a, a + 2, a + 3, -o);   // inside too: seen once the panel flies off
            }
            return MeshKit.Flat(v, t);
        }

        // ------------------------------------------------------------------ orbit: Earth below, the target ahead
        void BuildSpace()
        {
            var sphere = MeshKit.Sphere(64, 96);
            earth = Gfx.MeshObj("Earth", sphere, Gfx.LitTex(PlanetTex.Get("earth", 1024), Color.white, 0.35f), spaceRoot, new Vector3(0, -162f, 30f), Vector3.one * 300f, false, false).transform;
            earth.localRotation = Quaternion.Euler(97f, 59f, 348f);   // found by sampling the texture: open ocean and clouds under the orbit shots
            // thin blue atmosphere: back faces of two slightly larger shells show as a glowing band at the limb
            Gfx.MeshObj("Atmosphere", sphere, Gfx.Unlit(new Color(0.35f, 0.6f, 1f, 0.3f), Blend.Add, null, 0, false, 5, UnityEngine.Rendering.CullMode.Front), earth, Vector3.zero, Vector3.one * 1.006f, false, false);
            Gfx.MeshObj("Atmosphere 2", sphere, Gfx.Unlit(new Color(0.15f, 0.3f, 0.8f, 0.18f), Blend.Add, null, 0, false, 6, UnityEngine.Rendering.CullMode.Front), earth, Vector3.zero, Vector3.one * 1.016f, false, false);
            target = Gfx.MeshObj("Target", MeshKit.Sphere(48, 64), Gfx.LitTex(PlanetTex.Get("moon", 256), Color.white, 0.2f), spaceRoot, new Vector3(900f, 20f, 0f), Vector3.one * 40f, false, false).transform;

            streaks = Gfx.Obj("Speed lines", spaceRoot, Vector3.zero).transform;
            var sm = Gfx.Unlit(new Color(0.7f, 0.85f, 1f, 0.4f), Blend.Add, Gfx.SoftDot(), 0, false, 12);
            var q = MeshKit.Quad(); var r = new Rand(4);
            for (int i = 0; i < 60; i++)
            {
                var p = r.InCircle(25f);
                var s = Gfx.MeshObj("Line", q, sm, streaks, new Vector3(r.R(0, 300), p.x, p.y), Vector3.one, false, false).transform;
                s.localScale = new Vector3(6f, 0.1f, 1f);
            }
        }

        public void Show(bool on)
        {
            root.gameObject.SetActive(on);
            if (sunLight != null) sunLight.enabled = on;
        }

        public void ClearFade() { fade.color = new Color(0, 0, 0, 0); }

        public void Skip() { skip = true; }

        public void Tick(float dt, Camera cam) { bb.Face(cam); }

        void ResetRocket()
        {
            rocket.SetParent(padRoot, false);
            rocket.localPosition = new Vector3(0, StackBase, 0); rocket.localRotation = Quaternion.identity;
            Home(core, coreHome); Home(las, lasHome); Home(icps, icpsHome); Home(orion, orionHome);
            for (int i = 0; i < 2; i++) Home(srb[i], srbHome[i]);
            for (int i = 0; i < 3; i++) Home(panels[i], panelHome[i]);
            foreach (var w in wings) { w.localRotation = Quaternion.Euler(-90f, 0, 0); w.gameObject.SetActive(false); }   // folded flat against the module
            armCaa.localRotation = armIcps.localRotation = armFwd.localRotation = armMid.localRotation = Quaternion.identity;
            smoke.Clear();
            SetEngines(0f, 0f, 0f, 0f);
            rl10.gameObject.SetActive(false); lasFlames.gameObject.SetActive(false); vacPlume.gameObject.SetActive(false);
            padRoot.gameObject.SetActive(true);
            earth.gameObject.SetActive(false); target.gameObject.SetActive(false); streaks.gameObject.SetActive(false);
        }

        void Home(Transform t, Vector3 p)
        {
            t.SetParent(rocket, false); t.localPosition = p; t.localRotation = Quaternion.identity; t.gameObject.SetActive(true);
        }

        void Detach(Transform t, Transform to) { t.SetParent(to, true); }

        // rs: RS-25 thrust 0..1, sr: booster thrust 0..1, t: time (flicker), stretch: longer plumes as the air thins
        void SetEngines(float rs, float sr, float t, float stretch)
        {
            float n = Mathf.PerlinNoise(t * 21f, 0.3f), n2 = Mathf.PerlinNoise(0.7f, t * 27f);
            for (int i = 0; i < 4; i++)
            {
                rs25[i].gameObject.SetActive(rs > 0.01f);
                rs25[i].localScale = new Vector3(rs, rs * (1.5f + n * 0.4f) * stretch, rs);
            }
            rs25Glow.gameObject.SetActive(rs > 0.01f); rs25Glow.localScale = Vector3.one * (1.4f + n2 * 0.3f) * rs;
            for (int i = 0; i < 2; i++)
            {
                bool on = sr > 0.01f && srb[i].parent == rocket;
                srbFlame[i].gameObject.SetActive(on); srbCore[i].gameObject.SetActive(on);
                srbFlame[i].localScale = new Vector3(sr * (1.05f + n * 0.12f), sr * (5.5f + n * 1.2f) * stretch, sr * (1.05f + n * 0.12f));
                srbCore[i].localScale = new Vector3(sr, sr * (3.4f + n2 * 0.8f) * stretch, sr);
            }
            bool boostersOn = sr > 0.01f && srb[0].parent == rocket;
            srbGlow.gameObject.SetActive(boostersOn); srbGlow.localScale = Vector3.one * (5.5f + n2 * 1.5f) * sr;
            engineLight.intensity = (boostersOn ? sr * (14f + n * 6f) : 0f) + rs * 2.5f;
        }

        void Caption(string s) { Game.I.screens.TravelCaption(s); }

        public IEnumerator Play(string worldId, Camera cam, Light sun)
        {
            skip = false;
            var def = Data.Get(worldId);
            // daytime at Kennedy: blue sky, Florida haze, warm morning sun from the east
            if (sun != null) sun.enabled = false;
            if (skyMat != null) { RenderSettings.skybox = skyMat; cam.clearFlags = CameraClearFlags.Skybox; }
            else { cam.clearFlags = CameraClearFlags.SolidColor; }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f; RenderSettings.fogEndDistance = 330f;
            cam.farClipPlane = 6000f; cam.nearClipPlane = 0.2f; cam.fieldOfView = 31f;
            sunLight.enabled = true; sunLight.intensity = 1.6f; sunLight.transform.rotation = Quaternion.Euler(32f, -58f, 0);
            target.GetComponent<Renderer>().sharedMaterial.SetTexture("_BaseMap", PlanetTex.Get(worldId, 256));
            float tSize = def.travelSize;
            ResetRocket();
            fade.transform.SetAsLastSibling();
            var screens = Game.I.screens;

            float t = 0f, smokeAcc = 0f, trailAcc = 0f, pitch = 0f; int countShown = -1, cap = -1;
            bool rsLit = false, launched = false, sepSrb = false, inSpace = false, lasGone = false, coreGone = false, panelsGone = false, icpsGone = false;
            Vector3 vel = Vector3.zero, lasVel = Vector3.zero, coreVel = Vector3.zero, icpsVel = Vector3.zero;
            Vector3[] sv = new Vector3[2], sSpin = new Vector3[2], pv = new Vector3[3], pSpin = new Vector3[3];
            Vector3 groundCam = Origin + new Vector3(-21f, 2.2f, -19.5f);
            string dest = def.name;
            float cruiseX = 0f;

            while (t < Total && !skip)
            {
                float dt = Time.deltaTime;
                // ---- countdown and captions on the mission clock
                int count = t < 0.6f ? 3 : t < 1.2f ? 2 : t < T0 - 0.2f ? 1 : 0;
                if (count != countShown && t < T0 + 0.8f)
                {
                    countShown = count;
                    screens.TravelCountdown(count > 0 ? count.ToString() : Loc.T("liftoff"));
                    if (count > 0) Sfx.Beep();
                }
                if (t >= T0 + 0.8f && countShown != -2) { countShown = -2; screens.TravelCountdown(null); }
                int c = t < RS25On ? 0 : t < T0 ? 1 : t < T0 + 0.9f ? 2 : t < 4.6f ? 3 : t < LasOff ? 4 : t < Meco ? 5 : t < ArraysOut ? 6 : t < TliOn ? 7 : t < OrionSep ? 8 : 9;
                if (c != cap)
                {
                    cap = c;
                    string[] caps = {
                        "T−10 s · Launch Complex 39B, Kennedy Space Center",
                        "T−6.4 s · Four RS-25 core stage engines ignite",
                        "T−0 · Solid rocket boosters ignite. Liftoff!",
                        "T+8 s · SLS clears the launch tower",
                        "T+2:12 · Solid rocket boosters separate",
                        "T+3:15 · Launch abort system jettisoned",
                        "T+8:10 · Core stage engines cut off and separate",
                        "T+18 min · Orion unfolds its four solar arrays",
                        "T+1 h 28 min · Upper stage burn: leaving Earth orbit",
                        "T+2 h · Orion separates and heads for " + dest };
                    Caption(caps[c]);
                }

                // ---- engines
                if (!rsLit && t >= RS25On) { rsLit = true; }
                if (!launched && t >= T0) { launched = true; Sfx.Launch(); }
                float rs = t < RS25On ? 0f : t < Meco ? Mathf.Clamp01((t - RS25On) / 0.4f) : 0f;
                float sr = t < T0 ? 0f : Mathf.Clamp01((t - T0) / 0.15f);
                float shake = 0f;

                if (!inSpace)
                {
                    // ---- the pad and the climb: thrust lifts ~2.4x the stack's weight at first, then it keeps speeding up
                    float lt = Mathf.Max(0f, t - T0);
                    float speed = launched ? 4.4f * lt + 14f * lt * lt * lt : 0f;
                    if (lt > 0.8f) pitch = 38f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 3.4f, lt));   // pitch over east, toward the ocean
                    rocket.localRotation = Quaternion.Euler(0, 0, -pitch);
                    vel = rocket.up * speed;
                    rocket.localPosition += vel * dt;
                    float alt = rocket.localPosition.y - StackBase;
                    SetEngines(rs, sr, t, 1f + Mathf.Clamp01(alt / 120f) * 1.2f);

                    // arms: crew access arm retracts during the countdown, umbilicals swing away at T-0
                    armCaa.localRotation = Quaternion.Euler(0, -Mathf.SmoothStep(0f, 80f, Mathf.InverseLerp(0.1f, 1.4f, t)), 0);
                    float swing = Mathf.SmoothStep(0f, 70f, Mathf.InverseLerp(T0 - 0.15f, T0 + 0.35f, t));
                    armIcps.localRotation = armFwd.localRotation = armMid.localRotation = Quaternion.Euler(0, -swing, 0);

                    // sky darkens to black and stars come out as the rocket climbs
                    float up = Mathf.Clamp01(alt / 260f);
                    SetSky(up);

                    // ---- smoke: deluge steam at RS-25 start, then the booster cloud pouring out of the flame trench
                    smokeAcc += dt * (rs > 0f ? 70f : 0f) + dt * sr * (alt < 30f ? 230f : 0f);
                    while (smokeAcc >= 1f)
                    {
                        smokeAcc -= 1f;
                        if (sr > 0f && alt < 30f && Random.value < 0.3f)
                        {
                            // the exhaust cloud rolling out over the pad in every direction
                            float ang = Random.value * Mathf.PI * 2f, sp = Random.Range(6f, 14f);
                            smoke.Spawn(Origin + new Vector3(Mathf.Cos(ang) * 4f, 1.6f, Mathf.Sin(ang) * 4f), new Vector3(Mathf.Cos(ang) * sp, Random.Range(0.5f, 3f), Mathf.Sin(ang) * sp),
                                Random.Range(4f, 6f), 3f, Random.Range(9f, 18f), new Color(0.93f, 0.93f, 0.92f, 0.75f), 0.55f);
                        }
                        else if (sr <= 0f || Random.value < 0.25f)
                        {
                            float ang = Random.value * Mathf.PI * 2f, sp = Random.Range(1.5f, 4.5f);
                            smoke.Spawn(Origin + new Vector3(Mathf.Cos(ang) * 2.4f, DeckTop - 0.4f, Mathf.Sin(ang) * 2.2f), new Vector3(Mathf.Cos(ang) * sp, Random.Range(0.5f, 2.5f), Mathf.Sin(ang) * sp),
                                Random.Range(3f, 4.5f), 1.5f, Random.Range(4f, 9f), new Color(0.97f, 0.97f, 0.98f, 0.6f), 0.6f);
                        }
                        else
                        {
                            float sp = Random.Range(10f, 22f);
                            Color g = Color.Lerp(new Color(0.95f, 0.94f, 0.92f, 0.8f), new Color(0.72f, 0.72f, 0.72f, 0.8f), Random.value * 0.6f);
                            smoke.Spawn(Origin + new Vector3(8.6f, 0.8f, Random.Range(-0.8f, 0.8f)), new Vector3(sp, Random.Range(0.5f, 4f), Random.Range(-5f, 5f)),
                                Random.Range(4f, 6.5f), 2.5f, Random.Range(10f, 22f), g, 0.5f);
                        }
                    }
                    // exhaust trail: the boosters leave a thick white column
                    if (sr > 0f && srb[0].parent == rocket)
                    {
                        trailAcc += dt * 120f;
                        while (trailAcc >= 1f)
                        {
                            trailAcc -= 1f;
                            Vector3 nz = rocket.position - rocket.up * (1.2f + Random.value * 1.5f) + rocket.right * (Random.value < 0.5f ? -0.64f : 0.64f);
                            smoke.Spawn(nz + Random.insideUnitSphere * 0.3f, -vel * 0.05f + Random.insideUnitSphere * 0.6f, Random.Range(4f, 6f), 1.2f, Random.Range(4f, 7.5f) + alt * 0.03f,
                                new Color(0.94f, 0.93f, 0.91f, 0.7f), 0.3f);
                        }
                    }

                    // ---- booster separation at T+2:12: small separation motors fire, the boosters fall away outward
                    if (!sepSrb && t >= 4.6f)
                    {
                        sepSrb = true; Sfx.Whoosh();
                        for (int i = 0; i < 2; i++)
                        {
                            Detach(srb[i], padRoot);
                            sv[i] = vel * 0.8f + rocket.right * (i == 0 ? -5f : 5f);
                            sSpin[i] = new Vector3(Random.Range(-30f, 30f), 0, i == 0 ? 50f : -50f);
                            for (int k = 0; k < 10; k++)
                                smoke.Spawn(srb[i].position + srb[i].up * (k < 5 ? 2.8f : -2.6f) + Random.insideUnitSphere * 0.3f, Random.insideUnitSphere * 3f, 1.2f, 0.4f, 2.4f, new Color(1f, 0.92f, 0.8f, 0.8f), 1.5f);
                        }
                    }
                    if (sepSrb)
                        for (int i = 0; i < 2; i++)
                        {
                            sv[i] += Vector3.down * 12f * dt;
                            srb[i].position += sv[i] * dt; srb[i].Rotate(sSpin[i] * dt, UnityEngine.Space.Self);
                        }

                    // ---- cameras: a ground tracking camera on the pad, then a long chase behind the climbing rocket
                    if (lt < 1.9f)
                    {
                        float push = Mathf.Lerp(1.04f, 1f, Mathf.Clamp01(t / T0));
                        Vector3 look = launched ? rocket.position + rocket.up * 4.8f : Origin + new Vector3(0, 7.6f, 0.4f);
                        cam.transform.position = Origin + (groundCam - Origin) * push;
                        cam.transform.LookAt(look);
                        cam.fieldOfView = Mathf.Lerp(31f, 20f, Mathf.SmoothStep(0f, 1f, lt / 1.9f));
                        shake = rs * 0.02f + sr * 0.06f;
                    }
                    else
                    {
                        float k = Mathf.Clamp01((lt - 1.9f) / 1.7f);
                        cam.fieldOfView = 45f;
                        Vector3 off = new Vector3(-6.5f - k * 3f, -9f - k * 4f, -11f - k * 2f);
                        cam.transform.position = rocket.position + off;
                        cam.transform.LookAt(rocket.position + rocket.up * 3.5f);
                        shake = 0.03f;
                    }

                    // ---- cut to orbit
                    if (t >= Cut)
                    {
                        inSpace = true;
                        padRoot.gameObject.SetActive(false);
                        for (int i = 0; i < 2; i++) srb[i].gameObject.SetActive(false);
                        rocket.SetParent(spaceRoot, false);
                        rocket.localPosition = Vector3.zero; rocket.localRotation = Quaternion.Euler(0, 0, -84f);   // nearly horizontal, nose east
                        earth.gameObject.SetActive(true); target.gameObject.SetActive(true);
                        target.localPosition = new Vector3(900f, 25f, 40f); target.localScale = Vector3.one * tSize;
                        smoke.Clear(); SetSky(1f);
                        RenderSettings.fog = false;
                        sunLight.transform.rotation = Quaternion.Euler(20f, 60f, 0); sunLight.intensity = 1.6f;   // from behind the camera: Orion and the target are lit, not silhouettes
                        vacPlume.gameObject.SetActive(true);
                    }
                }
                else
                {
                    // ---- in orbit: the stack stays put, the camera rides along; parts drift away in the stack's frame
                    float st = t - Cut;
                    earth.Rotate(Vector3.right, dt * 1.2f, UnityEngine.Space.World);   // ground track slides under us
                    SetEngines(rs, 0f, t, 2.4f);
                    vacPlume.gameObject.SetActive(rs > 0.01f);
                    if (vacPlume.gameObject.activeSelf) vacPlume.localScale = Vector3.one * rs * (0.95f + Mathf.PerlinNoise(t * 9f, 1f) * 0.1f);

                    if (!lasGone && t >= LasOff)
                    {
                        lasGone = true; Detach(las, spaceRoot); lasFlames.gameObject.SetActive(true); lasVel = rocket.up * 2f; Sfx.Whoosh();
                    }
                    if (lasGone && las.gameObject.activeSelf)
                    {
                        lasVel += rocket.up * 40f * dt; las.position += lasVel * dt;
                        if ((las.position - rocket.position).magnitude > 200f) las.gameObject.SetActive(false);
                    }
                    if (!coreGone && t >= CoreSep)
                    {
                        coreGone = true; Detach(core, spaceRoot); coreVel = -rocket.up * 3.2f + Vector3.down * 0.6f;
                        for (int k = 0; k < 10; k++) smoke.Spawn(rocket.position + rocket.up * 6.85f + Random.insideUnitSphere * 0.4f, Random.insideUnitSphere * 1.5f, 1f, 0.3f, 1.6f, new Color(1f, 1f, 1f, 0.7f), 1.2f);
                    }
                    if (coreGone) { core.position += coreVel * dt; core.Rotate(new Vector3(4f, 0, 6f) * dt, UnityEngine.Space.Self); }
                    if (!panelsGone && t >= PanelsOff)
                    {
                        panelsGone = true;
                        for (int i = 0; i < 3; i++)
                        {
                            Detach(panels[i], spaceRoot);
                            float a = (i * 120f + 60f) * Mathf.Deg2Rad;
                            Vector3 outw = rocket.rotation * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                            pv[i] = outw * 2.2f - rocket.up * 0.4f; pSpin[i] = new Vector3(Random.Range(-60f, 60f), Random.Range(-60f, 60f), Random.Range(-60f, 60f));
                        }
                        foreach (var w in wings) w.gameObject.SetActive(true);
                    }
                    if (panelsGone) for (int i = 0; i < 3; i++) { panels[i].position += pv[i] * dt; panels[i].Rotate(pSpin[i] * dt, UnityEngine.Space.Self); }
                    // solar arrays: hinge out from flat against the module to straight out, like Orion's X-wing
                    float wk = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ArraysOut, ArraysOut + 0.8f, t));
                    foreach (var w in wings) w.localRotation = Quaternion.Euler(Mathf.Lerp(-90f, 0f, wk), 0, 0);

                    bool tli = t >= TliOn && t < TliOff;
                    rl10.gameObject.SetActive(tli && !icpsGone);
                    if (tli) rl10.localScale = new Vector3(1f, 2.2f + Mathf.PerlinNoise(t * 15f, 2f) * 0.6f, 1f);
                    if (!icpsGone && t >= OrionSep)
                    {
                        icpsGone = true; Detach(icps, spaceRoot); icpsVel = -rocket.up * 1.2f;
                    }
                    if (icpsGone) { icps.position += icpsVel * dt; icps.Rotate(new Vector3(0, 0, 8f) * dt, UnityEngine.Space.Self); }

                    // cameras: side view of the stack over Earth's limb, then swing behind Orion as it heads out
                    Vector3 mid = rocket.position + rocket.up * 7.6f;
                    Vector3 side = mid + new Vector3(-0.5f, 1.4f, -6.2f);
                    if (t < OrionSep)
                    {
                        float pull = Mathf.InverseLerp(Cut, CoreSep, t);
                        Vector3 sidePos = Vector3.Lerp(rocket.position + rocket.up * 4.8f + new Vector3(0, 2.2f, -11.5f), side, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CoreSep, ArraysOut + 0.4f, t)));
                        cam.transform.position = sidePos; cam.fieldOfView = 45f;
                        cam.transform.LookAt(Vector3.Lerp(rocket.position + rocket.up * 4.8f, mid, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CoreSep, ArraysOut + 0.4f, t))) + Vector3.down * 0.8f * (1f - pull));
                    }
                    else
                    {
                        // ---- cruise toward the destination
                        float a = Mathf.Clamp01((t - OrionSep) / (Total - OrionSep));
                        cruiseX += dt * (40f + a * 320f);
                        orion.position = spaceRoot.position + rocket.rotation * (orionHome) + Vector3.right * cruiseX;
                        Vector3 o = orion.position;
                        float bk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - OrionSep) / 1.1f));
                        Vector3 chase = o + new Vector3(-7.5f, 1.5f, 1.2f);   // right behind Orion, slightly right: clear of the fact cards on the left
                        cam.transform.position = Vector3.Lerp(side + Vector3.right * cruiseX, chase, bk);
                        cam.transform.LookAt(Vector3.Lerp(o, o + Vector3.right * 40f + Vector3.up * 1.6f + Vector3.forward * 1.5f, bk));
                        streaks.gameObject.SetActive(a > 0.15f);
                        streaks.position = o;
                        foreach (Transform s in streaks)
                        {
                            var lp = s.localPosition; lp.x -= dt * 240f; if (lp.x < -40f) lp.x += 320f; s.localPosition = lp;
                        }
                    }
                }

                smoke.Tick(dt);
                bb.Face(cam);
                if (shake > 0f) cam.transform.position += Random.insideUnitSphere * shake;
                float tc = Total - OrionSep;
                screens.TravelProgress(t / Total, t > OrionSep + tc * 0.72f ? 3 : t > OrionSep + tc * 0.42f ? 2 : t > OrionSep + tc * 0.12f ? 1 : 0);
                if (t > Total - 0.8f) fade.color = new Color(0, 0, 0, (t - (Total - 0.8f)) / 0.8f);
                t += dt;
                yield return null;
            }
            screens.TravelCountdown(null); Caption(null);
            if (skip) screens.TravelProgress(1f, 3);
            fade.color = Color.black;
            SetEngines(0f, 0f, 0f, 1f);
            RenderSettings.fog = false;
            yield return null;
        }

        // 0 = Florida daytime, 1 = black space with stars
        void SetSky(float k)
        {
            float e = Mathf.SmoothStep(0f, 1f, k);
            if (skyMat != null)
            {
                skyMat.SetColor("_Top", Color.Lerp(SkyTop, SpTop, Mathf.Sqrt(e)));
                skyMat.SetColor("_Horizon", Color.Lerp(SkyHorizon, SpHorizon, e));
                skyMat.SetColor("_Bottom", Color.Lerp(SkyBottom, SpTop, e));
                skyMat.SetFloat("_SunGlow", Mathf.Lerp(0.5f, 0f, e));   // no hazy glow once in space
            }
            Gfx.SetBase(starMat, Color.Lerp(Color.black, Color.white, Mathf.InverseLerp(0.55f, 1f, e)));
            RenderSettings.ambientLight = Color.Lerp(new Color(0.48f, 0.55f, 0.66f), new Color(0.08f, 0.085f, 0.11f), e);
            RenderSettings.fogColor = Color.Lerp(new Color(0.76f, 0.84f, 0.92f), new Color(0.05f, 0.07f, 0.12f), e);
        }

        public IEnumerator FadeIn()
        {
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 1.8f) { fade.color = new Color(0, 0, 0, a); yield return null; }
            fade.color = new Color(0, 0, 0, 0);
        }
    }
}
