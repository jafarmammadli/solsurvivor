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
        Body selected, next;
        RectTransform pointer; Image pointerArrow; Text pointerLbl;   // edge arrow toward the next mission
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
            pointer = UI.Box(labels, "Next pointer", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80));
            pointerArrow = UI.Icon(pointer, "arrow", UI.Green, new Vector2(0.5f, 0.5f), Vector2.zero, 64);
            pointerLbl = UI.Txt(pointer, "Lbl", "", 26, UI.Green, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 40), UI.Black);
            UI.Shade(pointerLbl, 0.8f, 2f);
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
            string nextId = NextMission();
            next = nextId != null ? bodies.Find(x => x.info.id == nextId) : null;
            foreach (var b in bodies)
            {
                bool land = b.info.worldId != null;
                b.label.text = b == next ? Loc.F("map_next", b.info.name) : b.info.name;
                b.label.fontSize = land ? 30 : 22;
                b.label.rectTransform.sizeDelta = new Vector2(460, 44);
            }
            if (next != null) pointerLbl.text = Loc.F("map_next", next.info.name);
        }

        // The mission to suggest: the first open world (in Data.Worlds order) without all 3 stars.
        public static string NextMission()
        {
            foreach (var w in Data.Worlds) if (Data.Unlocked(w.id) && Save.Stars(w.id) < 3) return w.id;
            return null;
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

        // Keyboard / gamepad: step through the worlds you can land on.
        public void Cycle(int dir)
        {
            // only the worlds you can land on: the rest are a tap away on the map
            var land = bodies.FindAll(x => x.info.worldId != null);
            int i = selected != null ? land.IndexOf(selected) : -1;
            i = i < 0 ? (dir > 0 ? 0 : land.Count - 1) : (i + dir + land.Count) % land.Count;
            Select(land[i].info.id);
        }

        public void Tick(float dt, Camera cam)
        {
            float t = Time.time;
            foreach (var b in bodies)
            {
                b.t.Rotate(0, dt * 12f, 0, UnityEngine.Space.Self);
                if (b.marker != null)
                {
                    // never smaller than a few pixels' worth of ring, so landable worlds stand out from the overview;
                    // the next mission pulses harder
                    float s = Mathf.Max(b.radius + 0.9f, dist * 0.024f) * (1f + Mathf.Sin(t * 3f) * (b == next ? 0.14f : 0.05f));
                    b.marker.localScale = Vector3.one * s;
                    b.marker.position = b.t.position;
                    // ring faces the camera (a tilted ring reads as a thin line from the overview), with a slight wobble
                    b.marker.rotation = Quaternion.LookRotation(cam.transform.forward) * Quaternion.Euler(90f + Mathf.Sin(t * 1.3f) * 12f, 0, 0);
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
                b.label.color = b == selected ? UI.Yellow : b == next ? UI.Green : b.info.worldId != null ? UI.Cyan : new Color(1, 1, 1, 0.5f);
            }
            TickPointer(cam, scale);

            // picking (after the pointer, so a pick shows next frame)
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

        // Arrow on the screen edge toward the next mission while it is off screen (or behind the camera).
        void TickPointer(Camera cam, float scale)
        {
            bool show = false;
            if (next != null && next != selected)
            {
                Vector3 sp = cam.WorldToScreenPoint(next.t.position);
                Vector2 size = new Vector2(Screen.width, Screen.height) / scale;
                Vector2 p = new Vector2(sp.x, sp.y) / scale;
                // free area: right of the mission list, below the header, left of the info panel when it is open
                float x0 = 560f, x1 = size.x - (selected != null ? 760f : 90f), y0 = 90f, y1 = size.y - 240f;
                bool onScreen = sp.z > 0 && p.x > x0 && p.x < x1 && p.y > y0 && p.y < y1;
                if (!onScreen)
                {
                    Vector2 c = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f), d = p - c;
                    if (sp.z < 0) d = -d;                     // behind the camera: the projection is mirrored
                    if (d.sqrMagnitude < 1f) d = Vector2.down;
                    float k = Mathf.Min((x1 - x0) * 0.5f / Mathf.Max(1e-3f, Mathf.Abs(d.x)), (y1 - y0) * 0.5f / Mathf.Max(1e-3f, Mathf.Abs(d.y)));
                    pointer.anchoredPosition = c + d * k;
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    pointerArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, ang - 90f);   // the icon points up
                    pointerLbl.rectTransform.anchoredPosition = -d.normalized * 70f;
                    show = true;
                }
            }
            if (pointer.gameObject.activeSelf != show) pointer.gameObject.SetActive(show);
        }
    }
}
