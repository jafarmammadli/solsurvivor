using UnityEngine;

namespace AstroScout
{
    // Shared materials used by many models (created once per session).
    public static class Mats
    {
        public static Material White, Gray, Dark, Metal, Gold, Glass, GlowCyan, GlowOrange, GlowGreen, GlowRed, GlowWhite, Panel, Yellow, Black, Ice, IceGlow;
        static bool ready;

        public static void Init()
        {
            if (ready) return;
            White = Gfx.Lit(Gfx.Hex("#f2f4f8"), 0.35f);
            Gray = Gfx.Lit(Gfx.Hex("#8c939e"), 0.3f);
            Dark = Gfx.Lit(Gfx.Hex("#2a2f3a"), 0.4f);
            Metal = Gfx.Lit(Gfx.Hex("#b8c0cc"), 0.7f, 0.8f);
            Gold = Gfx.Lit(Gfx.Hex("#e8b94a"), 0.75f, 0.9f);
            Glass = Gfx.Emissive(Gfx.Hex("#1a2a44"), Gfx.Hex("#3a8fd0"), 0.6f);
            GlowCyan = Gfx.Emissive(Gfx.Hex("#4cc9f0"), Gfx.Hex("#4cc9f0"), 2.2f);
            GlowOrange = Gfx.Emissive(Gfx.Hex("#ff9f43"), Gfx.Hex("#ff8a2a"), 2.5f);
            GlowGreen = Gfx.Emissive(Gfx.Hex("#5ddc8a"), Gfx.Hex("#5ddc8a"), 2.2f);
            GlowRed = Gfx.Emissive(Gfx.Hex("#ff5d5d"), Gfx.Hex("#ff4040"), 2.4f);
            GlowWhite = Gfx.Emissive(Color.white, Color.white, 1.6f);
            Yellow = Gfx.Lit(Gfx.Hex("#ffc93c"), 0.35f);
            Black = Gfx.Lit(Gfx.Hex("#14161c"), 0.5f);
            Ice = Gfx.Lit(Gfx.Hex("#dff4ff"), 0.85f);
            IceGlow = Gfx.Emissive(Gfx.Hex("#bfe9ff"), Gfx.Hex("#7fd0ff"), 1.4f);
            var panelTex = Gfx.Tex(64, 64, (x, y) =>
            {
                bool line = x % 16 == 0 || y % 16 == 0;
                return line ? new Color(0.55f, 0.62f, 0.75f) : new Color(0.08f, 0.16f, 0.36f);
            }, true, TextureWrapMode.Repeat);
            Panel = Gfx.LitTex(panelTex, Color.white, 0.75f);
            ready = true;
        }
    }

    public static class Models
    {
        static GameObject P(PrimitiveType t, Material m, Transform parent, Vector3 pos, Vector3 scale, bool shadows = true)
        {
            return Gfx.Prim(t, m, parent, pos, scale, shadows);
        }

