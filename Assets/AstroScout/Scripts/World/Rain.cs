using UnityEngine;

namespace AstroScout
{
    // Titan rain: a slow methane shower under a drifting cloud. Real numbers: drops up to ~1 cm fall at only
    // ~1.6 m/s (thick air, weak gravity). The shower builds up and dies down, drops sway as they fall,
    // land with expanding ripples, and dark glossy methane puddles spread while it rains and dry up after.
    public class RainCloud
    {
        public Transform root; public bool raining;
        public System.Func<Vector3, bool> avoid;   // no puddles here (the base pad and dome)
        const float FallSpeed = 1.6f, Radius = 18f, Top = 18f, RampUp = 3.5f, RampDown = 5f, Drift = 1.2f;
        const int DropCount = 420, RippleCount = 90, PuddleCount = 7, ShaftCount = 7;

        readonly Rand rnd;
        Transform cloud; Material[] cloudMats; Color[] cloudCols; Transform[] puffs; Vector3[] puffHome; float[] puffPhase;
        Transform[] drops; float[] dropSpeed, dropPhase;
        Transform[] shafts; Material shaftMat;
        Transform[] ripples; Renderer[] rippleR; float[] rippleAge;
        Transform[] puddles; float[] puddleSize; bool puddlesPlaced;
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        float k, wet;        // k: shower strength 0..1, wet: puddle growth 0..1
        int nextRipple;

        static readonly Color RippleCol = new Color(1f, 0.86f, 0.62f, 0.55f);

        public RainCloud(Transform parent, Billboards bb, int seed)
        {
            rnd = new Rand(seed);
            root = Gfx.Obj("Rain", parent, Vector3.zero).transform;
            var q = MeshKit.Quad();

            // cloud: three layers, dark underside to pale top, puffs bob and the whole cloud slowly turns
            cloud = Gfx.Obj("Cloud", root, Vector3.up * (Top + 3f)).transform;
            // close to the haze colour: a few separate dark puffs read as dirt on the lens, not as a cloud
            cloudCols = new[] { new Color(0.42f, 0.27f, 0.13f, 0.55f), new Color(0.55f, 0.37f, 0.2f, 0.45f), new Color(0.72f, 0.52f, 0.32f, 0.38f) };
            cloudMats = new Material[3];
            for (int l = 0; l < 3; l++) cloudMats[l] = Gfx.Unlit(cloudCols[l], Blend.Alpha, Gfx.SoftDot(), 0, false, 15 + l);   // no fog: it would melt into the haze
            // many overlapping puffs: one soft mass, no gaps between blobs
            puffs = new Transform[64]; puffHome = new Vector3[puffs.Length]; puffPhase = new float[puffs.Length];
            for (int i = 0; i < puffs.Length; i++)
            {
                int layer = i % 3;
                var p = rnd.InCircle(Radius * (layer == 0 ? 0.95f : 0.75f));
                puffHome[i] = new Vector3(p.x, -2f + layer * 2.2f + rnd.R(-0.8f, 0.8f), p.y);
                puffPhase[i] = rnd.R(0f, 6.28f);
                puffs[i] = Gfx.MeshObj("Cloud puff", q, cloudMats[layer], cloud, puffHome[i], Vector3.one * rnd.R(10f, 16f), false, false).transform;
                bb.items.Add(puffs[i]);
            }

            // rain shafts: faint tall streaks that give the shower volume from far away
            var shaftTex = Gfx.Tex(32, 128, (x, y) =>
            {
                float u = (x + 0.5f) / 32f, v = (y + 0.5f) / 128f;
                float side = Mathf.Sin(u * Mathf.PI), streak = 0.65f + 0.35f * Mathf.Sin(u * 37f + Mathf.Sin(u * 11f) * 2f);
                return new Color(1, 1, 1, side * side * streak * Mathf.SmoothStep(0f, 0.25f, v) * Mathf.SmoothStep(1f, 0.7f, v));
            }, true);
            shaftMat = Gfx.Unlit(new Color(0.45f, 0.3f, 0.15f, 0f), Blend.Alpha, shaftTex, 0, false, 14);
            shafts = new Transform[ShaftCount];
            for (int i = 0; i < ShaftCount; i++)
            {
                var p = rnd.InCircle(Radius * 0.6f);
                shafts[i] = Gfx.MeshObj("Rain shaft", q, shaftMat, root, new Vector3(p.x, Top * 0.5f, p.y), new Vector3(rnd.R(7f, 11f), Top, 1f), false, false).transform;
            }

            // drops: elongated, a mix of two tints, each with its own speed (1.3-1.9 m/s) and sway
            // against Titan's bright orange haze, darker amber streaks read best; a few pale ones catch the light
            var dmA = Gfx.Unlit(new Color(0.42f, 0.25f, 0.1f, 0.85f), Blend.Alpha, Gfx.SoftDot(), 0, false, 16);
            var dmB = Gfx.Unlit(new Color(1f, 0.9f, 0.7f, 0.8f), Blend.Alpha, Gfx.SoftDot(), 0, false, 16);
            drops = new Transform[DropCount]; dropSpeed = new float[DropCount]; dropPhase = new float[DropCount];
            for (int i = 0; i < DropCount; i++)
            {
                var p = rnd.InCircle(Radius);
                float s = rnd.R(0.75f, 1.3f);
                drops[i] = Gfx.MeshObj("Drop", q, i % 3 == 0 ? dmB : dmA, root, new Vector3(p.x, rnd.R(0f, Top), p.y), new Vector3(0.14f * s, 0.6f * s, 1f), false, false).transform;
                dropSpeed[i] = FallSpeed * rnd.R(0.82f, 1.18f); dropPhase[i] = rnd.R(0f, 6.28f);
                bb.items.Add(drops[i]);
            }

            // ripples: flat rings that spread where a drop lands
            var ringTex = Gfx.Tex(64, 64, (x, y) =>
            {
                float dx = (x + 0.5f) / 32f - 1f, dy = (y + 0.5f) / 32f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Exp(-Mathf.Pow((d - 0.82f) / 0.09f, 2f)) + 0.35f * Mathf.Exp(-Mathf.Pow((d - 0.55f) / 0.07f, 2f));
                return new Color(1, 1, 1, Mathf.Clamp01(a));
            }, true);
            var rm = Gfx.Unlit(RippleCol, Blend.Alpha, ringTex, 1, false, 17, UnityEngine.Rendering.CullMode.Off);
            ripples = new Transform[RippleCount]; rippleR = new Renderer[RippleCount]; rippleAge = new float[RippleCount];
            for (int i = 0; i < RippleCount; i++)
            {
                var go = Gfx.MeshObj("Ripple", q, rm, parent, Vector3.zero, Vector3.one, false, false);   // on the ground, not on the drifting cloud
                go.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                ripples[i] = go.transform; rippleR[i] = go.GetComponent<Renderer>(); rippleAge[i] = 99f;
                go.SetActive(false);
            }

            // puddles: dark, mirror-like liquid methane (reflects the orange sky)
            var pm = Gfx.Lit(new Color(0.07f, 0.045f, 0.02f), 0.82f);   // dark liquid with a soft sheen of the orange sky
            puddles = new Transform[PuddleCount]; puddleSize = new float[PuddleCount];
            var disc = MeshKit.Disc(1f, 28);
            for (int i = 0; i < PuddleCount; i++)
            {
                puddles[i] = Gfx.MeshObj("Methane puddle", disc, pm, parent, Vector3.zero, Vector3.zero, false, true).transform;   // stays put while the cloud drifts
                puddleSize[i] = rnd.R(1.2f, 2.6f);
                puddles[i].gameObject.SetActive(false);
            }

            SetRain(false);
            k = 0f; ApplyStrength();
        }

