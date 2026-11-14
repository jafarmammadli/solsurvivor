using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AstroScout
{
    // Short rocket trip from Earth to the chosen world, with three real-number facts.
    public class Travel
    {
        Transform root, rocket, flame, earth, target, streaks;
        Material targetMat; Image fade;
        bool skip;
        readonly Billboards bb = new Billboards();
        static readonly Vector3 Origin = new Vector3(0, 20000f, 0);
        Light point;

        public void Build()
        {
            root = Gfx.Obj("Travel", null, Origin).transform;
            var stars = Gfx.Unlit(Color.white, Blend.Add, Gfx.SoftDot(), 0, true, -50);
            Gfx.MeshObj("Stars", MeshKit.Stars(2000, 2500f, 7, 3f), stars, root, Vector3.zero, Vector3.one, false, false);
            Gfx.MeshObj("Stars2", MeshKit.Stars(1200, 2500f, 8, 3f), stars, root, Vector3.zero, Vector3.one, false, false).transform.localRotation = Quaternion.Euler(180, 0, 0);
            var sphere = MeshKit.Sphere(48, 64);
            earth = Gfx.MeshObj("Earth", sphere, Gfx.LitTex(PlanetTex.Get("earth", 512), Color.white, 0.3f), root, new Vector3(0, -62f, 0), Vector3.one * 120f, false, false).transform;
            targetMat = Gfx.LitTex(PlanetTex.Get("moon", 256), Color.white, 0.2f);
            target = Gfx.MeshObj("Target", sphere, targetMat, root, new Vector3(0, 0, 900f), Vector3.one * 40f, false, false).transform;

            rocket = Gfx.Obj("Rocket", root, Vector3.zero).transform;
            Mats.Init();
            Gfx.Prim(PrimitiveType.Capsule, Mats.White, rocket, new Vector3(0, 1.6f, 0), new Vector3(0.9f, 1.4f, 0.9f));
            Gfx.MeshObj("Nose", MeshKit.Cylinder(0.45f, 0.02f, 1.1f, 20, false, false), Gfx.Lit(Gfx.Hex("#ff6b9a"), 0.4f), rocket, new Vector3(0, 2.75f, 0), Vector3.one);
            Gfx.Prim(PrimitiveType.Sphere, Mats.GlowCyan, rocket, new Vector3(0, 2.1f, 0.42f), new Vector3(0.32f, 0.32f, 0.1f), false);
            for (int i = 0; i < 3; i++)
            {
                var fin = Gfx.Prim(PrimitiveType.Cube, Gfx.Lit(Gfx.Hex("#4cc9f0"), 0.4f), rocket, Quaternion.Euler(0, i * 120f, 0) * new Vector3(0, 0.6f, 0.55f), new Vector3(0.08f, 0.8f, 0.5f));
                fin.transform.localRotation = Quaternion.Euler(0, i * 120f, 0);
            }
            flame = Gfx.MeshObj("Flame", MeshKit.Cone(0.35f, 1.6f, 16), Mats.GlowOrange, rocket, new Vector3(0, 0.25f, 0), Vector3.one, false, false).transform;
            flame.localRotation = Quaternion.Euler(180, 0, 0);
            var fg = Gfx.MeshObj("Flame glow", MeshKit.Quad(), Gfx.Unlit(new Color(1f, 0.6f, 0.2f, 0.8f), Blend.Add, Gfx.SoftDot(), 0, false, 10), flame, new Vector3(0, 0.6f, 0), Vector3.one * 2.2f, false, false);
            bb.items.Add(fg.transform);

            streaks = Gfx.Obj("Speed lines", root, Vector3.zero).transform;
            var sm = Gfx.Unlit(new Color(0.7f, 0.85f, 1f, 0.5f), Blend.Add, Gfx.SoftDot(), 0, false, 12);
            var q = MeshKit.Quad(); var r = new Rand(4);
            for (int i = 0; i < 70; i++)
            {
                var p = r.InCircle(30f);
                var s = Gfx.MeshObj("Line", q, sm, streaks, new Vector3(p.x, p.y, r.R(0, 300)), new Vector3(0.08f, 0.08f, 1f), false, false).transform;
                s.localScale = new Vector3(0.12f, 6f, 1f);
                s.localRotation = Quaternion.Euler(90f, 0, 0);
            }
            point = Gfx.Obj("Light", root, new Vector3(-300, 200, 200)).AddComponent<Light>();
            point.type = LightType.Directional; point.intensity = 1.3f; point.transform.rotation = Quaternion.Euler(30f, 60f, 0);
            point.enabled = false;

            var f = UI.Fill(UI.Root, "Travel fade");
            fade = f.gameObject.AddComponent<Image>(); fade.color = new Color(0, 0, 0, 0); fade.raycastTarget = false;
            Show(false);
        }

        public void Show(bool on)
        {
            root.gameObject.SetActive(on);
            point.enabled = on;
        }

        public void ClearFade() { fade.color = new Color(0, 0, 0, 0); }

        public void Skip() { skip = true; }

        public void Tick(float dt, Camera cam) { bb.Face(cam); }

        public IEnumerator Play(string worldId, Camera cam, Light sun)
        {
            skip = false;
            SpaceEnv.Apply(cam, sun);
            point.enabled = true;
            string texId = worldId == "moon" ? "moon" : worldId;
            Gfx.SetBase(targetMat, Color.white);
            targetMat.SetTexture("_BaseMap", PlanetTex.Get(texId, 256));
            float tSize = worldId == "moon" ? 40f : worldId == "mars" ? 60f : 34f;
            rocket.localPosition = Vector3.zero; rocket.localRotation = Quaternion.identity;
            streaks.gameObject.SetActive(false);
            Sfx.Launch();
            float total = 7.5f, t = 0f;
            fade.transform.SetAsLastSibling();
            while (t < total && !skip)
            {
                float k = t / total;
                // phase 1: launch from Earth, phase 2: cruise, phase 3: arrive
                if (t < 2f)
                {
                    float a = t / 2f;
                    rocket.localPosition = new Vector3(0, a * a * 30f, a * a * 10f);
                    rocket.localRotation = Quaternion.Euler(a * 75f, 0, 0);
                    Vector3 camPos = Origin + new Vector3(9f, 3f + a * 20f, -14f + a * 4f);
                    cam.transform.position = camPos;
                    cam.transform.LookAt(rocket.position + Vector3.up * 1.5f);
                    cam.transform.position += Random.insideUnitSphere * 0.06f * (1f - a);
                }
                else
                {
                    float a = Mathf.Clamp01((t - 2f) / (total - 2f));
                    streaks.gameObject.SetActive(true);
                    Vector3 rp = new Vector3(0, 30f, 10f + a * 760f);
                    rocket.localPosition = rp; rocket.localRotation = Quaternion.Euler(90f, 0, Mathf.Sin(t * 2f) * 6f);
                    target.localPosition = new Vector3(0, 30f, 960f);
                    target.localScale = Vector3.one * tSize * (1f + a * 0.5f);
                    streaks.localPosition = rp;
                    foreach (Transform s in streaks)
                    {
                        var lp = s.localPosition; lp.z -= Time.deltaTime * 260f; if (lp.z < -40f) lp.z += 320f; s.localPosition = lp;
                    }
                    cam.transform.position = rocket.position + new Vector3(4f - a * 2f, 2.2f, -10f);
                    cam.transform.LookAt(rocket.position + Vector3.forward * 8f);
                }
                flame.localScale = new Vector3(1f, 1f + Mathf.Sin(t * 40f) * 0.25f, 1f);
                Game.I.screens.TravelProgress(k, t > 5.2f ? 3 : t > 3.8f ? 2 : t > 2.3f ? 1 : 0);
                if (t > total - 0.8f) fade.color = new Color(0, 0, 0, (t - (total - 0.8f)) / 0.8f);
                t += Time.deltaTime;
                yield return null;
            }
            if (skip) Game.I.screens.TravelProgress(1f, 3);
            fade.color = Color.black;
            yield return null;
        }

        public IEnumerator FadeIn()
        {
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 1.8f) { fade.color = new Color(0, 0, 0, a); yield return null; }
            fade.color = new Color(0, 0, 0, 0);
        }
    }
}