        // ---------------------------------------------------------- base pieces
        public static Transform Lander(Transform parent, Color accent)
        {
            var root = Gfx.Obj("Lander", parent, Vector3.zero).transform;
            var acc = Gfx.Lit(accent, 0.4f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f; var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Gfx.Rod(dir * 1.2f + Vector3.up * 1.6f, dir * 2.6f + Vector3.up * 0.15f, 0.09f, Mats.Metal, root);
                P(PrimitiveType.Cylinder, Mats.Metal, root, dir * 2.6f + Vector3.up * 0.06f, new Vector3(0.7f, 0.06f, 0.7f));
            }
            P(PrimitiveType.Cylinder, Mats.Gold, root, Vector3.up * 1.55f, new Vector3(2.6f, 0.45f, 2.6f));
            P(PrimitiveType.Cylinder, Mats.White, root, Vector3.up * 2.9f, new Vector3(2.2f, 1.0f, 2.2f));
            P(PrimitiveType.Cylinder, acc, root, Vector3.up * 2.35f, new Vector3(2.25f, 0.12f, 2.25f));
            Gfx.MeshObj("Nose", MeshKit.Cylinder(1.1f, 0.35f, 1.6f, 20, false, true), Mats.White, root, Vector3.up * 3.9f, Vector3.one);
            P(PrimitiveType.Sphere, Mats.GlowCyan, root, new Vector3(0, 3.0f, 1.05f), new Vector3(0.45f, 0.45f, 0.2f), false);
            P(PrimitiveType.Sphere, Mats.GlowCyan, root, new Vector3(0.75f, 3.0f, 0.75f), new Vector3(0.32f, 0.32f, 0.15f), false);
            Gfx.MeshObj("Nozzle", MeshKit.Cylinder(0.3f, 0.65f, 0.6f, 16, false, false), Mats.Dark, root, Vector3.up * 0.75f, Vector3.one);
            P(PrimitiveType.Sphere, Mats.GlowRed, root, Vector3.up * 5.6f, Vector3.one * 0.22f, false);
            Gfx.Rod(Vector3.up * 5.4f, Vector3.up * 6.4f, 0.03f, Mats.Metal, root);
            // ladder
            for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, Mats.Metal, root, new Vector3(0, 0.45f + i * 0.35f, 1.35f + i * 0.0f), new Vector3(0.6f, 0.05f, 0.08f));
            Gfx.Bar(new Vector3(-0.3f, 0.2f, 1.35f), new Vector3(-0.3f, 1.6f, 1.3f), 0.05f, Mats.Metal, root);
            Gfx.Bar(new Vector3(0.3f, 0.2f, 1.35f), new Vector3(0.3f, 1.6f, 1.3f), 0.05f, Mats.Metal, root);
            return root;
        }

        public static Transform Dome(Transform parent, Color accent)
        {
            var root = Gfx.Obj("Habitat", parent, Vector3.zero).transform;
            P(PrimitiveType.Sphere, Mats.White, root, Vector3.zero, new Vector3(8f, 6.4f, 8f));
            P(PrimitiveType.Cylinder, Gfx.Lit(accent, 0.4f), root, Vector3.up * 0.2f, new Vector3(8.15f, 0.25f, 8.15f));
            for (int i = 0; i < 5; i++)
            {
                float a = -60f + i * 30f; var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                var w = P(PrimitiveType.Cube, Mats.GlowCyan, root, dir * 3.62f + Vector3.up * 1.9f, new Vector3(0.7f, 0.35f, 0.12f), false);
                w.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(-25f, 0, 0);
            }
            var door = P(PrimitiveType.Cube, Mats.Gray, root, new Vector3(0, 1.1f, -3.9f), new Vector3(1.6f, 2.2f, 1.2f));
            P(PrimitiveType.Cube, Mats.Dark, root, new Vector3(0, 1.0f, -4.52f), new Vector3(1.1f, 1.8f, 0.05f), false);
            P(PrimitiveType.Sphere, Mats.GlowGreen, root, new Vector3(0, 2.35f, -4.5f), Vector3.one * 0.18f, false);
            door.name = "Door";
            return root;
        }