        // Starts or stops the shower; it fades in/out over a few seconds.
        public void SetRain(bool on)
        {
            if (on && !raining && k < 0.01f && wet < 0.01f) puddlesPlaced = false;   // a new shower somewhere else: new puddles
            raining = on;
        }

        public void Tick(float dt, Land land)
        {
            float target = raining ? 1f : 0f;
            k = Mathf.MoveTowards(k, target, dt / (raining ? RampUp : RampDown));
            wet = Mathf.MoveTowards(wet, raining ? 1f : 0f, dt / (raining ? 12f : 25f));
            Sfx.Rain(k);
            if (k <= 0f && wet <= 0f)
            {
                if (cloud.gameObject.activeSelf) ApplyStrength();
                TickRipples(dt);
                return;
            }
            if (!puddlesPlaced) PlacePuddles(land);
            ApplyStrength();

            float t = Time.time;
            // the shower drifts slowly after the camera (the astronaut), riding over the ground
            var cam = Camera.main;
            if (cam != null && raining)
            {
                Vector3 to = cam.transform.position - root.position; to.y = 0f;
                if (to.magnitude > 7f) root.position += to.normalized * Drift * dt;
            }
            var rp = root.position; rp.y = Mathf.Lerp(rp.y, land.Height(rp.x, rp.z), dt * 2f); root.position = rp;
            Vector3 c = root.position;
            // cloud drift
            cloud.localRotation = Quaternion.Euler(0, t * 2.5f, 0);
            for (int i = 0; i < puffs.Length; i++)
                puffs[i].localPosition = puffHome[i] + new Vector3(Mathf.Sin(t * 0.3f + puffPhase[i]) * 0.8f, Mathf.Sin(t * 0.5f + puffPhase[i]) * 0.5f, 0);

            // drops: only the first k * N fall, so the shower thickens and thins out
            int active = Mathf.RoundToInt(DropCount * k);
            for (int i = 0; i < DropCount; i++)
            {
                bool on = i < active;
                if (drops[i].gameObject.activeSelf != on) drops[i].gameObject.SetActive(on);
                if (!on) continue;
                var lp = drops[i].localPosition;
                lp.y -= dropSpeed[i] * dt;
                lp.x += Mathf.Sin(t * 1.3f + dropPhase[i]) * 0.25f * dt;   // gentle sway in the thick air
                float g = land.Height(c.x + lp.x, c.z + lp.z) - c.y;
                if (lp.y < g)
                {
                    Ripple(new Vector3(c.x + lp.x, c.y + g + 0.04f, c.z + lp.z));
                    var p = rnd.InCircle(Radius); lp = new Vector3(p.x, Top + rnd.R(0f, 2f), p.y);
                }
                drops[i].localPosition = lp;
            }

            // shafts turn around the vertical axis to face the camera
            if (cam != null)
                for (int i = 0; i < shafts.Length; i++)
                {
                    Vector3 d = shafts[i].position - cam.transform.position; d.y = 0f;
                    if (d.sqrMagnitude > 0.01f) shafts[i].rotation = Quaternion.LookRotation(d);
                }

            TickRipples(dt);
        }

