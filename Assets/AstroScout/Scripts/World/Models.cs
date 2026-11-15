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

        // ---------------------------------------------------------- walk-in habitats
        // Local space: the door faces -z, the root sits 0.3 m under the ground, the floor top is at y = Floor.
        // WorldScene turns poly into walls, hides roof while the player is inside and slides the door open.
        public class Hab
        {
            public Transform root, roof, door;
            public Vector2[] poly;       // inner outline (x, z): walls and the indoor test
            public int doorEdge;         // poly edge poly[doorEdge] -> poly[doorEdge + 1] stays open
            public float wallTop;        // local y; above this you are on the roof, not inside
            public readonly System.Collections.Generic.List<Vector3> props = new System.Collections.Generic.List<Vector3>();   // x, z, radius
        }

        const float Floor = 0.34f, Wt = 0.16f;

        static Hab NewHab(string name, Transform parent)
        {
            var h = new Hab();
            h.root = Gfx.Obj(name, parent, Vector3.zero).transform;
            h.roof = Gfx.Obj("Roof", h.root, Vector3.zero).transform;
            return h;
        }

        // a child at floor level, turned to face yaw (furniture is built facing +z)
        static Transform At(Transform p, float x, float z, float yaw)
        {
            var t = Gfx.Obj("Piece", p, new Vector3(x, Floor, z)).transform;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        static void Wall(Transform p, Material m, Vector2 a, Vector2 b, float y0, float y1, float thick = Wt)
        {
            var d = b - a;
            var g = P(PrimitiveType.Cube, m, p, new Vector3((a.x + b.x) * 0.5f, (y0 + y1) * 0.5f, (a.y + b.y) * 0.5f), new Vector3(thick, y1 - y0, d.magnitude + thick * 0.5f));
            g.transform.localRotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.y));
        }

        // airlock vestibule at the front: side walls, a lintel, a roof slab and the sliding outer door at z = zOut
        static void Vestibule(Hab h, Material wall, Material accent, float zIn, float zOut, float half, float height)
        {
            var r = h.root; float top = Floor + height;
            Wall(r, wall, new Vector2(-half, zIn), new Vector2(-half, zOut), 0f, top);
            Wall(r, wall, new Vector2(half, zIn), new Vector2(half, zOut), 0f, top);
            P(PrimitiveType.Cube, wall, r, new Vector3(-half + 0.2f, top * 0.5f, zOut), new Vector3(0.4f, top, Wt));
            P(PrimitiveType.Cube, wall, r, new Vector3(half - 0.2f, top * 0.5f, zOut), new Vector3(0.4f, top, Wt));
            P(PrimitiveType.Cube, wall, r, new Vector3(0, Floor + 2.4f + (height - 2.4f) * 0.5f, zOut), new Vector3(half * 2f, height - 2.4f, Wt));
            P(PrimitiveType.Cube, wall, h.roof, new Vector3(0, top + 0.08f, (zIn + zOut) * 0.5f), new Vector3(half * 2f + 0.3f, 0.16f, Mathf.Abs(zIn - zOut) + 0.2f));
            P(PrimitiveType.Cube, accent, r, new Vector3(0, Floor + 2.5f, zOut - 0.1f), new Vector3(half * 2f - 0.2f, 0.1f, 0.06f), false);
            P(PrimitiveType.Sphere, Mats.GlowGreen, r, new Vector3(half - 0.25f, Floor + 2.1f, zOut - 0.12f), Vector3.one * 0.16f, false);
            P(PrimitiveType.Cube, Mats.Metal, r, new Vector3(0, 0.2f, zOut - 0.6f), new Vector3(half * 2f - 0.4f, 0.12f, 0.9f));   // step
            var door = P(PrimitiveType.Cube, Mats.Gray, r, new Vector3(0, Floor + 1.2f, zOut), new Vector3(half * 2f - 0.75f, 2.4f, 0.1f));
            door.name = "Door";
            P(PrimitiveType.Cube, Mats.Glass, door.transform, new Vector3(0, 0.25f, -0.6f), new Vector3(0.45f, 0.18f, 0.3f), false);
            h.door = door.transform;
        }

        static void FloorLight(Transform p, Vector3 at, float range, float intensity = 2.2f)
        {
            var l = Gfx.Obj("Hab light", p, at).AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            l.color = Gfx.Hex("#ffe2b8");
        }

        // ---- furniture (each adds its footprint to h.props)
        static void Bunk(Hab h, float x, float z, float yaw, Material blanket, bool twoLevels)
        {
            var t = At(h.root, x, z, yaw);
            for (int lv = 0; lv < (twoLevels ? 2 : 1); lv++)
            {
                float y = 0.42f + lv * 0.95f;
                P(PrimitiveType.Cube, Mats.Gray, t, Vector3.up * y, new Vector3(0.95f, 0.08f, 2.0f));
                P(PrimitiveType.Cube, Mats.White, t, Vector3.up * (y + 0.1f), new Vector3(0.85f, 0.12f, 1.9f));
                P(PrimitiveType.Cube, blanket, t, new Vector3(0, y + 0.18f, -0.25f), new Vector3(0.88f, 0.06f, 1.3f));
                P(PrimitiveType.Cube, Mats.White, t, new Vector3(0, y + 0.2f, 0.72f), new Vector3(0.6f, 0.1f, 0.35f));
            }
            foreach (var c in new[] { new Vector2(-0.45f, -0.97f), new Vector2(0.45f, -0.97f), new Vector2(-0.45f, 0.97f), new Vector2(0.45f, 0.97f) })
                Gfx.Rod(new Vector3(c.x, 0, c.y), new Vector3(c.x, twoLevels ? 1.75f : 0.8f, c.y), 0.03f, Mats.Metal, t);
            var f = t.TransformDirection(Vector3.forward) * 0.5f;   // two circles cover the 2 m bed
            h.props.Add(new Vector3(x + f.x, z + f.z, 0.5f)); h.props.Add(new Vector3(x - f.x, z - f.z, 0.5f));
        }

        static void Table(Hab h, float x, float z, int stools)
        {
            var t = At(h.root, x, z, 0);
            P(PrimitiveType.Cylinder, Mats.White, t, Vector3.up * 0.76f, new Vector3(1.3f, 0.03f, 1.3f));
            Gfx.Rod(Vector3.zero, Vector3.up * 0.75f, 0.06f, Mats.Metal, t);
            for (int i = 0; i < stools; i++)
            {
                var s = Around(i * 360f / stools + 45f, 0.95f, 0);
                P(PrimitiveType.Cylinder, Mats.Gray, t, s + Vector3.up * 0.45f, new Vector3(0.38f, 0.03f, 0.38f));
                Gfx.Rod(s, s + Vector3.up * 0.44f, 0.03f, Mats.Metal, t);
            }
            P(PrimitiveType.Cylinder, Mats.GlowOrange, t, new Vector3(0.2f, 0.82f, 0.1f), new Vector3(0.12f, 0.06f, 0.12f), false);   // a mug
            h.props.Add(new Vector3(x, z, 0.75f));
        }

        // desk with two screens and a chair; the screens face +z
        static void Desk(Hab h, float x, float z, float yaw)
        {
            var t = At(h.root, x, z, yaw);
            P(PrimitiveType.Cube, Mats.Gray, t, new Vector3(0, 0.74f, 0), new Vector3(1.4f, 0.05f, 0.6f));
            P(PrimitiveType.Cube, Mats.Dark, t, new Vector3(0, 0.37f, -0.2f), new Vector3(1.3f, 0.72f, 0.12f));
            foreach (float sx in new[] { -0.36f, 0.36f })
            {
                var s = P(PrimitiveType.Cube, Mats.GlowCyan, t, new Vector3(sx, 1.12f, -0.18f), new Vector3(0.62f, 0.38f, 0.03f), false);
                s.transform.localRotation = Quaternion.Euler(-8f, sx * -20f, 0);
                P(PrimitiveType.Cube, Mats.Dark, t, new Vector3(sx, 1.12f, -0.21f), new Vector3(0.66f, 0.42f, 0.02f));
            }
            P(PrimitiveType.Cube, Mats.Dark, t, new Vector3(0, 0.78f, 0.05f), new Vector3(0.5f, 0.02f, 0.18f), false);   // keyboard
            P(PrimitiveType.Cube, Mats.Gray, t, new Vector3(0, 0.46f, 0.62f), new Vector3(0.48f, 0.08f, 0.46f));          // chair
            P(PrimitiveType.Cube, Mats.Gray, t, new Vector3(0, 0.78f, 0.84f), new Vector3(0.48f, 0.6f, 0.06f));
            Gfx.Rod(new Vector3(0, 0, 0.62f), new Vector3(0, 0.44f, 0.62f), 0.04f, Mats.Metal, t);
            h.props.Add(new Vector3(x, z, 0.6f));
        }

        // EVA suit on its rack, back to the wall, facing +z
        static void Suit(Hab h, float x, float z, float yaw, Material accent)
        {
            var t = At(h.root, x, z, yaw);
            P(PrimitiveType.Cube, Mats.Metal, t, new Vector3(0, 1.0f, -0.32f), new Vector3(0.8f, 2.0f, 0.06f));
            P(PrimitiveType.Cube, Mats.White, t, new Vector3(0, 0.55f, 0), new Vector3(0.4f, 0.75f, 0.3f));               // legs
            P(PrimitiveType.Cube, Mats.White, t, new Vector3(0, 1.25f, 0), new Vector3(0.6f, 0.65f, 0.38f));              // torso
            P(PrimitiveType.Cube, Mats.Gray, t, new Vector3(0, 1.3f, -0.23f), new Vector3(0.5f, 0.6f, 0.14f));            // backpack
            P(PrimitiveType.Sphere, Mats.White, t, new Vector3(0, 1.78f, 0.02f), Vector3.one * 0.38f);
            P(PrimitiveType.Sphere, Mats.Glass, t, new Vector3(0, 1.78f, 0.1f), new Vector3(0.28f, 0.22f, 0.24f), false);
            P(PrimitiveType.Cube, accent, t, new Vector3(0, 1.38f, 0.2f), new Vector3(0.3f, 0.08f, 0.02f), false);
            foreach (float sx in new[] { -0.38f, 0.38f }) P(PrimitiveType.Cube, Mats.White, t, new Vector3(sx, 1.15f, 0), new Vector3(0.16f, 0.6f, 0.18f));
            h.props.Add(new Vector3(x, z, 0.45f));
        }

        static void Tanks(Hab h, float x, float z)
        {
            var t = At(h.root, x, z, 0);
            for (int i = 0; i < 3; i++)
            {
                var at = Around(i * 120f, 0.22f, 0);
                P(PrimitiveType.Cylinder, i == 0 ? Mats.GlowGreen : Mats.White, t, at + Vector3.up * 0.7f, new Vector3(0.28f, 0.7f, 0.28f));
                P(PrimitiveType.Sphere, Mats.Metal, t, at + Vector3.up * 1.42f, Vector3.one * 0.14f, false);
            }
            h.props.Add(new Vector3(x, z, 0.45f));
        }

        // shelf of hydroponic trays (Veggie-style) facing +z
        static void Plants(Hab h, float x, float z, float yaw)
        {
            var t = At(h.root, x, z, yaw);
            var leaf = Gfx.Lit(Gfx.Hex("#5fbf4a"), 0.25f);
            for (int lv = 0; lv < 3; lv++)
            {
                float y = 0.45f + lv * 0.6f;
                P(PrimitiveType.Cube, Mats.White, t, Vector3.up * y, new Vector3(1.6f, 0.05f, 0.5f));
                P(PrimitiveType.Cube, Gfx.Emissive(Gfx.Hex("#d86cff"), Gfx.Hex("#c040ff"), 1.4f), t, Vector3.up * (y + 0.52f), new Vector3(1.5f, 0.03f, 0.08f), false);   // grow light
                for (int k = 0; k < 5; k++)
                    P(PrimitiveType.Sphere, leaf, t, new Vector3(-0.6f + k * 0.3f, y + 0.12f, 0), new Vector3(0.24f, 0.2f, 0.24f), false);
            }
            foreach (float sx in new[] { -0.8f, 0.8f }) Gfx.Rod(new Vector3(sx, 0, -0.2f), new Vector3(sx, 1.9f, -0.2f), 0.03f, Mats.Metal, t);
            var f = t.TransformDirection(Vector3.right) * 0.45f;
            h.props.Add(new Vector3(x + f.x, z + f.z, 0.4f)); h.props.Add(new Vector3(x - f.x, z - f.z, 0.4f));
        }

        static void Treadmill(Hab h, float x, float z, float yaw)
        {
            var t = At(h.root, x, z, yaw);
            P(PrimitiveType.Cube, Mats.Dark, t, Vector3.up * 0.12f, new Vector3(0.7f, 0.2f, 1.6f));
            P(PrimitiveType.Cube, Mats.Black, t, Vector3.up * 0.23f, new Vector3(0.55f, 0.02f, 1.45f));
            foreach (float sx in new[] { -0.33f, 0.33f }) Gfx.Rod(new Vector3(sx, 0.2f, 0.7f), new Vector3(sx, 1.1f, 0.7f), 0.03f, Mats.Metal, t);
            P(PrimitiveType.Cube, Mats.GlowCyan, t, new Vector3(0, 1.15f, 0.7f), new Vector3(0.5f, 0.2f, 0.04f), false);
            // the harness: on the ISS and Moon you are strapped to the belt
            Gfx.Rod(new Vector3(-0.33f, 1.1f, 0.7f), new Vector3(-0.2f, 0.9f, 0.1f), 0.015f, Mats.Yellow, t, false);
            Gfx.Rod(new Vector3(0.33f, 1.1f, 0.7f), new Vector3(0.2f, 0.9f, 0.1f), 0.015f, Mats.Yellow, t, false);
            h.props.Add(new Vector3(x, z, 0.55f));
        }

        // Europa / Titan: lab bench with a sample glovebox and a microscope, facing +z
        static void Lab(Hab h, float x, float z, float yaw, Material accent)
        {
            var t = At(h.root, x, z, yaw);
            P(PrimitiveType.Cube, Mats.White, t, new Vector3(0, 0.45f, 0), new Vector3(1.5f, 0.9f, 0.6f));
            P(PrimitiveType.Cube, Mats.Glass, t, new Vector3(-0.3f, 1.2f, -0.05f), new Vector3(0.8f, 0.6f, 0.45f));
            P(PrimitiveType.Cube, Mats.IceGlow, t, new Vector3(-0.3f, 1.0f, -0.05f), new Vector3(0.2f, 0.15f, 0.2f), false);   // the sample
            P(PrimitiveType.Cube, Mats.Gray, t, new Vector3(0.45f, 0.95f, 0), new Vector3(0.25f, 0.1f, 0.3f));
            Gfx.Rod(new Vector3(0.45f, 0.95f, -0.08f), new Vector3(0.45f, 1.35f, -0.08f), 0.03f, Mats.Dark, t);
            Gfx.Rod(new Vector3(0.45f, 1.35f, -0.08f), new Vector3(0.45f, 1.2f, 0.1f), 0.04f, Mats.Dark, t);
            P(PrimitiveType.Cube, accent, t, new Vector3(0, 0.88f, 0.31f), new Vector3(1.5f, 0.06f, 0.02f), false);
            h.props.Add(new Vector3(x, z, 0.7f));
        }

        // Europa / Titan: the small surface habitat. A ring wall under a dome, an airlock in front.
        public static Hab DomeHab(Transform parent, Color accent)
        {
            var h = NewHab("Habitat", parent); var r = h.root;
            var acc = Gfx.Lit(accent, 0.4f);
            const float R = 3.9f, WallTop = Floor + 2.0f;
            int n = 20; float step = 360f / n;
            // ring wall, one segment left out at the front (-z) for the airlock
            for (int i = 0; i < n; i++)
            {
                float a0 = 270f + step * 0.5f + i * step, a1 = a0 + step;
                if (i == n - 1) continue;
                Wall(r, Mats.White, Ell(a0, R, R), Ell(a1, R, R), 0f, WallTop, 0.2f);
            }
            Gfx.MeshObj("Floor", MeshKit.Disc(R, n), Mats.Gray, r, Vector3.up * Floor, Vector3.one, false);
            // dome roof (hides while you are inside), accent band and window ring
            P(PrimitiveType.Sphere, Mats.White, h.roof, Vector3.up * WallTop, new Vector3(R * 2f + 0.3f, 5.2f, R * 2f + 0.3f));
            Ring(R + 0.16f, 0.25f, 0.25f, acc, r);
            for (int i = 0; i < 6; i++)
            {
                float a = 30f + i * 24f; var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                var w = P(PrimitiveType.Cube, Mats.GlowCyan, h.roof, dir * (R + 0.08f) + Vector3.up * (WallTop + 0.55f), new Vector3(0.7f, 0.32f, 0.12f), false);
                w.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(-30f, 0, 0);
            }
            Vestibule(h, Mats.Gray, acc, -R + 0.4f, -R - 1.6f, 1.05f, 2.6f);
            // inside: bunk at the back, lab bench, suit, oxygen, a table
            Bunk(h, 0f, 2.2f, 90f, acc, true);
            Lab(h, 2.45f, 0.1f, -90f, acc);
            Suit(h, -2.9f, -1.0f, 90f, acc);
            Tanks(h, -2.8f, 0.9f);
            Table(h, -0.4f, -0.3f, 2);
            FloorLight(r, new Vector3(0, WallTop + 0.5f, 0), 9f);
            h.poly = ArcPoly(R - 0.15f, R - 0.15f, n, 0.6f, -R - 1.6f);
            h.doorEdge = h.poly.Length - 2;
            h.wallTop = WallTop + 2.6f;
            return h;
        }

        static Vector2 Ell(float deg, float a, float b) { float t = deg * Mathf.Deg2Rad; return new Vector2(a * Mathf.Cos(t), b * Mathf.Sin(t)); }

        // inner outline of an n-sided ellipse wall with its front segment open, plus the airlock notch out to zOut
        static Vector2[] ArcPoly(float a, float b, int n, float half, float zOut)
        {
            float step = 360f / n; var pts = new Vector2[n + 2];
            for (int i = 0; i < n; i++) pts[i] = Ell(270f + step * 0.5f + i * step, a, b);
            pts[n] = new Vector2(-half, zOut); pts[n + 1] = new Vector2(half, zOut);
            return pts;
        }

        // Moon: Artemis Base Camp surface habitat. A 5.6 m tube, 10 m long, sandbags along both sides (regolith
        // shielding), an airlock in front, radiators at the back and a comms mast. You can walk in.
        public static Hab MoonHab(Transform parent, Color accent, Color regolith)
        {
            var h = NewHab("Habitat", parent); var r = h.root;
            var acc = Gfx.Lit(accent, 0.4f);
            var bag = Gfx.Lit(Color.Lerp(regolith, Color.white, 0.3f), 0.12f);
            const float R = 2.8f, Cy = 2.3f, L = 10f, Cut = 3.4f;   // tube radius, axis height, length; roof starts at Cut
            // the shell: strips round the tube axis (z). Strips under the floor are skipped, strips above Cut are roof.
            int n = 24; float w = 2f * Mathf.PI * R / n + 0.03f;
            for (int i = 0; i < n; i++)
            {
                float th = (i + 0.5f) * 360f / n, rad = th * Mathf.Deg2Rad;
                var at = new Vector3(R * Mathf.Sin(rad), Cy + R * Mathf.Cos(rad), 0);
                if (at.y < Floor - 0.2f) continue;
                var s = P(PrimitiveType.Cube, i % 2 == 0 ? Mats.White : Mats.Gray, at.y > Cut ? h.roof : r, at, new Vector3(w, 0.14f, L));
                s.transform.localRotation = Quaternion.Euler(0, 0, -th);
            }
            // end caps: vertical slices clipped to the circle, the front one with the inner door opening
            for (int end = -1; end <= 1; end += 2)
            {
                const float sw = 0.4f;
                for (float x = -R + sw * 0.5f; x < R; x += sw)
                {
                    float hh = Mathf.Sqrt(Mathf.Max(0f, R * R - x * x)), lo = Mathf.Max(0f, Cy - hh), hi = Cy + hh;
                    if (end < 0 && Mathf.Abs(x) < 0.8f) lo = Mathf.Max(lo, Floor + 2.4f);
                    Slice(r, Mats.White, x, end * L * 0.5f, lo, Mathf.Min(hi, Cut), sw);
                    Slice(h.roof, Mats.White, x, end * L * 0.5f, Mathf.Max(lo, Cut), hi, sw);
                }
                Gfx.MeshObj("Rib", MeshKit.Torus(R + 0.02f, 0.09f, 40, 8), acc, h.roof, new Vector3(0, Cy, end * (L * 0.5f - 0.1f)), Vector3.one, false)
                    .transform.localRotation = Quaternion.Euler(90f, 0, 0);
            }
            P(PrimitiveType.Cube, Mats.Gray, r, new Vector3(0, Floor - 0.05f, 0), new Vector3(4.2f, 0.1f, L));
            for (int k = 0; k < 9; k++) P(PrimitiveType.Cube, Mats.Dark, r, new Vector3(0, Floor + 0.002f, -4f + k), new Vector3(3.8f, 0.01f, 0.04f), false);
            Vestibule(h, Mats.White, acc, -L * 0.5f, -L * 0.5f - 2f, 1.15f, 2.7f);
            // sandbags, three courses along both long sides
            for (int side = -1; side <= 1; side += 2)
            {
                for (int course = 0; course < 3; course++)
                    for (int i = 0; i < 10; i++)
                    {
                        float z = -4.5f + i + (course % 2) * 0.5f;
                        if (z > 4.6f) continue;
                        var b = P(PrimitiveType.Cube, bag, r, new Vector3(side * (3.45f - course * 0.22f), 0.18f + course * 0.32f, z), new Vector3(0.55f, 0.3f, 0.92f));
                        b.transform.localRotation = Quaternion.Euler(0, 0, side * -8f);
                    }
                for (int i = 0; i < 5; i++) h.props.Add(new Vector3(side * 3.4f, -4f + i * 2f, 0.6f));
            }
            // radiators at the back
            foreach (float x in new[] { -1.6f, 1.6f })
            {
                Gfx.Rod(new Vector3(x, 0, 6f), new Vector3(x, 1.2f, 6f), 0.06f, Mats.Metal, r);
                P(PrimitiveType.Cube, Mats.White, r, new Vector3(x, 2.6f, 6f), new Vector3(1.8f, 2.8f, 0.08f));
                for (int k = 0; k < 4; k++) P(PrimitiveType.Cube, Mats.Gray, r, new Vector3(x, 1.5f + k * 0.7f, 5.95f), new Vector3(1.8f, 0.04f, 0.1f), false);
                h.props.Add(new Vector3(x, 6f, 1f));
            }
            P(PrimitiveType.Cube, Mats.Gray, r, new Vector3(2.0f, 0.6f, -6.2f), new Vector3(0.7f, 1.2f, 0.5f));
            P(PrimitiveType.Cube, Mats.GlowGreen, r, new Vector3(2.0f, 0.9f, -6.46f), new Vector3(0.3f, 0.1f, 0.02f), false);
            h.props.Add(new Vector3(2.0f, -6.2f, 0.5f));
            // comms mast and beacon on the roof
            Gfx.Rod(new Vector3(1.4f, 4.6f, 2f), new Vector3(1.4f, 8.2f, 2f), 0.07f, Mats.Metal, h.roof);
            var dish = Gfx.MeshObj("Dish", MeshKit.Cylinder(0.12f, 0.8f, 0.35f, 20, true, false), Mats.White, h.roof, new Vector3(1.4f, 7.4f, 2f), Vector3.one);
            dish.transform.localRotation = Quaternion.Euler(-55f, 0, 0);
            P(PrimitiveType.Sphere, Mats.GlowRed, h.roof, new Vector3(1.4f, 8.3f, 2f), Vector3.one * 0.2f, false);
            // inside, front to back: suits and oxygen by the airlock, galley table, two workstations, bunks
            Suit(h, -1.45f, -3.9f, 90f, acc);
            Suit(h, -1.45f, -2.9f, 90f, acc);
            Tanks(h, 1.4f, -3.6f);
            Table(h, 0f, -0.6f, 3);
            Desk(h, 1.35f, 1.6f, -90f);
            Desk(h, -1.35f, 1.6f, 90f);
            Bunk(h, -0.85f, 3.85f, 0f, acc, true);
            Bunk(h, 0.85f, 3.85f, 0f, acc, true);
            FloorLight(r, new Vector3(0, 3f, -1f), 12f, 7f);   // the low polar Sun never reaches the floor: the lamp is the only light in here
            const float iw = 1.85f, iz = L * 0.5f - 0.15f;
            h.poly = new[] { new Vector2(-iw, -iz), new Vector2(-0.75f, -iz), new Vector2(-0.75f, -L * 0.5f - 2f), new Vector2(0.75f, -L * 0.5f - 2f),
                             new Vector2(0.75f, -iz), new Vector2(iw, -iz), new Vector2(iw, iz), new Vector2(-iw, iz) };
            h.doorEdge = 2;
            h.wallTop = Cy + R;
            return h;
        }

        static void Slice(Transform p, Material m, float x, float z, float y0, float y1, float w)
        {
            if (y1 - y0 > 0.02f) P(PrimitiveType.Cube, m, p, new Vector3(x, (y0 + y1) * 0.5f, z), new Vector3(w + 0.01f, y1 - y0, 0.14f));
        }

        // ---------------------------------------------------------- real-plan bases (NASA plans and concepts, no logos)
        // Near real size, 1 unit = 1 m (the astronaut is about 1.8 m). Based on NASA Artemis Base Camp (HLS, surface habitat,
        // LTV, VSAT solar mast, Fission Surface Power), NASA CHAPEA Mars Dune Alpha, NASA crewed Mars ascent vehicle studies,
        // the Europa Lander concept and Dragonfly. Concept sizes are approximate.

        static Vector3 Around(float deg, float r, float y) { return Quaternion.Euler(0, deg, 0) * Vector3.forward * r + Vector3.up * y; }

        static Material steelMat;
        // matte enough not to blow out to pure white in the airless Moon sun
        static Material Steel { get { if (steelMat == null) steelMat = Gfx.Lit(Gfx.Hex("#a9b0ba"), 0.32f, 0.25f); return steelMat; } }

        static GameObject Ring(float r, float h, float y, Material m, Transform parent, int seg = 40)
        {
            return Gfx.MeshObj("Ring", MeshKit.Cylinder(r, r, h, seg, false, false), m, parent, Vector3.up * y, Vector3.one, false);
        }

        // flat panel facing outward at angle deg on a radius r
        static GameObject Facing(Material m, Transform parent, float deg, float r, float y, Vector3 size, bool shadows = false)
        {
            var d = Quaternion.Euler(0, deg, 0) * Vector3.forward;
            var g = P(PrimitiveType.Cube, m, parent, d * r + Vector3.up * y, size, shadows);
            g.transform.localRotation = Quaternion.LookRotation(d);
            return g;
        }

        // Moon: Artemis crew lander (HLS). 50 m tall, 9 m wide. Crew cabin and airlock near the top,
        // an elevator down to the surface, landing thrusters high on the body, solar band around the middle.
        public static Transform MoonLander(Transform parent, Color accent)
        {
            var root = Gfx.Obj("HLS lander", parent, Vector3.zero).transform;
            const float R = 4.5f, Top = 42f;
            // six legs with pads
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 30f;
                var foot = Around(a, 6.4f, 0.25f);
                Gfx.Rod(Around(a, R - 0.2f, 5.5f), foot, 0.22f, Mats.Metal, root);
                Gfx.Rod(Around(a, R - 0.2f, 2.4f), foot, 0.16f, Mats.Metal, root);
                Gfx.Rod(Around(a - 9f, R - 0.2f, 4f), foot, 0.08f, Mats.Metal, root);
                Gfx.Rod(Around(a + 9f, R - 0.2f, 4f), foot, 0.08f, Mats.Metal, root);
                P(PrimitiveType.Cylinder, Mats.Metal, root, foot, new Vector3(1.8f, 0.12f, 1.8f));
            }
            // engines: three sea-level bells in the middle, three wide vacuum bells outside
            var bell = MeshKit.Cylinder(0.65f, 0.35f, 1.3f, 16, false, false);
            var vac = MeshKit.Cylinder(1.15f, 0.45f, 1.7f, 20, false, false);
            for (int i = 0; i < 3; i++)
            {
                Gfx.MeshObj("Bell", bell, Mats.Dark, root, Around(i * 120f, 1.1f, 0.9f), Vector3.one);
                Gfx.MeshObj("Vacuum bell", vac, Mats.Dark, root, Around(i * 120f + 60f, 2.9f, 0.5f), Vector3.one);
            }
            Gfx.MeshObj("Aft skirt", MeshKit.Cylinder(R, R, 1.8f, 40, true, false), Mats.Dark, root, Vector3.up * 2.2f, Vector3.one);
            Gfx.MeshObj("Body", MeshKit.Cylinder(R, R, Top - 4f, 40, false, false), Steel, root, Vector3.up * 4f, Vector3.one);
            // weld seams every 2 m
            var seam = MeshKit.Cylinder(R + 0.03f, R + 0.03f, 0.06f, 40, false, false);
            for (float y = 5f; y < Top; y += 2f) Gfx.MeshObj("Seam", seam, Mats.Gray, root, Vector3.up * y, Vector3.one, false);
            Ring(R + 0.05f, 0.4f, 8f, Gfx.Lit(accent, 0.4f), root);
            Ring(R + 0.06f, 3f, 29f, Mats.Panel, root);
            // landing thrusters high on the body (they keep the main engines from blasting the surface)
            for (int i = 0; i < 12; i++)
            {
                Facing(Mats.Dark, root, i * 30f, R + 0.35f, 37.5f, new Vector3(0.9f, 1.6f, 0.7f), true);
                Gfx.MeshObj("Thruster", MeshKit.Cylinder(0.35f, 0.18f, 0.5f, 10, false, false), Mats.Black, root, Around(i * 30f, R + 0.35f, 36.2f), Vector3.one, false);
            }
            // crew cabin windows, two rows facing the elevator side (+z)
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 7; i++)
                    Facing(Mats.GlowCyan, root, -36f + i * 12f, R + 0.02f, 40.2f + row * 1.3f, new Vector3(0.55f, 0.75f, 0.08f));
            // airlock hatch
            P(PrimitiveType.Cube, Mats.Gray, root, new Vector3(0, 35.6f, R + 0.05f), new Vector3(2.2f, 2.8f, 0.2f));
            P(PrimitiveType.Cube, Mats.Dark, root, new Vector3(0, 35.5f, R + 0.16f), new Vector3(1.6f, 2.3f, 0.04f), false);
            P(PrimitiveType.Sphere, Mats.GlowGreen, root, new Vector3(1.4f, 37f, R + 0.12f), Vector3.one * 0.3f, false);
            // elevator: rails, hoist arm, cables and the cage waiting on the surface
            foreach (float x in new[] { -1.4f, 1.4f })
            {
                Gfx.Bar(new Vector3(x, 0.1f, R + 0.9f), new Vector3(x, 37.5f, R + 0.9f), 0.25f, Mats.Metal, root);
                for (float y = 4f; y < 37f; y += 4f) Gfx.Bar(new Vector3(x, y, R + 0.9f), new Vector3(x, y, R), 0.12f, Mats.Metal, root);
            }
            Gfx.Bar(new Vector3(0, 38.2f, R), new Vector3(0, 38.2f, R + 2.2f), 0.35f, Mats.Metal, root);
            Gfx.Rod(new Vector3(-0.6f, 2.9f, R + 1.7f), new Vector3(-0.6f, 38.1f, R + 1.9f), 0.03f, Mats.Dark, root, false);
            Gfx.Rod(new Vector3(0.6f, 2.9f, R + 1.7f), new Vector3(0.6f, 38.1f, R + 1.9f), 0.03f, Mats.Dark, root, false);
            var cage = Gfx.Obj("Elevator", root, new Vector3(0, 0.2f, R + 1.7f)).transform;
            P(PrimitiveType.Cube, Mats.Gray, cage, Vector3.zero, new Vector3(2.6f, 0.15f, 2.2f));
            P(PrimitiveType.Cube, Mats.Gray, cage, Vector3.up * 2.6f, new Vector3(2.6f, 0.12f, 2.2f));
            for (int i = 0; i < 4; i++)
            {
                var c = new Vector3(i < 2 ? -1.25f : 1.25f, 0, i % 2 == 0 ? -1.05f : 1.05f);
                Gfx.Rod(c, c + Vector3.up * 2.6f, 0.05f, Mats.Metal, cage);
            }
            Gfx.Bar(new Vector3(-1.25f, 1.1f, 1.05f), new Vector3(1.25f, 1.1f, 1.05f), 0.06f, Mats.Yellow, cage);
            Gfx.Bar(new Vector3(-1.25f, 1.1f, -1.05f), new Vector3(1.25f, 1.1f, -1.05f), 0.06f, Mats.Yellow, cage);
            P(PrimitiveType.Sphere, Mats.GlowOrange, cage, new Vector3(1.25f, 2.75f, 1.05f), Vector3.one * 0.15f, false);
            // side antenna near the cabin
            Gfx.Rod(Around(-90f, R, 39f), Around(-90f, R + 1.6f, 39.5f), 0.06f, Mats.Metal, root);
            var dish = Gfx.MeshObj("Dish", MeshKit.Cylinder(0.12f, 0.7f, 0.3f, 18, true, false), Mats.White, root, Around(-90f, R + 1.7f, 39.5f), Vector3.one);
            dish.transform.localRotation = Quaternion.Euler(0, 0, 70f);
            // nose, docking port, beacon
            Gfx.MeshObj("Nose", MeshKit.Cylinder(R, 1.4f, 6.5f, 40, false, false), Steel, root, Vector3.up * Top, Vector3.one);
            Gfx.MeshObj("Tip", MeshKit.Cylinder(1.4f, 0.5f, 1.4f, 24, false, true), Steel, root, Vector3.up * (Top + 6.5f), Vector3.one);
            P(PrimitiveType.Cylinder, Mats.Gray, root, Vector3.up * (Top + 8f), new Vector3(1.1f, 0.12f, 1.1f));
            P(PrimitiveType.Sphere, Mats.GlowRed, root, Vector3.up * (Top + 8.3f), Vector3.one * 0.4f, false);
            return root;
        }

        // Moon: VSAT-style vertical solar array. 18 m mast, 3 m x 12 m panel that turns to follow the low polar Sun.
        public static Transform SolarMast(Transform parent)
        {
            var root = Gfx.Obj("Solar mast", parent, Vector3.zero).transform;
            P(PrimitiveType.Cylinder, Mats.Gray, root, Vector3.up * 0.4f, new Vector3(2.2f, 0.4f, 2.2f));
            for (int i = 0; i < 3; i++)
            {
                Gfx.Rod(Around(i * 120f, 2.6f, 0.05f), Vector3.up * 3.5f, 0.09f, Mats.Metal, root);
                P(PrimitiveType.Cylinder, Mats.Metal, root, Around(i * 120f, 2.6f, 0.05f), new Vector3(0.7f, 0.05f, 0.7f));
            }
            Gfx.Rod(Vector3.up * 0.8f, Vector3.up * 18.5f, 0.2f, Mats.Metal, root);
            for (float y = 2f; y < 18f; y += 1.5f) P(PrimitiveType.Cylinder, Mats.Gray, root, Vector3.up * y, new Vector3(0.48f, 0.05f, 0.48f), false);
            P(PrimitiveType.Cube, Mats.Panel, root, new Vector3(0, 12f, 0.35f), new Vector3(3f, 12f, 0.06f));
            P(PrimitiveType.Cube, Mats.Dark, root, new Vector3(0, 12f, 0.3f), new Vector3(3.1f, 12.1f, 0.04f));
            for (int k = 0; k < 5; k++) P(PrimitiveType.Cube, Mats.Metal, root, new Vector3(0, 6.5f + k * 2.75f, 0.25f), new Vector3(3.2f, 0.08f, 0.12f), false);
            P(PrimitiveType.Cube, Mats.Gray, root, Vector3.up * 18.6f, new Vector3(0.7f, 0.5f, 0.7f));
            P(PrimitiveType.Sphere, Mats.GlowRed, root, Vector3.up * 19.1f, Vector3.one * 0.3f, false);
            P(PrimitiveType.Cube, Mats.Gray, root, new Vector3(1.4f, 0.5f, 0), new Vector3(0.7f, 1f, 0.5f));
            return root;
        }

        // Moon: Fission Surface Power. A 40 kW reactor on its lander, shield cone at the bottom, radiator fins on a mast.
        public static Transform FissionPower(Transform parent)
        {
            var root = Gfx.Obj("Fission power", parent, Vector3.zero).transform;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f;
                Gfx.Rod(Around(a, 1.6f, 1.6f), Around(a, 2.6f, 0.1f), 0.1f, Mats.Metal, root);
                P(PrimitiveType.Cylinder, Mats.Metal, root, Around(a, 2.6f, 0.05f), new Vector3(0.8f, 0.05f, 0.8f));
            }
            Gfx.MeshObj("Deck", MeshKit.Cylinder(2f, 2f, 0.8f, 8, true, true, true), Mats.Gold, root, Vector3.up * 1.2f, Vector3.one);
            Gfx.MeshObj("Shield", MeshKit.Cylinder(1.3f, 0.6f, 2.2f, 24, false, true), Mats.Gray, root, Vector3.up * 2f, Vector3.one);
            Gfx.Rod(Vector3.up * 4f, Vector3.up * 10f, 0.18f, Mats.Metal, root);
            for (int i = 0; i < 4; i++) Facing(Mats.White, root, i * 90f, 0.9f, 7.2f, new Vector3(0.06f, 5f, 1.4f), true);
            P(PrimitiveType.Cylinder, Mats.Dark, root, Vector3.up * 10.3f, new Vector3(0.9f, 0.35f, 0.9f));
            P(PrimitiveType.Cube, Mats.Yellow, root, new Vector3(0, 1.3f, -2.02f), new Vector3(0.8f, 0.5f, 0.02f), false);
            P(PrimitiveType.Sphere, Mats.GlowOrange, root, Vector3.up * 10.8f, Vector3.one * 0.25f, false);
            return root;
        }

        // Moon: Lunar Terrain Vehicle, open two-seat rover, about 4 m long with 1 m wheels.
        public static Transform Rover(Transform parent, Color accent)
        {
            var root = Gfx.Obj("Rover", parent, Vector3.zero).transform;
            var acc = Gfx.Lit(accent, 0.4f);
            P(PrimitiveType.Cube, Mats.Gray, root, Vector3.up * 0.95f, new Vector3(2.0f, 0.3f, 3.8f));
            P(PrimitiveType.Cube, Mats.Dark, root, Vector3.up * 0.75f, new Vector3(1.6f, 0.2f, 3.2f));
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -1.15f : 1.15f, z = i < 2 ? 1.35f : -1.35f;
                var w = P(PrimitiveType.Cylinder, Mats.Black, root, new Vector3(x, 0.5f, z), new Vector3(1f, 0.16f, 1f));
                w.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                var hub = P(PrimitiveType.Cylinder, Mats.Metal, root, new Vector3(x * 1.08f, 0.5f, z), new Vector3(0.4f, 0.04f, 0.4f), false);
                hub.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                var fender = P(PrimitiveType.Cube, acc, root, new Vector3(x, 1.08f, z), new Vector3(0.4f, 0.05f, 1.1f));
                fender.transform.localRotation = Quaternion.Euler(0, 0, 0);
                Gfx.Rod(new Vector3(x * 0.7f, 0.85f, z), new Vector3(x, 0.5f, z), 0.06f, Mats.Metal, root);
            }
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.5f : 0.5f;
                P(PrimitiveType.Cube, Mats.White, root, new Vector3(x, 1.25f, 0.1f), new Vector3(0.7f, 0.15f, 0.7f));
                var back = P(PrimitiveType.Cube, Mats.White, root, new Vector3(x, 1.7f, -0.25f), new Vector3(0.7f, 0.85f, 0.12f));
                back.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
            }
            // console with a screen
            P(PrimitiveType.Cube, Mats.Gray, root, new Vector3(0, 1.45f, 0.95f), new Vector3(1.4f, 0.6f, 0.2f));
            var scr = P(PrimitiveType.Cube, Mats.GlowCyan, root, new Vector3(0, 1.6f, 0.84f), new Vector3(0.6f, 0.3f, 0.02f), false);
            Gfx.Rod(new Vector3(0, 1.3f, 0.7f), new Vector3(0, 1.6f, 0.45f), 0.03f, Mats.Dark, root);
            // headlights
            foreach (float x in new[] { -0.7f, 0.7f }) P(PrimitiveType.Sphere, Mats.GlowWhite, root, new Vector3(x, 1.05f, 1.92f), Vector3.one * 0.16f, false);
            // cargo rack and solar panel at the back
            P(PrimitiveType.Cube, Mats.Metal, root, new Vector3(0, 1.2f, -1.4f), new Vector3(1.8f, 0.06f, 1.0f));
            P(PrimitiveType.Cube, Mats.Yellow, root, new Vector3(-0.45f, 1.45f, -1.4f), new Vector3(0.6f, 0.45f, 0.6f));
            P(PrimitiveType.Cube, acc, root, new Vector3(0.45f, 1.4f, -1.4f), new Vector3(0.6f, 0.35f, 0.6f));
            var sp = P(PrimitiveType.Cube, Mats.Panel, root, new Vector3(0, 2.3f, -1.6f), new Vector3(1.9f, 0.04f, 1.1f));
            sp.transform.localRotation = Quaternion.Euler(-15f, 0, 0);
            Gfx.Rod(new Vector3(-0.8f, 1.2f, -1.6f), new Vector3(-0.8f, 2.25f, -1.6f), 0.03f, Mats.Metal, root);
            Gfx.Rod(new Vector3(0.8f, 1.2f, -1.6f), new Vector3(0.8f, 2.25f, -1.6f), 0.03f, Mats.Metal, root);
            // camera mast and dish
            Gfx.Rod(new Vector3(0.85f, 1.1f, 0.9f), new Vector3(0.85f, 2.5f, 0.9f), 0.04f, Mats.Metal, root);
            P(PrimitiveType.Cube, Mats.Gray, root, new Vector3(0.85f, 2.6f, 0.9f), new Vector3(0.45f, 0.18f, 0.18f));
            foreach (float x in new[] { 0.7f, 1.0f }) P(PrimitiveType.Sphere, Mats.Glass, root, new Vector3(x, 2.6f, 1.0f), Vector3.one * 0.1f, false);
            Gfx.Rod(new Vector3(-0.85f, 1.1f, -0.6f), new Vector3(-0.85f, 2.6f, -0.6f), 0.03f, Mats.Metal, root);
            var dish = Gfx.MeshObj("Dish", MeshKit.Cylinder(0.06f, 0.45f, 0.18f, 16, true, false), Mats.White, root, new Vector3(-0.85f, 2.6f, -0.6f), Vector3.one);
            dish.transform.localRotation = Quaternion.Euler(-35f, 0, 0);
            return root;
        }

        // Mars: crewed Mars Ascent Vehicle on its descent stage (NASA design reference concept), about 15 m tall.
        public static Transform MarsMav(Transform parent, Color accent)
        {
            var root = Gfx.Obj("Ascent vehicle", parent, Vector3.zero).transform;
            var acc = Gfx.Lit(accent, 0.4f);
            // descent stage: octagonal deck on four legs, four landing engines, propellant tanks
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f; var foot = Around(a, 6f, 0.2f);
                Gfx.Rod(Around(a, 3.6f, 2.6f), foot, 0.18f, Mats.Metal, root);
                Gfx.Rod(Around(a, 3.6f, 1.4f), foot, 0.12f, Mats.Metal, root);
                P(PrimitiveType.Cylinder, Mats.Metal, root, foot, new Vector3(1.4f, 0.1f, 1.4f));
                Gfx.MeshObj("Engine", MeshKit.Cylinder(0.6f, 0.3f, 1.1f, 14, false, false), Mats.Dark, root, Around(a, 2.2f, 0.8f), Vector3.one);
                P(PrimitiveType.Sphere, Mats.Gold, root, Around(a + 45f, 3f, 3.9f), Vector3.one * 1.6f);
                P(PrimitiveType.Cylinder, Mats.Metal, root, Around(a + 45f, 3f, 3.25f), new Vector3(0.5f, 0.15f, 0.5f));
            }
            Gfx.MeshObj("Deck", MeshKit.Cylinder(4f, 4f, 1.2f, 8, true, true, true), Mats.Gold, root, Vector3.up * 1.9f, Vector3.one);
            Gfx.MeshObj("Deck top", MeshKit.Cylinder(4.05f, 4.05f, 0.1f, 8, false, true, true), Mats.Gray, root, Vector3.up * 3.1f, Vector3.one);
            // railing round the deck
            for (int i = 0; i < 8; i++)
            {
                Gfx.Rod(Around(i * 45f + 22.5f, 3.75f, 3.2f), Around(i * 45f + 22.5f, 3.75f, 4.2f), 0.03f, Mats.Metal, root);
                Gfx.Bar(Around(i * 45f + 22.5f, 3.75f, 4.2f), Around(i * 45f + 67.5f, 3.75f, 4.2f), 0.05f, Mats.Yellow, root);
            }
            // ascent stage: 4.4 m wide, crew cabin on top
            Gfx.MeshObj("Ascent stage", MeshKit.Cylinder(2.2f, 2.2f, 7f, 32, false, false), Mats.White, root, Vector3.up * 3.2f, Vector3.one);
            var seam = MeshKit.Cylinder(2.22f, 2.22f, 0.05f, 32, false, false);
            for (float y = 4.5f; y < 10f; y += 1.5f) Gfx.MeshObj("Seam", seam, Mats.Gray, root, Vector3.up * y, Vector3.one, false);
            Ring(2.23f, 0.5f, 10.2f, acc, root, 32);
            Gfx.MeshObj("Cabin", MeshKit.Cylinder(2.2f, 1.3f, 3.2f, 32, false, true), Mats.White, root, Vector3.up * 10.7f, Vector3.one);
            for (int i = 0; i < 4; i++) Facing(Mats.GlowCyan, root, -30f + i * 20f, 1.95f, 12.1f, new Vector3(0.4f, 0.35f, 0.25f));
            P(PrimitiveType.Cube, Mats.Gray, root, new Vector3(0, 11.3f, 2.12f), new Vector3(1.0f, 1.2f, 0.15f));
            P(PrimitiveType.Sphere, Mats.GlowGreen, root, new Vector3(0.7f, 11.8f, 2.1f), Vector3.one * 0.15f, false);
            // ladder from deck to hatch
            foreach (float x in new[] { -0.4f, 0.4f }) Gfx.Bar(new Vector3(x, 3.2f, 2.6f), new Vector3(x, 10.8f, 2.3f), 0.06f, Mats.Metal, root);
            for (float y = 3.6f; y < 10.6f; y += 0.45f) Gfx.Bar(new Vector3(-0.4f, y, 2.6f - (y - 3.2f) * 0.04f), new Vector3(0.4f, y, 2.6f - (y - 3.2f) * 0.04f), 0.04f, Mats.Metal, root, false);
            // thruster quads and docking tip
            for (int i = 0; i < 4; i++) Facing(Mats.Dark, root, i * 90f + 45f, 1.75f, 13.0f, new Vector3(0.35f, 0.35f, 0.35f), true);
            P(PrimitiveType.Cylinder, Mats.Gray, root, Vector3.up * 14.1f, new Vector3(1.0f, 0.2f, 1.0f));
            P(PrimitiveType.Sphere, Mats.GlowRed, root, Vector3.up * 14.5f, Vector3.one * 0.3f, false);
            return root;
        }

        // Mars: Mars Dune Alpha (NASA CHAPEA, 3D-printed, about 160 m²). Printed layered walls round a 13 m x 10 m
        // floor, four vaulted roof bays, an airlock in front. Inside: four crew bunks, galley, plant shelf,
        // treadmill, workstation and suits. You can walk in.
        public static Hab DuneAlpha(Transform parent, Color accent)
        {
            var h = NewHab("Habitat", parent); var r = h.root;
            var acc = Gfx.Lit(accent, 0.4f);
            // printed concrete: 2 cm grooves every 20 cm, one texture for every wall piece (all are the same height)
            var printTex = Gfx.Tex(4, 64, (x, y) => y % 4 == 0 ? Gfx.Hex("#9a7454") : (y / 4) % 2 == 0 ? Gfx.Hex("#c39a74") : Gfx.Hex("#b78c66"), true, TextureWrapMode.Repeat);
            var print = Gfx.LitTex(printTex, Color.white, 0.08f);
            var slab = Gfx.Lit(Gfx.Hex("#ad8460"), 0.08f);
            const float A = 6.5f, B = 5f, WallTop = 3.5f, T = 0.3f;
            int n = 24; float step = 360f / n;
            for (int i = 0; i < n - 1; i++)   // the last segment is the doorway
                Wall(r, print, Ell(270f + step * 0.5f + i * step, A, B), Ell(270f + step * 1.5f + i * step, A, B), 0f, WallTop, T);
            Gfx.MeshObj("Floor", MeshKit.Disc(A, 40), Mats.Gray, r, Vector3.up * Floor, new Vector3(1f, 1f, B / A), false);
            // slit windows (outside face)
            foreach (float deg in new[] { 20f, 160f, 200f, 340f, 60f, 120f })
            {
                var at = Ell(deg, A + T * 0.5f + 0.01f, B + T * 0.5f + 0.01f); float t = deg * Mathf.Deg2Rad;
                var nrm = new Vector3(Mathf.Cos(t) / A, 0, Mathf.Sin(t) / B).normalized;
                var win = P(PrimitiveType.Cube, Mats.GlowCyan, r, new Vector3(at.x, 2.0f, at.y), new Vector3(0.9f, 0.35f, 0.04f), false);
                win.transform.localRotation = Quaternion.LookRotation(nrm);
            }
            // roof: slab plus four barrel vaults, each kept inside the wall outline
            Gfx.MeshObj("Roof slab", MeshKit.Disc(A + T * 0.5f, 40), slab, h.roof, Vector3.up * WallTop, new Vector3(1f, 1f, B / A));
            foreach (float x in new[] { -4.2f, -1.4f, 1.4f, 4.2f })
            {
                float edge = Mathf.Abs(x) + 1.4f, half = B * Mathf.Sqrt(1f - (edge / A) * (edge / A));
                var v = P(PrimitiveType.Cylinder, print, h.roof, new Vector3(x, WallTop, 0), new Vector3(2.7f, half, 2.0f));
                v.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            }
            P(PrimitiveType.Cube, Mats.Gray, h.roof, new Vector3(-2.8f, WallTop + 1.3f, 2.4f), new Vector3(1.2f, 0.7f, 0.9f));
            P(PrimitiveType.Cube, Mats.Gray, h.roof, new Vector3(2.8f, WallTop + 1.3f, 2.4f), new Vector3(1.2f, 0.7f, 0.9f));
            Gfx.Rod(new Vector3(0, WallTop + 0.8f, -2f), new Vector3(0, WallTop + 4.2f, -2f), 0.06f, Mats.Metal, h.roof);
            var dish = Gfx.MeshObj("Dish", MeshKit.Cylinder(0.1f, 0.7f, 0.3f, 18, true, false), Mats.White, h.roof, new Vector3(0, WallTop + 3.5f, -2f), Vector3.one);
            dish.transform.localRotation = Quaternion.Euler(-50f, 0, 0);
            P(PrimitiveType.Sphere, Mats.GlowRed, h.roof, new Vector3(0, WallTop + 4.3f, -2f), Vector3.one * 0.18f, false);
            Vestibule(h, print, acc, -B + 0.3f, -B - 1.9f, 1.15f, 2.8f);
            P(PrimitiveType.Cube, Mats.Gray, r, new Vector3(A * 0.72f, 0.6f, -B * 0.72f - 0.4f), new Vector3(0.9f, 1.2f, 0.6f));
            P(PrimitiveType.Cube, Mats.GlowGreen, r, new Vector3(A * 0.72f, 0.95f, -B * 0.72f - 0.71f), new Vector3(0.3f, 0.1f, 0.02f), false);
            h.props.Add(new Vector3(A * 0.72f, -B * 0.72f - 0.4f, 0.6f));
            // inside: four crew bunks along the back, galley in the middle, plants and treadmill left, desk and suits right
            foreach (float x in new[] { -2.7f, -0.9f, 0.9f, 2.7f }) Bunk(h, x, 2.9f, 0f, acc, false);
            Table(h, 0f, -0.6f, 4);
            Plants(h, -4.9f, 0.2f, 90f);
            Treadmill(h, -3.3f, -2.4f, 0f);
            Desk(h, 4.9f, 0.4f, -90f);
            Suit(h, 3.0f, -3.4f, 0f, acc);
            Suit(h, 3.9f, -2.8f, -30f, acc);
            Tanks(h, -1.9f, -3.6f);
            FloorLight(r, new Vector3(0, 3.1f, 0), 14f);
            h.poly = ArcPoly(A - T * 0.5f - 0.05f, B - T * 0.5f - 0.05f, n, 0.75f, -B - 1.9f);
            h.doorEdge = h.poly.Length - 2;
            h.wallTop = WallTop + 1.2f;
            return h;
        }

        // Mars: a solar field, two rows of six tilted panels.
        public static Transform SolarField(Transform parent)
        {
            var root = Gfx.Obj("Solar field", parent, Vector3.zero).transform;
            for (int i = 0; i < 12; i++)
            {
                var at = new Vector3(-5.5f + (i % 6) * 2.2f, 0, i < 6 ? -1.6f : 1.6f);
                Gfx.Rod(at, at + Vector3.up * 1.1f, 0.05f, Mats.Metal, root);
                Gfx.Rod(at + new Vector3(0, 0, 0.5f), at + new Vector3(0, 0.9f, 0.1f), 0.03f, Mats.Metal, root);
                var p = P(PrimitiveType.Cube, Mats.Panel, root, at + Vector3.up * 1.2f, new Vector3(2f, 0.05f, 1.4f));
                p.transform.localRotation = Quaternion.Euler(-25f, 0, 0);
            }
            Gfx.Bar(new Vector3(-6.6f, 0.15f, 0), new Vector3(6.6f, 0.15f, 0), 0.1f, Mats.Dark, root);
            P(PrimitiveType.Cube, Mats.Gray, root, new Vector3(7.2f, 0.6f, 0), new Vector3(0.8f, 1.2f, 0.8f));
            P(PrimitiveType.Cube, Mats.GlowGreen, root, new Vector3(7.2f, 0.9f, -0.41f), new Vector3(0.3f, 0.1f, 0.02f), false);
            return root;
        }

        // Europa: NASA Europa Lander concept. Hexagonal body about 2.6 m across, four legs, a sampling arm
        // with a scoop, a stereo camera mast and a high-gain dish.
        public static Transform EuropaLander(Transform parent, Color accent)
        {
            var root = Gfx.Obj("Europa lander", parent, Vector3.zero).transform;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f; var foot = Around(a, 2.5f, 0.1f);
                Gfx.Rod(Around(a, 1.1f, 1.0f), foot, 0.08f, Mats.Metal, root);
                Gfx.Rod(Around(a, 1.1f, 1.6f), foot, 0.06f, Mats.Metal, root);
                P(PrimitiveType.Cylinder, Mats.Metal, root, foot, new Vector3(0.7f, 0.05f, 0.7f));
            }
            Gfx.MeshObj("Body", MeshKit.Cylinder(1.3f, 1.3f, 1.0f, 6, true, true, true), Mats.Gold, root, Vector3.up * 0.9f, Vector3.one);
            Gfx.MeshObj("Deck", MeshKit.Cylinder(1.35f, 1.35f, 0.08f, 6, true, true, true), Mats.White, root, Vector3.up * 1.9f, Vector3.one);
            // radiation vault for the electronics, sample box, batteries
            P(PrimitiveType.Cube, Gfx.Lit(Gfx.Hex("#aab4c2"), 0.7f, 0.85f), root, new Vector3(-0.5f, 2.25f, -0.4f), new Vector3(0.8f, 0.6f, 0.7f));
            P(PrimitiveType.Cube, Gfx.Lit(accent, 0.4f), root, new Vector3(0.5f, 2.15f, -0.5f), new Vector3(0.5f, 0.4f, 0.5f));
            P(PrimitiveType.Cube, Mats.Dark, root, new Vector3(-0.6f, 2.1f, 0.45f), new Vector3(0.5f, 0.3f, 0.4f));
            // high-gain dish
            Gfx.Rod(new Vector3(0.5f, 1.9f, 0.4f), new Vector3(0.5f, 3.0f, 0.4f), 0.05f, Mats.Metal, root);
            var dishMat = Gfx.Lit(Gfx.Hex("#eef1f6"), 0.4f);
            if (dishMat.HasProperty("_Cull")) dishMat.SetFloat("_Cull", 0f);
            var dish = Gfx.MeshObj("Dish", MeshKit.Cylinder(0.15f, 0.75f, 0.3f, 24, true, false), dishMat, root, new Vector3(0.5f, 3.0f, 0.4f), Vector3.one);
            dish.transform.localRotation = Quaternion.Euler(-40f, 0, 0);
            Gfx.Rod(new Vector3(0.5f, 3.1f, 0.4f), new Vector3(0.5f, 3.6f, 0.65f), 0.02f, Mats.Metal, root);
            // stereo camera mast
            Gfx.Rod(new Vector3(-0.9f, 1.9f, 0.7f), new Vector3(-0.9f, 3.4f, 0.7f), 0.04f, Mats.Metal, root);
            P(PrimitiveType.Cube, Mats.Gray, root, new Vector3(-0.9f, 3.5f, 0.7f), new Vector3(0.5f, 0.18f, 0.2f));
            foreach (float x in new[] { -1.05f, -0.75f }) P(PrimitiveType.Sphere, Mats.Glass, root, new Vector3(x, 3.5f, 0.82f), Vector3.one * 0.1f, false);
            // sampling arm reaching to the ice in front
            var sh = new Vector3(0, 1.6f, 1.2f); var el = new Vector3(0, 2.6f, 2.2f); var wr = new Vector3(0, 0.5f, 2.9f);
            P(PrimitiveType.Sphere, Mats.Gray, root, sh, Vector3.one * 0.2f);
            Gfx.Rod(sh, el, 0.07f, Mats.Metal, root);
            P(PrimitiveType.Sphere, Mats.Gray, root, el, Vector3.one * 0.16f);
            Gfx.Rod(el, wr, 0.06f, Mats.Metal, root);
            P(PrimitiveType.Cube, Mats.Gray, root, wr, new Vector3(0.35f, 0.25f, 0.3f));
            Gfx.Rod(wr, wr + new Vector3(0, -0.4f, 0.1f), 0.04f, Mats.Metal, root);
            P(PrimitiveType.Sphere, Mats.GlowCyan, root, wr + Vector3.up * 0.18f, Vector3.one * 0.1f, false);
            return root;
        }

        // Titan: Dragonfly rotorcraft, landed. About 3 m long, eight 1.35 m rotors in four stacked pairs, landing skids,
        // a power unit at the back and a dish on top.
        public static Transform Dragonfly(Transform parent, Color accent)
        {
            var root = Gfx.Obj("Dragonfly", parent, Vector3.zero).transform;
            var acc = Gfx.Lit(accent, 0.4f);
            P(PrimitiveType.Cube, Mats.White, root, Vector3.up * 1.05f, new Vector3(1.5f, 0.9f, 3.0f));
            P(PrimitiveType.Cube, Mats.Gold, root, Vector3.up * 0.55f, new Vector3(1.3f, 0.15f, 2.6f));
            P(PrimitiveType.Cube, acc, root, new Vector3(0, 1.05f, 1.51f), new Vector3(1.2f, 0.15f, 0.02f), false);
            // front cameras and lights
            foreach (float x in new[] { -0.4f, 0.4f })
            {
                P(PrimitiveType.Sphere, Mats.Glass, root, new Vector3(x, 0.8f, 1.52f), Vector3.one * 0.14f, false);
                P(PrimitiveType.Sphere, Mats.GlowWhite, root, new Vector3(x, 0.62f, 1.45f), Vector3.one * 0.1f, false);
            }
            // skids
            foreach (float x in new[] { -0.75f, 0.75f })
            {
                Gfx.Bar(new Vector3(x, 0.08f, -1.4f), new Vector3(x, 0.08f, 1.4f), 0.1f, Mats.Metal, root);
                Gfx.Bar(new Vector3(x, 0.08f, 1.4f), new Vector3(x, 0.3f, 1.65f), 0.1f, Mats.Metal, root);
                Gfx.Rod(new Vector3(x, 0.1f, -0.8f), new Vector3(x * 0.8f, 0.55f, -0.8f), 0.04f, Mats.Metal, root);
                Gfx.Rod(new Vector3(x, 0.1f, 0.8f), new Vector3(x * 0.8f, 0.55f, 0.8f), 0.04f, Mats.Metal, root);
            }
            // drill under the body
            Gfx.Rod(new Vector3(0.3f, 0.5f, 0.9f), new Vector3(0.3f, 0.05f, 0.9f), 0.04f, Mats.Dark, root);
            // four arms, each with a pair of stacked rotors
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f, sz = i < 2 ? 1f : -1f;
                var hub = new Vector3(sx * 1.55f, 1.45f, sz * 1.3f);
                Gfx.Bar(new Vector3(sx * 0.7f, 1.4f, sz * 1.0f), hub, 0.1f, Mats.Metal, root);
                P(PrimitiveType.Cylinder, Mats.Gray, root, hub, new Vector3(0.14f, 0.2f, 0.14f));
                for (int k = 0; k < 2; k++)
                {
                    var y = hub + Vector3.up * (k == 0 ? -0.16f : 0.16f);
                    P(PrimitiveType.Cylinder, Mats.Dark, root, y, new Vector3(0.18f, 0.03f, 0.18f), false);
                    var blade = P(PrimitiveType.Cube, Mats.Dark, root, y, new Vector3(1.35f, 0.025f, 0.16f));
                    blade.transform.localRotation = Quaternion.Euler(0, i * 37f + k * 60f, 0);
                }
            }
            // high-gain dish on top
            P(PrimitiveType.Cylinder, Mats.Gray, root, Vector3.up * 1.6f, new Vector3(0.2f, 0.1f, 0.2f));
            var dish = Gfx.MeshObj("Dish", MeshKit.Cylinder(0.08f, 0.5f, 0.15f, 20, true, false), Mats.White, root, Vector3.up * 1.68f, Vector3.one);
            dish.transform.localRotation = Quaternion.Euler(-15f, 0, 0);
            // MMRTG power unit at the back: a finned drum lying along the body, tilted up, on a bracket
            var pu = Gfx.Obj("Power unit", root, new Vector3(0, 1.15f, -1.85f)).transform;
            pu.localRotation = Quaternion.Euler(-60f, 0, 0);
            Gfx.MeshObj("Core", MeshKit.Cylinder(0.2f, 0.2f, 0.66f, 12, true, true), Mats.Gray, pu, Vector3.down * 0.33f, Vector3.one);
            for (int i = 0; i < 8; i++) Facing(Mats.Gray, pu, i * 45f + 22.5f, 0.27f, 0f, new Vector3(0.025f, 0.6f, 0.16f), true);
            Gfx.Bar(new Vector3(0, 1.15f, -1.5f), new Vector3(0, 1.15f, -1.85f), 0.12f, Mats.Metal, root);
            P(PrimitiveType.Sphere, Mats.GlowRed, root, new Vector3(0, 1.6f, 1.0f), Vector3.one * 0.1f, false);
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
