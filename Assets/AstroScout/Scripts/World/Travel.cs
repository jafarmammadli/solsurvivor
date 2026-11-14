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

    // Rocket trip from Earth to the chosen world: countdown on the pad, ignition, liftoff with boosters,
    // then a cruise with three real-number facts.
    public class Travel
    {
        Transform root, rocket, flame, flameCore, flameGlow, earth, target, streaks, armPivot;
        readonly Transform[] boosters = new Transform[2], boosterFlames = new Transform[2];
        readonly Vector3[] boosterHome = new Vector3[2], boosterVel = new Vector3[2], boosterSpin = new Vector3[2];
        Material targetMat; Image fade; Light engineLight; Puffs smoke;
        bool skip;
        readonly Billboards bb = new Billboards();
        static readonly Vector3 Origin = new Vector3(0, 20000f, 0);
        Light point;

        // timeline (seconds)
        const float Ignite = 1.1f, Liftoff = 1.8f, Separate = 3.4f, AscentEnd = 4.4f, Total = 10f;

        public void Build()
        {
            root = Gfx.Obj("Travel", null, Origin).transform;
            var stars = Gfx.Unlit(Color.white, Blend.Add, Gfx.SoftDot(), 0, true, -50);
            Gfx.MeshObj("Stars", MeshKit.Stars(2000, 2500f, 7, 3f), stars, root, Vector3.zero, Vector3.one, false, false);
            Gfx.MeshObj("Stars2", MeshKit.Stars(1200, 2500f, 8, 3f), stars, root, Vector3.zero, Vector3.one, false, false).transform.localRotation = Quaternion.Euler(180, 0, 0);
            var sphere = MeshKit.Sphere(48, 64);
            earth = Gfx.MeshObj("Earth", sphere, Gfx.LitTex(PlanetTex.Get("earth", 512), Color.white, 0.3f), root, new Vector3(0, -62f, 0), Vector3.one * 120f, false, false).transform;
            earth.localRotation = Quaternion.Euler(75f, 0f, 20f);   // land and ocean under the pad, not the polar ice cap
            targetMat = Gfx.LitTex(PlanetTex.Get("moon", 256), Color.white, 0.2f);
            target = Gfx.MeshObj("Target", sphere, targetMat, root, new Vector3(0, 0, 900f), Vector3.one * 40f, false, false).transform;

            Mats.Init();
            BuildPad();
            BuildRocket();

            smoke = new Puffs(root, bb, 180, Gfx.Unlit(Color.white, Blend.Alpha, Gfx.SoftDot(), 0, false, 8));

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

        // Launch pad on top of the Earth sphere: concrete base, flame trench, service tower with a swing arm.
        void BuildPad()
        {
            var pad = Gfx.Obj("Pad", root, Vector3.zero).transform;
            Gfx.MeshObj("Base", MeshKit.Cylinder(3.4f, 2.8f, 2.6f, 32, false, true), Mats.Gray, pad, new Vector3(0, -2.7f, 0), Vector3.one);   // top at -0.1: the nozzle sits on it
            Gfx.MeshObj("Trench", MeshKit.Cylinder(0.9f, 0.9f, 0.05f, 20, false, true), Mats.Dark, pad, new Vector3(0, -0.09f, 0), Vector3.one, false);
            var tower = Gfx.Obj("Tower", pad, new Vector3(2.1f, -0.1f, 0)).transform;
            for (int k = 0; k < 4; k++)   // four corner legs and cross bars: reads as a lattice
            {
                float x = k % 2 == 0 ? -0.22f : 0.22f, z = k < 2 ? -0.22f : 0.22f;
                Gfx.Prim(PrimitiveType.Cube, Mats.Dark, tower, new Vector3(x, 2.6f, z), new Vector3(0.08f, 5.2f, 0.08f));
            }
            for (int k = 0; k < 7; k++) Gfx.Prim(PrimitiveType.Cube, Mats.Gray, tower, new Vector3(0, 0.4f + k * 0.72f, 0), new Vector3(0.52f, 0.06f, 0.52f));
            Gfx.Prim(PrimitiveType.Sphere, Mats.GlowRed, tower, new Vector3(0, 5.35f, 0), Vector3.one * 0.16f, false);
            armPivot = Gfx.Obj("Arm pivot", tower, new Vector3(-0.22f, 2.75f, 0)).transform;
            Gfx.Prim(PrimitiveType.Cube, Mats.Gray, armPivot, new Vector3(-0.55f, 0, 0), new Vector3(1.1f, 0.12f, 0.3f));
        }

        void BuildRocket()
        {
            rocket = Gfx.Obj("Rocket", root, Vector3.zero).transform;
            Gfx.Prim(PrimitiveType.Capsule, Mats.White, rocket, new Vector3(0, 1.6f, 0), new Vector3(0.9f, 1.4f, 0.9f));
            Gfx.MeshObj("Nose", MeshKit.Cylinder(0.45f, 0.02f, 1.1f, 20, false, false), Gfx.Lit(Gfx.Hex("#ff6b9a"), 0.4f), rocket, new Vector3(0, 2.75f, 0), Vector3.one);
            Gfx.Prim(PrimitiveType.Sphere, Mats.GlowCyan, rocket, new Vector3(0, 2.1f, 0.42f), new Vector3(0.32f, 0.32f, 0.1f), false);
            Gfx.MeshObj("Nozzle", MeshKit.Cylinder(0.2f, 0.32f, 0.3f, 16, false, false), Mats.Dark, rocket, new Vector3(0, 0.2f, 0), new Vector3(1, -1, 1));   // flipped: hangs under the body
            var finMat = Gfx.Lit(Gfx.Hex("#4cc9f0"), 0.4f);
            for (int i = 0; i < 2; i++)   // front and back: the boosters take the sides
            {
                var fin = Gfx.Prim(PrimitiveType.Cube, finMat, rocket, Quaternion.Euler(0, i * 180f, 0) * new Vector3(0, 0.6f, 0.55f), new Vector3(0.08f, 0.8f, 0.5f));
                fin.transform.localRotation = Quaternion.Euler(0, i * 180f, 0);
            }
            // two side boosters: they fall away after the first stage
            var noseMat = Gfx.Lit(Gfx.Hex("#ff6b9a"), 0.4f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var b = Gfx.Obj("Booster", rocket, new Vector3(side * 0.66f, 1.05f, 0)).transform;
                Gfx.Prim(PrimitiveType.Capsule, Mats.White, b, Vector3.zero, new Vector3(0.36f, 0.8f, 0.36f));
                Gfx.MeshObj("Nose", MeshKit.Cylinder(0.18f, 0.01f, 0.45f, 14, false, false), noseMat, b, new Vector3(0, 0.62f, 0), Vector3.one);
                var bf = Gfx.MeshObj("Flame", MeshKit.Cone(0.16f, 0.9f, 12), Mats.GlowOrange, b, new Vector3(0, -0.75f, 0), Vector3.one, false, false).transform;
                bf.localRotation = Quaternion.Euler(180, 0, 0);
                boosters[i] = b; boosterFlames[i] = bf; boosterHome[i] = b.localPosition;
            }
            // flame: orange outer cone, white-hot core, soft glow, and a flickering light on the rocket and pad
            flame = Gfx.MeshObj("Flame", MeshKit.Cone(0.35f, 1.6f, 16), Mats.GlowOrange, rocket, new Vector3(0, -0.1f, 0), Vector3.one, false, false).transform;
            flame.localRotation = Quaternion.Euler(180, 0, 0);
            flameCore = Gfx.MeshObj("Flame core", MeshKit.Cone(0.2f, 1f, 14), Gfx.Unlit(new Color(1f, 0.95f, 0.75f), Blend.Add, null, 0, false, 11), rocket, new Vector3(0, -0.1f, 0), Vector3.one, false, false).transform;
            flameCore.localRotation = Quaternion.Euler(180, 0, 0);
            flameGlow = Gfx.MeshObj("Flame glow", MeshKit.Quad(), Gfx.Unlit(new Color(1f, 0.6f, 0.2f, 0.8f), Blend.Add, Gfx.SoftDot(), 0, false, 10), rocket, new Vector3(0, -0.9f, 0), Vector3.one * 2.2f, false, false).transform;
            bb.items.Add(flameGlow);
            engineLight = Gfx.Obj("Engine light", rocket, new Vector3(0, -1.2f, 0)).AddComponent<Light>();
            engineLight.type = LightType.Point; engineLight.color = new Color(1f, 0.62f, 0.3f); engineLight.range = 14f; engineLight.intensity = 0f; engineLight.shadows = LightShadows.None;
        }

        public void Show(bool on)
        {
            root.gameObject.SetActive(on);
            point.enabled = on;
        }

        public void ClearFade() { fade.color = new Color(0, 0, 0, 0); }

        public void Skip() { skip = true; }

        public void Tick(float dt, Camera cam) { bb.Face(cam); }

        void ResetRocket()
        {
            rocket.localPosition = Vector3.zero; rocket.localRotation = Quaternion.identity;
            for (int i = 0; i < 2; i++)
            {
                boosters[i].SetParent(rocket, false);
                boosters[i].localPosition = boosterHome[i]; boosters[i].localRotation = Quaternion.identity;
                boosters[i].gameObject.SetActive(true); boosterFlames[i].gameObject.SetActive(true);
            }
            armPivot.localRotation = Quaternion.identity;
            smoke.Clear();
            SetThrust(0f, 0f);
        }

        // k: 0 (off) .. 1 (full thrust); stretch makes the flame longer as the rocket speeds up
        void SetThrust(float k, float t, float stretch = 1f)
        {
            float n = Mathf.PerlinNoise(t * 18f, 0.3f), n2 = Mathf.PerlinNoise(0.7f, t * 23f);
            bool on = k > 0.001f;
            flame.gameObject.SetActive(on); flameCore.gameObject.SetActive(on); flameGlow.gameObject.SetActive(on);
            flame.localScale = new Vector3(k * (0.95f + n * 0.15f), k * stretch * (0.9f + n * 0.45f), k * (0.95f + n * 0.15f));
            flameCore.localScale = new Vector3(k, k * stretch * (0.8f + n2 * 0.4f), k);
            flameGlow.localScale = Vector3.one * (2.2f + n2 * 0.6f) * k;
            engineLight.intensity = k * (5f + n * 3f);
            for (int i = 0; i < 2; i++)
                if (boosterFlames[i].gameObject.activeSelf) boosterFlames[i].localScale = new Vector3(k, k * stretch * (0.85f + n2 * 0.4f), k);
        }

        public IEnumerator Play(string worldId, Camera cam, Light sun)
        {
            skip = false;
            SpaceEnv.Apply(cam, sun);
            point.enabled = true;
            Gfx.SetBase(targetMat, Color.white);
            targetMat.SetTexture("_BaseMap", PlanetTex.Get(worldId, 256));
            float tSize = Data.Get(worldId).travelSize;
            ResetRocket();
            target.localPosition = new Vector3(0, 30f, 960f); target.localScale = Vector3.one * tSize;
            streaks.gameObject.SetActive(false);
            fade.transform.SetAsLastSibling();
            var screens = Game.I.screens;
            float t = 0f, smokeAcc = 0f; int countShown = -1; bool launched = false, separated = false;
            Vector3 lastPos = rocket.position, rocketVel = Vector3.zero;
            Vector3 ascentCamEnd = Origin + new Vector3(9f, 23f, -10f);
            while (t < Total && !skip)
            {
                float dt = Time.deltaTime;
                // ---- countdown on the pad: 3, 2, 1, Liftoff!
                int count = t < 0.6f ? 3 : t < 1.2f ? 2 : t < Liftoff ? 1 : 0;
                if (count != countShown && t < Liftoff + 0.8f)
                {
                    countShown = count;
                    screens.TravelCountdown(count > 0 ? count.ToString() : Loc.T("liftoff"));
                    if (count > 0) Sfx.Beep();
                }
                if (t >= Liftoff + 0.8f && countShown != -2) { countShown = -2; screens.TravelCountdown(null); }
                if (!launched && t >= Ignite) { launched = true; Sfx.Launch(); }

                float thrust = t < Ignite ? 0f : Mathf.Clamp01((t - Ignite) / 0.5f);
                float shake = 0f;
                if (t < AscentEnd)
                {
                    // ---- pad and ascent: slow, heavy start that keeps speeding up, then a gentle pitch-over
                    float a = Mathf.Clamp01((t - Liftoff) / (AscentEnd - Liftoff));
                    float e = a * a * a;
                    rocket.localPosition = new Vector3(Mathf.Sin(t * 9f) * 0.03f * thrust * (1f - a), e * 30f, e * e * 10f);
                    rocket.localRotation = Quaternion.Euler(90f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, a)), 0, 0);
                    // the swing arm pulls back as the engines light
                    armPivot.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0f, 75f, Mathf.InverseLerp(Ignite - 0.3f, Liftoff, t)), 0);
                    Vector3 camPos = Origin + new Vector3(9f, 3f + e * 20f, -14f + e * 4f);
                    shake = thrust * (t < Liftoff ? 0.16f : 0.16f * (1f - a));
                    cam.transform.position = camPos;
                    cam.transform.LookAt(rocket.position + Vector3.up * (1.5f + e * 2f));
                    SetThrust(thrust, t, 1f + a * 0.8f);

                    // smoke: rolling out across the pad before and just after liftoff, then a trail behind the rocket
                    smokeAcc += dt * (t < Liftoff + 0.9f ? 48f : 36f) * thrust;
                    while (smokeAcc >= 1f)
                    {
                        smokeAcc -= 1f;
                        Vector3 nozzle = rocket.position - rocket.up * 0.8f;
                        if (t < Liftoff + 0.9f)
                        {
                            float ang = Random.value * Mathf.PI * 2f, sp = Random.Range(5f, 12f);
                            smoke.Spawn(Origin + new Vector3(0, 0.1f, 0), new Vector3(Mathf.Cos(ang) * sp, Random.Range(0.3f, 2.2f), Mathf.Sin(ang) * sp),
                                Random.Range(2.2f, 3.2f), 1f, Random.Range(3.5f, 6.5f), new Color(0.9f, 0.9f, 0.93f, 0.75f), 0.9f);
                        }
                        if (t >= Liftoff)
                            smoke.Spawn(nozzle + Random.insideUnitSphere * 0.3f, -rocket.up * Random.Range(1f, 3f) + Random.insideUnitSphere * 0.8f,
                                Random.Range(1.6f, 2.6f), 0.8f, Random.Range(3.5f, 6f), new Color(0.92f, 0.9f, 0.88f, 0.65f), 0.6f);
                    }
                }
                else
                {
                    // ---- cruise toward the target world (camera blends in from the ascent view)
                    float a = Mathf.Clamp01((t - AscentEnd) / (Total - AscentEnd));
                    streaks.gameObject.SetActive(true);
                    Vector3 rp = new Vector3(0, 30f, 10f + a * 760f);
                    rocket.localPosition = rp; rocket.localRotation = Quaternion.Euler(90f, 0, Mathf.Sin(t * 2f) * 6f);
                    target.localScale = Vector3.one * tSize * (1f + a * 0.5f);
                    streaks.localPosition = rp;
                    foreach (Transform s in streaks)
                    {
                        var lp = s.localPosition; lp.z -= dt * 260f; if (lp.z < -40f) lp.z += 320f; s.localPosition = lp;
                    }
                    float blend = Mathf.SmoothStep(0f, 1f, (t - AscentEnd) / 0.9f);
                    Vector3 cruiseCam = rocket.position + new Vector3(4f - a * 2f, 2.2f, -10f);
                    cam.transform.position = Vector3.Lerp(ascentCamEnd, cruiseCam, blend);
                    cam.transform.LookAt(Vector3.Lerp(rocket.position, rocket.position + Vector3.forward * 8f, blend));
                    SetThrust(1f, t, 1.6f);
                }

                // ---- boosters: drop away with a puff, tumble and fall behind
                rocketVel = (rocket.position - lastPos) / Mathf.Max(dt, 1e-4f); lastPos = rocket.position;
                if (!separated && t >= Separate)
                {
                    separated = true; Sfx.Whoosh();
                    for (int i = 0; i < 2; i++)
                    {
                        var b = boosters[i];
                        b.SetParent(root, true);
                        boosterVel[i] = rocketVel * 0.55f + rocket.right * (i == 0 ? -4f : 4f);
                        boosterSpin[i] = new Vector3(Random.Range(-80f, 80f), 0, i == 0 ? 120f : -120f);
                        boosterFlames[i].gameObject.SetActive(false);
                        for (int k = 0; k < 8; k++)
                            smoke.Spawn(b.position + Random.insideUnitSphere * 0.4f, Random.insideUnitSphere * 2f, 1.4f, 0.6f, 2.6f, new Color(0.95f, 0.95f, 0.95f, 0.7f), 1.5f);
                    }
                }
                if (separated)
                    for (int i = 0; i < 2; i++)
                    {
                        if (!boosters[i].gameObject.activeSelf) continue;
                        boosterVel[i] += Vector3.down * 9f * dt;
                        boosters[i].position += boosterVel[i] * dt;
                        boosters[i].Rotate(boosterSpin[i] * dt, UnityEngine.Space.Self);
                        if (t > Separate + 3f) boosters[i].gameObject.SetActive(false);
                    }

                smoke.Tick(dt);
                if (shake > 0f) cam.transform.position += Random.insideUnitSphere * shake;
                screens.TravelProgress(t / Total, t > 7.6f ? 3 : t > 6.2f ? 2 : t > 4.8f ? 1 : 0);
                if (t > Total - 0.8f) fade.color = new Color(0, 0, 0, (t - (Total - 0.8f)) / 0.8f);
                t += dt;
                yield return null;
            }
            screens.TravelCountdown(null);
            if (skip) screens.TravelProgress(1f, 3);
            fade.color = Color.black;
            SetThrust(0f, 0f);
            yield return null;
        }

        public IEnumerator FadeIn()
        {
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 1.8f) { fade.color = new Color(0, 0, 0, a); yield return null; }
            fade.color = new Color(0, 0, 0, 0);
        }
    }
}