        void ApplyStrength()
        {
            bool vis = k > 0.001f;
            if (cloud.gameObject.activeSelf != vis) cloud.gameObject.SetActive(vis);
            for (int l = 0; l < 3; l++) { var col = cloudCols[l]; col.a *= Mathf.SmoothStep(0f, 1f, k); Gfx.SetBase(cloudMats[l], col); }
            cloud.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, Mathf.SmoothStep(0f, 1f, k));
            Gfx.SetBase(shaftMat, new Color(0.45f, 0.3f, 0.15f, 0.22f * k));
            for (int i = 0; i < shafts.Length; i++) if (shafts[i].gameObject.activeSelf != vis) shafts[i].gameObject.SetActive(vis);
            if (!vis) foreach (var d in drops) if (d.gameObject.activeSelf) d.gameObject.SetActive(false);
            float w = Mathf.SmoothStep(0f, 1f, wet);
            for (int i = 0; i < puddles.Length; i++)
            {
                bool pv = puddlesPlaced && w > 0.01f;
                if (puddles[i].gameObject.activeSelf != pv) puddles[i].gameObject.SetActive(pv);
                if (pv) puddles[i].localScale = new Vector3(puddleSize[i] * w, 1f, puddleSize[i] * w * 0.8f);
            }
        }

        // Puddles go in the flattest spots under the cloud, so the flat discs don't cut into slopes.
        void PlacePuddles(Land land)
        {
            puddlesPlaced = true;
            Vector3 c = root.position;
            for (int i = 0; i < puddles.Length; i++)
            {
                puddleSize[i] = rnd.R(1.2f, 2.6f);   // new sizes for every shower
                Vector2 best = Vector2.zero; float bestSlope = float.MaxValue;
                for (int tries = 0; tries < 14; tries++)
                {
                    var p = rnd.InCircle(Radius * 0.75f);
                    if (avoid != null && avoid(new Vector3(c.x + p.x, c.y, c.z + p.y))) continue;
                    float h0 = land.Height(c.x + p.x, c.z + p.y), sl = 0f;
                    for (int s = 0; s < 4; s++)
                    {
                        float a = s * Mathf.PI * 0.5f;
                        sl = Mathf.Max(sl, Mathf.Abs(land.Height(c.x + p.x + Mathf.Cos(a) * puddleSize[i], c.z + p.y + Mathf.Sin(a) * puddleSize[i]) - h0));
                    }
                    if (sl < bestSlope) { bestSlope = sl; best = p; }
                }
                if (bestSlope == float.MaxValue) { puddleSize[i] = 0f; continue; }   // nowhere free: skip this one
                float y = land.Height(c.x + best.x, c.z + best.y);
                puddles[i].position = new Vector3(c.x + best.x, y + 0.03f + bestSlope * 0.5f, c.z + best.y);
                puddles[i].rotation = Quaternion.Euler(0, rnd.R(0f, 360f), 0);
            }
        }

        void Ripple(Vector3 pos)
        {
            if (rnd.F() > 0.6f) return;   // not every drop: keeps the pool free for the near ones
            int i = nextRipple; nextRipple = (nextRipple + 1) % ripples.Length;
            ripples[i].position = pos; rippleAge[i] = 0f;
            ripples[i].gameObject.SetActive(true);
        }

        void TickRipples(float dt)
        {
            for (int i = 0; i < ripples.Length; i++)
            {
                if (!ripples[i].gameObject.activeSelf) continue;
                rippleAge[i] += dt;
                float a = rippleAge[i] / 0.9f;
                if (a >= 1f) { ripples[i].gameObject.SetActive(false); continue; }
                ripples[i].localScale = Vector3.one * Mathf.Lerp(0.08f, 0.85f, Mathf.Sqrt(a));
                var col = RippleCol; col.a *= (1f - a) * (1f - a);
                mpb.SetColor(BaseColor, col); rippleR[i].SetPropertyBlock(mpb);
            }
        }
    }
}
