using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace AstroScout
{
    // Space background shared by the map and the travel scene.
    public static class SpaceEnv
    {
        static Material sky;
        public static void Apply(Camera cam, Light sun)
        {
            if (sky == null) sky = Gfx.Sky(new Color(0.004f, 0.005f, 0.012f), new Color(0.02f, 0.02f, 0.045f), new Color(0.004f, 0.005f, 0.012f), new Vector3(0.3f, 0.1f, 1f), new Color(0.25f, 0.2f, 0.4f), 0.15f, 0.35f);
            if (sky != null) { RenderSettings.skybox = sky; cam.clearFlags = CameraClearFlags.Skybox; }
            else { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.07f, 0.075f, 0.1f);
            if (sun != null) sun.enabled = false;
            cam.farClipPlane = 6000f; cam.nearClipPlane = 0.3f; cam.fieldOfView = 50f;
        }
    }

    public class MapPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Vector2 drag; public float zoom; public bool clicked; public Vector2 clickPos;
        readonly Dictionary<int, Vector2> pts = new Dictionary<int, Vector2>();
        float moved, lastPinch;
        public void OnPointerDown(PointerEventData e) { pts[e.pointerId] = e.position; moved = 0f; if (pts.Count == 2) lastPinch = Pinch(); }
        public void OnDrag(PointerEventData e)
        {
            if (!pts.ContainsKey(e.pointerId)) return;
            moved += e.delta.magnitude;
            float s = UI.Canvas != null ? Mathf.Max(0.01f, UI.Canvas.scaleFactor) : 1f;
            if (pts.Count == 1) drag += e.delta / s;
            pts[e.pointerId] = e.position;
            if (pts.Count == 2) { float d = Pinch(); zoom -= (d - lastPinch) / s * 0.004f; lastPinch = d; }
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (pts.Count == 1 && moved < 14f) { clicked = true; clickPos = e.position; }
            pts.Remove(e.pointerId);
        }
        float Pinch() { Vector2 a = Vector2.zero, b = Vector2.zero; int i = 0; foreach (var kv in pts) { if (i == 0) a = kv.Value; else b = kv.Value; i++; } return (a - b).magnitude; }
        void OnDisable() { pts.Clear(); drag = Vector2.zero; zoom = 0; clicked = false; }
    }

    // Interactive solar-system map (not to scale).
    public class SolarMap
    {
        class Body { public PlanetInfo info; public Transform t; public Text label; public Transform marker; public float radius; }
        Transform root; Light point; RectTransform labels; MapPad pad;
        readonly List<Body> bodies = new List<Body>();
        readonly Billboards bb = new Billboards();
        float yaw = 25f, pitch = 52f, dist = 120f, distTarget = 120f;
        Vector3 focus, focusTarget;
        Body selected;
        static readonly Vector3 Origin = new Vector3(0, 10000f, 0);
        const float SizeK = 1.8f;

        public void Build()
        {
            root = Gfx.Obj("Solar map", null, Origin).transform;
            var sunMat = Gfx.Unlit(Color.white, Blend.Opaque, PlanetTex.Get("sun", 128), 0);
            Gfx.MeshObj("Sun", MeshKit.Sphere(32, 48), sunMat, root, Vector3.zero, Vector3.one * 6f, false, false);
            var glow = Gfx.MeshObj("Sun glow", MeshKit.Quad(), Gfx.Unlit(new Color(1f, 0.8f, 0.45f, 0.7f), Blend.Add, Gfx.SoftDot(), 0, false, 5), root, Vector3.zero, Vector3.one * 17f, false, false);
            bb.items.Add(glow.transform);
            point = Gfx.Obj("Map light", root, Vector3.zero).AddComponent<Light>();
            point.type = LightType.Directional; point.intensity = 1.6f; point.color = new Color(1f, 0.96f, 0.9f);
            point.shadows = LightShadows.None;

            var stars = Gfx.Unlit(Color.white, Blend.Add, Gfx.SoftDot(), 0, true, -50);
            Gfx.MeshObj("Stars", MeshKit.Stars(2200, 2500f, 99, 3.2f), stars, root, Vector3.zero, Vector3.one, false, false);
            var bothSides = MeshKit.Stars(1200, 2500f, 98, 3.2f);
            var st2 = Gfx.MeshObj("Stars2", bothSides, stars, root, Vector3.zero, Vector3.one, false, false);
            st2.transform.localRotation = Quaternion.Euler(180f, 0, 0);

            var orbitMat = Gfx.Unlit(new Color(0.5f, 0.6f, 0.9f, 0.18f), Blend.Add, null, 0, false, 1, CullMode.Off);
            var sphere = MeshKit.Sphere(32, 48);
            foreach (var p in Data.Planets)
            {
                var b = new Body { info = p };
                float size = p.size * SizeK;
                Vector3 pos;
                Transform parent = root;
                if (p.parent == null)
                {
                    pos = Quaternion.Euler(0, p.angle, 0) * Vector3.forward * p.orbit;
                    Gfx.MeshObj("Orbit", MeshKit.Ring(p.orbit - 0.06f, p.orbit + 0.06f, 128), orbitMat, root, Vector3.zero, Vector3.one, false, false);
                }
                else
                {
                    var par = bodies.Find(x => x.info.id == p.parent);
                    parent = par.t.parent;
                    pos = par.t.localPosition + Quaternion.Euler(0, p.angle, 0) * Vector3.forward * (par.info.size * SizeK * 0.5f + p.orbit);
                }
                var mat = Gfx.LitTex(PlanetTex.Get(p.id, 256), Color.white, 0.15f);
                var go = Gfx.MeshObj(p.id, sphere, mat, root, pos, Vector3.one * size, false, false);
                go.transform.localRotation = Quaternion.Euler(p.id == "uranus" ? 90f : 8f, 0, 0);
                b.t = go.transform; b.radius = size * 0.5f;
                if (p.id == "saturn")
                {
                    var rm = Gfx.Unlit(Color.white, Blend.Alpha, PlanetTex.Rings(), 0, false, 2, CullMode.Off);
                    var ring = Gfx.MeshObj("Rings", MeshKit.Ring(0.62f, 1.15f, 96), rm, go.transform, Vector3.zero, Vector3.one, false, false);
                    ring.transform.localRotation = Quaternion.Euler(18f, 0, 0);
                }
                if (p.worldId != null)
                {
                    var mk = Gfx.MeshObj("Marker", MeshKit.Torus(1f, 0.05f, 48, 6), Gfx.Hologram(UI.Cyan, 2f, 6f), root, pos, Vector3.one * (size * 0.5f + 0.9f), false, false);
                    b.marker = mk.transform;
                }
                bodies.Add(b);
            }

            labels = UI.Fill(UI.Root, "Map labels");
            var padImg = labels.gameObject.AddComponent<Image>(); padImg.color = new Color(0, 0, 0, 0); padImg.raycastTarget = true;
            pad = labels.gameObject.AddComponent<MapPad>();
            foreach (var b in bodies)
            {
                b.label = UI.Txt(labels, "Label", "", 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 0), Vector2.zero, new Vector2(260, 40), UI.Black);
                UI.Shade(b.label, 0.8f, 2f);
            }
            Show(false);
        }

        public void Show(bool on)
        {
            root.gameObject.SetActive(on);
            labels.gameObject.SetActive(on);
            point.enabled = on;
        }

        public void Enter(Camera cam, Light sun)
        {
            SpaceEnv.Apply(cam, sun);
            focus = focusTarget = Origin; distTarget = dist = 120f; selected = null;
            foreach (var b in bodies) b.label.text = b.info.name;
        }

        public void Select(string id)
        {
            var b = bodies.Find(x => x.info.id == id);
            if (b == null) return;
            selected = b;
            focusTarget = b.t.position;
            distTarget = Mathf.Clamp(b.radius * 18f + 10f, 14f, 60f);
            Game.I.screens.ShowPlanet(b.info);
            Sfx.Click();
        }

        public bool HasSelection { get { return selected != null; } }

        // Back to the whole-system view: drop the selection, hide the info panel, zoom out.
        public void Deselect()
        {
            if (selected == null) return;
            selected = null;
            focusTarget = Origin; distTarget = 120f;
            Game.I.screens.ShowPlanet(null);
        }

        // Keyboard / gamepad: step through the planets and moons in order.
        public void Cycle(int dir)
        {
            int i = selected != null ? bodies.IndexOf(selected) : -1;
            i = i < 0 ? (dir > 0 ? 0 : bodies.Count - 1) : (i + dir + bodies.Count) % bodies.Count;
            Select(bodies[i].info.id);
        }

        public void Tick(float dt, Camera cam)
        {
            float t = Time.time;
            foreach (var b in bodies)
            {
                b.t.Rotate(0, dt * 12f, 0, UnityEngine.Space.Self);
                if (b.marker != null)
                {
                    float s = b.radius + 0.9f + Mathf.Sin(t * 3f) * 0.12f;
                    b.marker.localScale = Vector3.one * s;
                    b.marker.position = b.t.position;
                    b.marker.rotation = Quaternion.Euler(70f, t * 30f, 0);
                }
            }
            // camera
            yaw += pad.drag.x * 0.2f + GameInput.CamDelta.x * 0.2f;
            pitch = Mathf.Clamp(pitch - pad.drag.y * 0.15f, 15f, 80f);
            pad.drag = Vector2.zero;
            distTarget = Mathf.Clamp(distTarget * (1f + (pad.zoom + GameInput.Zoom) * 1.5f), 10f, 160f); pad.zoom = 0;
            dist = Mathf.Lerp(dist, distTarget, dt * 3f);
            if (selected != null) focusTarget = selected.t.position;
            focus = Vector3.Lerp(focus, focusTarget, dt * 3f);
            var rot = Quaternion.Euler(pitch, yaw, 0);
            cam.transform.position = focus - rot * Vector3.forward * dist;
            cam.transform.rotation = rot;
            point.transform.rotation = rot * Quaternion.Euler(18f, -35f, 0);
            bb.Face(cam);

            // labels
            float scale = UI.Canvas.scaleFactor;
            foreach (var b in bodies)
            {
                Vector3 sp = cam.WorldToScreenPoint(b.t.position - cam.transform.up * (b.radius + 0.6f));
                bool vis = sp.z > 0;
                b.label.gameObject.SetActive(vis);
                if (vis) b.label.rectTransform.anchoredPosition = new Vector2(sp.x / scale, sp.y / scale - 16f);
                b.label.color = b == selected ? UI.Yellow : (b.info.worldId != null ? UI.Cyan : Color.white);
            }

            // picking
            if (pad.clicked)
            {
                pad.clicked = false;
                Body best = null; float bestD = float.MaxValue;
                foreach (var b in bodies)
                {
                    Vector3 c = cam.WorldToScreenPoint(b.t.position);
                    if (c.z <= 0) continue;
                    Vector3 e = cam.WorldToScreenPoint(b.t.position + cam.transform.right * b.radius);
                    float rad = Mathf.Max(34f * scale, (e - c).magnitude * 1.3f);
                    float d = ((Vector2)c - pad.clickPos).magnitude;
                    if (d < rad && d < bestD) { bestD = d; best = b; }
                }
                if (best != null) Select(best.info.id);
                else Deselect();   // tap on empty space: back to the overview
            }
        }
    }
}