        public static Transform RefillPad(Transform parent, out Renderer ring)
        {
            var root = Gfx.Obj("Pad", parent, Vector3.zero).transform;
            P(PrimitiveType.Cylinder, Mats.Gray, root, Vector3.up * 0.05f, new Vector3(15f, 0.12f, 15f));
            P(PrimitiveType.Cylinder, Mats.Dark, root, Vector3.up * 0.15f, new Vector3(12f, 0.05f, 12f));
            var r = Gfx.MeshObj("Ring", MeshKit.Torus(6.6f, 0.12f, 64, 8), Mats.GlowCyan, root, Vector3.up * 0.22f, Vector3.one, false);
            ring = r.GetComponent<Renderer>();
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f; var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                var s = P(PrimitiveType.Cube, Mats.Yellow, root, dir * 5.2f + Vector3.up * 0.21f, new Vector3(0.35f, 0.04f, 1.2f), false);
                s.transform.localRotation = Quaternion.LookRotation(dir);
            }
            return root;
        }

        public static Transform VestRack(Transform parent)
        {
            var root = Gfx.Obj("Vest rack", parent, Vector3.zero).transform;
            Gfx.Rod(Vector3.zero, Vector3.up * 2.0f, 0.06f, Mats.Metal, root);
            Gfx.Rod(new Vector3(-0.5f, 2f, 0), new Vector3(0.5f, 2f, 0), 0.05f, Mats.Metal, root);
            P(PrimitiveType.Cube, Gfx.Lit(Gfx.Hex("#7a8796"), 0.6f, 0.6f), root, new Vector3(0, 1.45f, 0), new Vector3(0.8f, 0.9f, 0.3f));
            P(PrimitiveType.Cube, Mats.Yellow, root, new Vector3(0, 1.6f, -0.16f), new Vector3(0.5f, 0.1f, 0.02f), false);
            return root;
        }

        // ---------------------------------------------------------- beacons
        public const float BeamAlpha = 0.55f;
        static Texture2D beamTex;   // shared by every beacon (same gradient)
        static Mesh beamMesh;

        public static Transform Beacon(Transform parent, Color c, out Renderer beam, out Transform gem)
        {
            var root = Gfx.Obj("Beacon", parent, Vector3.zero).transform;
            if (beamTex == null) beamTex = Gfx.Tex(4, 64, (x, y) => new Color(1, 1, 1, Mathf.Pow(1f - y / 63f, 1.6f)), false);
            if (beamMesh == null) beamMesh = MeshKit.Cylinder(0.35f, 0.9f, 70f, 16, false, false);
            // own material per beacon so each one can pulse on its own phase (WorldScene.Tick)
            var bm = Gfx.Unlit(Gfx.A(c, BeamAlpha), Blend.Add, beamTex, 2, false, 5, UnityEngine.Rendering.CullMode.Off);
            bm.SetFloat("_FogKeep", 0.6f);   // stay visible through Titan haze / Mars dust
            var b = Gfx.MeshObj("Beam", beamMesh, bm, root, Vector3.zero, Vector3.one, false, false);
            beam = b.GetComponent<Renderer>();
            var g = Gfx.MeshObj("Gem", MeshKit.Octahedron(0.45f), Gfx.Hologram(c, 1.8f, 30f), root, Vector3.up * 3.6f, Vector3.one, false, false);
            gem = g.transform;
            return root;
        }

        // ---------------------------------------------------------- discoveries
        public static Transform Antenna(Transform parent, Color accent)
        {
            var root = Gfx.Obj("Antenna", parent, Vector3.zero).transform;
            for (int i = 0; i < 3; i++)
            {
                var d = Quaternion.Euler(0, i * 120f, 0) * Vector3.forward;
                Gfx.Rod(Vector3.up * 2.6f, d * 1.4f, 0.07f, Mats.Metal, root);
            }
            var head = Gfx.Obj("Dish", root, Vector3.up * 2.8f).transform;
            head.localRotation = Quaternion.Euler(-35f, 0, 0);
            var dishMat = Gfx.Lit(Gfx.Hex("#eef1f6"), 0.4f);
            if (dishMat.HasProperty("_Cull")) dishMat.SetFloat("_Cull", 0f);
            dishMat.doubleSidedGI = true;
            var dish = Gfx.MeshObj("Bowl", MeshKit.Cylinder(0.2f, 1.15f, 0.5f, 24, true, false), dishMat, head, Vector3.zero, Vector3.one);
            dish.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
            Gfx.Rod(Vector3.zero, Vector3.forward * 1.1f, 0.04f, Mats.Metal, head);
            P(PrimitiveType.Sphere, Mats.GlowRed, head, Vector3.forward * 1.15f, Vector3.one * 0.16f, false);
            P(PrimitiveType.Cube, Gfx.Lit(accent, 0.4f), root, Vector3.up * 1.2f, new Vector3(0.5f, 0.7f, 0.5f));
            return root;
        }

        public static Transform IceCrystals(Transform parent, int seed)
        {
            var root = Gfx.Obj("Ice", parent, Vector3.zero).transform;
            var r = new Rand(seed);
            for (int i = 0; i < 9; i++)
            {
                var p = new Vector3(r.R(-2.2f, 2.2f), 0, r.R(-2.2f, 2.2f));
                float h = r.R(0.6f, 1.9f);
                var c = Gfx.MeshObj("Crystal", MeshKit.Cylinder(0.22f, 0.02f, h, 6, true, false, true), i % 3 == 0 ? Mats.IceGlow : Mats.Ice, root, p, Vector3.one * r.R(0.8f, 1.4f));
                c.transform.localRotation = Quaternion.Euler(r.R(-25f, 25f), r.R(0, 360f), r.R(-25f, 25f));
            }
            return root;
        }

        public static Transform SampleKit(Transform parent, Color accent)
        {
            var root = Gfx.Obj("Sample kit", parent, Vector3.zero).transform;
            P(PrimitiveType.Cube, Gfx.Lit(accent, 0.4f), root, new Vector3(0, 0.25f, 0), new Vector3(0.9f, 0.5f, 0.6f));
            P(PrimitiveType.Cube, Mats.Metal, root, new Vector3(0, 0.52f, 0), new Vector3(0.95f, 0.06f, 0.65f));
            var scoop = Gfx.Rod(new Vector3(0.8f, 0.05f, 0.2f), new Vector3(1.6f, 0.9f, 0.4f), 0.04f, Mats.Metal, root);
            P(PrimitiveType.Sphere, Mats.Gray, root, new Vector3(0.78f, 0.06f, 0.18f), new Vector3(0.3f, 0.1f, 0.25f));
            for (int i = 0; i < 3; i++) P(PrimitiveType.Cylinder, Mats.Glass, root, new Vector3(-0.25f + i * 0.25f, 0.62f, 0.12f), new Vector3(0.12f, 0.12f, 0.12f), false);
            return root;
        }

        public static Transform Meteorite(Transform parent)
        {
            var root = Gfx.Obj("Meteorite", parent, Vector3.zero).transform;
            var m = Gfx.MeshObj("Rock", MeshKit.Rock(91, 0.45f), Gfx.Emissive(Gfx.Hex("#3a3236"), Gfx.Hex("#ff7a3a"), 0.5f), root, Vector3.up * 0.25f, Vector3.one * 0.9f);
            m.transform.localRotation = Quaternion.Euler(20, 40, 10);
            return root;
        }

        public static Transform PitMarker(Transform parent)
        {
            var root = Gfx.Obj("Pit marker", parent, Vector3.zero).transform;
            Gfx.Rod(Vector3.zero, Vector3.up * 1.6f, 0.05f, Mats.Metal, root);
            P(PrimitiveType.Cube, Mats.Yellow, root, Vector3.up * 1.5f, new Vector3(0.6f, 0.4f, 0.05f));
            P(PrimitiveType.Sphere, Mats.GlowGreen, root, Vector3.up * 1.8f, Vector3.one * 0.14f, false);
            return root;
        }

        public static Transform RedRock(Transform parent)
        {
            var root = Gfx.Obj("Red rock", parent, Vector3.zero).transform;
            var m = Gfx.MeshObj("Rock", MeshKit.Rock(57, 0.4f), Gfx.Lit(Gfx.Hex("#a3422a"), 0.25f), root, Vector3.up * 0.4f, new Vector3(2.2f, 1.6f, 2f));
            m.transform.localRotation = Quaternion.Euler(0, 30, 0);
            P(PrimitiveType.Cylinder, Mats.Metal, root, new Vector3(1.2f, 0.9f, 0.4f), new Vector3(0.08f, 0.6f, 0.08f));
            P(PrimitiveType.Cube, Gfx.Lit(Gfx.Hex("#ff9f43"), 0.4f), root, new Vector3(1.2f, 1.6f, 0.4f), new Vector3(0.35f, 0.25f, 0.35f));
            return root;
        }

        public static Transform LayeredRock(Transform parent)
        {
            var root = Gfx.Obj("Layers", parent, Vector3.zero).transform;
            Color[] cols = { Gfx.Hex("#8a4a2c"), Gfx.Hex("#c08458"), Gfx.Hex("#9c5a38"), Gfx.Hex("#d9a070"), Gfx.Hex("#7a3e26") };
            for (int i = 0; i < 5; i++)
            {
                var s = P(PrimitiveType.Cube, Gfx.Lit(cols[i], 0.15f), root, new Vector3(i * 0.08f, 0.25f + i * 0.42f, i * 0.05f), new Vector3(4.2f - i * 0.45f, 0.42f, 2.4f - i * 0.2f));
                s.transform.localRotation = Quaternion.Euler(0, i * 4f, 2f);
            }
            return root;
        }

        public static Transform Moxie(Transform parent)
        {
            var root = Gfx.Obj("Oxygen machine", parent, Vector3.zero).transform;
            P(PrimitiveType.Cube, Mats.Gold, root, new Vector3(0, 0.55f, 0), new Vector3(1.2f, 1.1f, 1.0f));
            P(PrimitiveType.Cube, Mats.White, root, new Vector3(0, 1.15f, 0), new Vector3(1.3f, 0.1f, 1.1f));
            Gfx.Rod(new Vector3(0.6f, 0.8f, 0), new Vector3(1.4f, 0.8f, 0), 0.08f, Mats.Metal, root);
            Gfx.Rod(new Vector3(1.4f, 0.8f, 0), new Vector3(1.4f, 1.8f, 0), 0.08f, Mats.Metal, root);
            P(PrimitiveType.Sphere, Mats.GlowCyan, root, new Vector3(1.4f, 1.9f, 0), Vector3.one * 0.3f, false);
            P(PrimitiveType.Cube, Mats.GlowGreen, root, new Vector3(0, 0.7f, -0.51f), new Vector3(0.5f, 0.2f, 0.02f), false);
            return root;
        }

        public static Transform Helicopter(Transform parent, out Transform rotorA, out Transform rotorB)
        {
            var root = Gfx.Obj("Helicopter", parent, Vector3.zero).transform;
            P(PrimitiveType.Cube, Mats.Gold, root, new Vector3(0, 0.55f, 0), new Vector3(0.36f, 0.3f, 0.36f));
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.Euler(0, i * 90f + 45f, 0) * Vector3.forward;
                Gfx.Rod(new Vector3(0, 0.45f, 0) + d * 0.15f, d * 0.55f, 0.02f, Mats.Metal, root);
            }
            Gfx.Rod(new Vector3(0, 0.7f, 0), new Vector3(0, 1.5f, 0), 0.03f, Mats.Metal, root);
            rotorA = Gfx.Obj("Rotor A", root, new Vector3(0, 1.05f, 0)).transform;
            rotorB = Gfx.Obj("Rotor B", root, new Vector3(0, 1.25f, 0)).transform;
            foreach (var r in new[] { rotorA, rotorB })
                P(PrimitiveType.Cube, Mats.White, r, Vector3.zero, new Vector3(2.4f, 0.02f, 0.14f));
            P(PrimitiveType.Cube, Mats.Panel, root, new Vector3(0, 1.52f, 0), new Vector3(0.5f, 0.02f, 0.36f));
            return root;
        }

        public static Transform Borehole(Transform parent)
        {
            var root = Gfx.Obj("Borehole", parent, Vector3.zero).transform;
            Gfx.MeshObj("Hole", MeshKit.Disc(1.3f, 32), Gfx.Emissive(Gfx.Hex("#0a3a66"), Gfx.Hex("#2a7fd0"), 1.6f), root, Vector3.up * 0.05f, Vector3.one, false);
            Gfx.MeshObj("Rim", MeshKit.Torus(1.35f, 0.18f, 32, 8), Mats.Ice, root, Vector3.up * 0.06f, Vector3.one);
            for (int i = 0; i < 3; i++)
            {
                var d = Quaternion.Euler(0, i * 120f, 0) * Vector3.forward;
                Gfx.Rod(d * 1.8f, Vector3.up * 3.6f, 0.06f, Mats.Metal, root);
            }
            P(PrimitiveType.Cylinder, Mats.Dark, root, Vector3.up * 3.2f, new Vector3(0.4f, 0.4f, 0.4f));
            Gfx.Rod(Vector3.up * 3.2f, Vector3.up * 0.2f, 0.03f, Mats.Metal, root);
            return root;
        }

        public static Transform Sparkles(Transform parent)
        {
            var root = Gfx.Obj("Sparkles", parent, Vector3.zero).transform;
            P(PrimitiveType.Sphere, Mats.IceGlow, root, Vector3.up * 0.1f, new Vector3(3f, 0.25f, 3f), false);
            return root;
        }

        public static Transform Vault(Transform parent)
        {
            var root = Gfx.Obj("Vault", parent, Vector3.zero).transform;
            P(PrimitiveType.Cube, Gfx.Lit(Gfx.Hex("#aab4c2"), 0.7f, 0.85f), root, new Vector3(0, 0.6f, 0), new Vector3(1.6f, 1.2f, 1.2f));
            for (int i = 0; i < 4; i++) P(PrimitiveType.Cylinder, Mats.Metal, root, new Vector3(-0.6f + i * 0.4f, 1.22f, -0.3f), new Vector3(0.12f, 0.03f, 0.12f), false);
            Gfx.Rod(new Vector3(0.6f, 1.2f, 0.3f), new Vector3(0.6f, 2.6f, 0.3f), 0.04f, Mats.Metal, root);
            P(PrimitiveType.Sphere, Mats.GlowOrange, root, new Vector3(0.6f, 2.65f, 0.3f), Vector3.one * 0.2f, false);
            P(PrimitiveType.Cube, Mats.Yellow, root, new Vector3(0, 0.7f, -0.61f), new Vector3(0.6f, 0.6f, 0.02f), false);
            return root;
        }

        public static Transform RainGauge(Transform parent)
        {
            var root = Gfx.Obj("Rain gauge", parent, Vector3.zero).transform;
            Gfx.Rod(Vector3.zero, Vector3.up * 1.2f, 0.05f, Mats.Metal, root);
            Gfx.MeshObj("Cup", MeshKit.Cylinder(0.25f, 0.4f, 0.9f, 16, true, false), Gfx.Lit(Gfx.Hex("#dfe6ee"), 0.8f), root, Vector3.up * 1.2f, Vector3.one);
            P(PrimitiveType.Cylinder, Gfx.Emissive(Gfx.Hex("#ffb347"), Gfx.Hex("#ff9a2a"), 0.8f), root, Vector3.up * 1.45f, new Vector3(0.42f, 0.2f, 0.42f), false);
            return root;
        }

        public static Transform HazeMast(Transform parent, out Transform spinner)
        {
            var root = Gfx.Obj("Haze mast", parent, Vector3.zero).transform;
            Gfx.Rod(Vector3.zero, Vector3.up * 5f, 0.07f, Mats.Metal, root);
            spinner = Gfx.Obj("Spinner", root, Vector3.up * 5.1f).transform;
            for (int i = 0; i < 3; i++)
            {
                var d = Quaternion.Euler(0, i * 120f, 0) * Vector3.forward;
                Gfx.Rod(Vector3.zero, d * 0.6f, 0.025f, Mats.Metal, spinner);
                P(PrimitiveType.Sphere, Mats.White, spinner, d * 0.6f, Vector3.one * 0.2f);
            }
            P(PrimitiveType.Cube, Mats.Gold, root, Vector3.up * 2.4f, new Vector3(0.5f, 0.6f, 0.4f));
            P(PrimitiveType.Sphere, Mats.GlowOrange, root, Vector3.up * 3.0f, Vector3.one * 0.16f, false);
            return root;
        }

        public static Transform HuygensProbe(Transform parent, int seed)
        {
            var root = Gfx.Obj("Probe", parent, Vector3.zero).transform;
            P(PrimitiveType.Cylinder, Mats.Gold, root, new Vector3(0, 0.25f, 0), new Vector3(1.3f, 0.12f, 1.3f));
            Gfx.MeshObj("Dome", MeshKit.Cylinder(0.6f, 0.15f, 0.45f, 20, false, true), Mats.White, root, new Vector3(0, 0.37f, 0), Vector3.one);
            var r = new Rand(seed);
            var peb = Gfx.Lit(Gfx.Hex("#d9d4c8"), 0.6f);
            for (int i = 0; i < 26; i++)
            {
                var pp = new Vector3(r.R(-4f, 4f), 0.05f, r.R(-4f, 4f));
                if (pp.magnitude < 1.2f) continue;
                float s = r.R(0.12f, 0.4f);
                P(PrimitiveType.Sphere, peb, root, pp, new Vector3(s * 1.3f, s * 0.7f, s), false);
            }
            return root;
        }

        public static Transform SeaMarker(Transform parent)
        {
            var root = Gfx.Obj("Sea marker", parent, Vector3.zero).transform;
            Gfx.Rod(Vector3.zero, Vector3.up * 2.2f, 0.06f, Mats.Metal, root);
            P(PrimitiveType.Cylinder, Mats.Yellow, root, Vector3.up * 2.3f, new Vector3(0.7f, 0.08f, 0.7f));
            P(PrimitiveType.Sphere, Mats.GlowOrange, root, Vector3.up * 2.5f, Vector3.one * 0.2f, false);
            return root;
        }
    }
}
