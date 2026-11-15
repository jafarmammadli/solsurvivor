using UnityEngine;

namespace AstroScout
{
    // The kid astronaut: model built from shapes, procedural animation and movement physics.
    public class Astronaut : MonoBehaviour
    {
        public static readonly Color[] SuitColors =
        {
            Gfx.Hex("#ff8c42"), Gfx.Hex("#4cc9f0"), Gfx.Hex("#ff6b9a"), Gfx.Hex("#5ddc8a"), Gfx.Hex("#a78bfa"), Gfx.Hex("#ffd166")
        };

        Transform body, legL, legR, kneeL, kneeR, armL, armR, elbowL, elbowR, head, pack, wingL, wingR, flameL, flameR, torso;
        Light lamp;
        Material accentMat, chestMat;
        public Transform Head { get { return head; } }

        // physics state
        public Vector3 vel;
        public bool grounded = true, jetting, gliding, frozen;
        public float yaw, airTime, glideTime, gravity = 1.62f;
        public bool vest, lampOn, canJet = true, titanWings, dusty;
        float walkPhase, lastStepPhase, flapCooldown, landSquash;
        float hSpeed, gaitAmp, runBlend, airBlend;   // animation blend weights (smoothed, so poses never snap)
        public float speed01;
        public float speedMul = 1f, glideSink = -1f;   // suit mods (Mission): Vault Armor slows you, Dragonfly glide sinks slower
        public int flaps;

        public System.Action OnJump;
        public System.Action<float> OnLand;
        public System.Action<Vector3> OnStep;

        const float JetCeiling = 25f;   // jetpack stops pushing this high above the ground (no endless climb)
        const float WalkSpeed = 3.0f, RunSpeed = 7.0f, JumpSpeed = 3.2f;
        // speed01 (O2 drain, camera follow) is measured against the old run speed, so the
        // balance pass stays valid: walking costs the same, running is simply faster.
        const float DrainRefSpeed = 5.2f;

        public void Build(int suit)
        {
            Mats.Init();
            accentMat = Gfx.Lit(SuitColors[Mathf.Clamp(suit, 0, SuitColors.Length - 1)], 0.35f);
            var white = Gfx.Lit(Gfx.Hex("#f4f6fa"), 0.3f);
            var grey = Gfx.Lit(Gfx.Hex("#9aa3b0"), 0.35f);
            chestMat = Gfx.Emissive(Gfx.Hex("#5ddc8a"), Gfx.Hex("#5ddc8a"), 2f);

            body = Gfx.Obj("Body", transform, Vector3.zero).transform;

            // legs: thigh pivots at the hip, shin pivots at the knee (so steps read as steps, not hops)
            legL = Leg("Leg L", -0.12f, white, grey, out kneeL);
            legR = Leg("Leg R", 0.12f, white, grey, out kneeR);

            torso = Gfx.Obj("Torso", body, new Vector3(0, 0.95f, 0)).transform;
            Gfx.Prim(PrimitiveType.Capsule, white, torso, Vector3.zero, new Vector3(0.5f, 0.33f, 0.38f));
            Gfx.Prim(PrimitiveType.Cylinder, accentMat, torso, new Vector3(0, -0.12f, 0), new Vector3(0.51f, 0.035f, 0.39f));
            Gfx.Prim(PrimitiveType.Cube, grey, torso, new Vector3(0, 0.07f, 0.18f), new Vector3(0.24f, 0.15f, 0.05f));
            Gfx.Prim(PrimitiveType.Sphere, chestMat, torso, new Vector3(-0.06f, 0.08f, 0.21f), Vector3.one * 0.05f, false);
            Gfx.Prim(PrimitiveType.Sphere, Mats.GlowCyan, torso, new Vector3(0.05f, 0.08f, 0.21f), Vector3.one * 0.04f, false);

            pack = Gfx.Obj("Backpack", torso, new Vector3(0, 0.05f, -0.27f)).transform;
            Gfx.Prim(PrimitiveType.Cube, white, pack, Vector3.zero, new Vector3(0.44f, 0.52f, 0.22f));
            Gfx.Prim(PrimitiveType.Cube, accentMat, pack, new Vector3(0, 0.12f, -0.112f), new Vector3(0.3f, 0.07f, 0.01f));
            Gfx.Prim(PrimitiveType.Cylinder, grey, pack, new Vector3(-0.12f, -0.3f, 0), new Vector3(0.11f, 0.06f, 0.11f));
            Gfx.Prim(PrimitiveType.Cylinder, grey, pack, new Vector3(0.12f, -0.3f, 0), new Vector3(0.11f, 0.06f, 0.11f));
            flameL = Gfx.MeshObj("Flame L", MeshKit.Cone(0.07f, 0.45f, 10), Mats.GlowOrange, pack, new Vector3(-0.12f, -0.34f, 0), Vector3.zero, false, false).transform;
            flameR = Gfx.MeshObj("Flame R", MeshKit.Cone(0.07f, 0.45f, 10), Mats.GlowOrange, pack, new Vector3(0.12f, -0.34f, 0), Vector3.zero, false, false).transform;
            flameL.localRotation = flameR.localRotation = Quaternion.Euler(180f, 0, 0);

            // wings (Titan glider)
            var wingMat = Gfx.Lit(Gfx.Hex("#fff0d6"), 0.3f);
            wingL = Gfx.Obj("Wing L", pack, new Vector3(-0.2f, 0.15f, 0)).transform;
            wingR = Gfx.Obj("Wing R", pack, new Vector3(0.2f, 0.15f, 0)).transform;
            Gfx.Prim(PrimitiveType.Cube, wingMat, wingL, new Vector3(-0.75f, 0, 0), new Vector3(1.5f, 0.06f, 0.72f), true);
            Gfx.Prim(PrimitiveType.Cube, accentMat, wingL, new Vector3(-1.45f, 0, 0), new Vector3(0.14f, 0.09f, 0.74f), true);
            Gfx.Prim(PrimitiveType.Cube, wingMat, wingR, new Vector3(0.75f, 0, 0), new Vector3(1.5f, 0.06f, 0.72f), true);
            Gfx.Prim(PrimitiveType.Cube, accentMat, wingR, new Vector3(1.45f, 0, 0), new Vector3(0.14f, 0.09f, 0.74f), true);
            wingL.localScale = wingR.localScale = new Vector3(0.001f, 1, 1);

            // arms: upper arm pivots at the shoulder, forearm at the elbow
            armL = Arm("Arm L", -0.3f, white, grey, out elbowL);
            armR = Arm("Arm R", 0.3f, white, grey, out elbowR);

            // helmet
            head = Gfx.Obj("Head", body, new Vector3(0, 1.3f, 0)).transform;
            Gfx.Prim(PrimitiveType.Sphere, white, head, new Vector3(0, 0.15f, 0), Vector3.one * 0.58f);
            var visorTex = Gfx.Tex(64, 64, (x, y) =>
            {
                float v = y / 63f, u = x / 63f;
                Color c = Color.Lerp(Gfx.Hex("#0b1730"), Gfx.Hex("#3aa0e0"), Mathf.Pow(v, 1.4f));
                float streak = Mathf.Exp(-Mathf.Pow((u * 1.2f - v * 0.6f - 0.25f) / 0.06f, 2f)) * 0.9f;
                return c + new Color(streak, streak, streak, 0);
            }, true, TextureWrapMode.Clamp);
            var visorMat = Gfx.Unlit(Color.white, Blend.Opaque, visorTex, 1);
            var visor = Gfx.Prim(PrimitiveType.Sphere, visorMat, head, new Vector3(0, 0.15f, 0.12f), new Vector3(0.47f, 0.37f, 0.4f), false);
            visor.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            Gfx.MeshObj("Collar", MeshKit.Torus(0.2f, 0.05f, 24, 8), grey, head, new Vector3(0, -0.06f, 0), Vector3.one);
            Gfx.Rod(new Vector3(0.2f, 0.3f, -0.05f), new Vector3(0.28f, 0.62f, -0.08f), 0.012f, Mats.Metal, head);
            Gfx.Prim(PrimitiveType.Sphere, accentMat, head, new Vector3(0.28f, 0.64f, -0.08f), Vector3.one * 0.07f, false);
            Gfx.Prim(PrimitiveType.Cylinder, grey, head, new Vector3(-0.29f, 0.18f, 0.02f), new Vector3(0.09f, 0.06f, 0.09f)).transform.localRotation = Quaternion.Euler(0, 0, 90f);
            var lampGo = Gfx.Obj("Lamp", head, new Vector3(-0.3f, 0.2f, 0.12f));
            lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Spot; lamp.range = 28f; lamp.spotAngle = 62f; lamp.intensity = 6f; lamp.color = Gfx.Hex("#fff3dd");
            lamp.shadows = LightShadows.None; lamp.enabled = false;
            lampGo.transform.localRotation = Quaternion.Euler(12f, 0, 0);
        }

        Transform Leg(string name, float x, Material suit, Material grey, out Transform knee)
        {
            var hip = Gfx.Obj(name, body, new Vector3(x, 0.66f, 0)).transform;
            Gfx.Prim(PrimitiveType.Capsule, suit, hip, new Vector3(0, -0.16f, 0), new Vector3(0.22f, 0.18f, 0.22f));
            knee = Gfx.Obj(name + " Knee", hip, new Vector3(0, -0.32f, 0)).transform;
            Gfx.Prim(PrimitiveType.Sphere, grey, knee, new Vector3(0, 0, 0.02f), Vector3.one * 0.2f, false);
            Gfx.Prim(PrimitiveType.Capsule, suit, knee, new Vector3(0, -0.14f, 0), new Vector3(0.2f, 0.15f, 0.2f));
            Gfx.Prim(PrimitiveType.Cylinder, accentMat, knee, new Vector3(0, -0.19f, 0), new Vector3(0.215f, 0.03f, 0.215f));
            Gfx.Prim(PrimitiveType.Sphere, grey, knee, new Vector3(0, -0.28f, 0.05f), new Vector3(0.24f, 0.17f, 0.34f));
            return hip;
        }

        Transform Arm(string name, float x, Material suit, Material grey, out Transform elbow)
        {
            var shoulder = Gfx.Obj(name, body, new Vector3(x, 1.18f, 0)).transform;
            Gfx.Prim(PrimitiveType.Sphere, suit, shoulder, new Vector3(0, -0.02f, 0), Vector3.one * 0.19f, false);
            Gfx.Prim(PrimitiveType.Capsule, suit, shoulder, new Vector3(0, -0.13f, 0), new Vector3(0.16f, 0.14f, 0.16f));
            elbow = Gfx.Obj(name + " Elbow", shoulder, new Vector3(0, -0.26f, 0)).transform;
            Gfx.Prim(PrimitiveType.Capsule, suit, elbow, new Vector3(0, -0.11f, 0), new Vector3(0.15f, 0.12f, 0.15f));
            Gfx.Prim(PrimitiveType.Cylinder, accentMat, elbow, new Vector3(0, -0.17f, 0), new Vector3(0.165f, 0.025f, 0.165f));
            Gfx.Prim(PrimitiveType.Sphere, accentMat, elbow, new Vector3(0, -0.26f, 0.01f), Vector3.one * 0.17f);
            return shoulder;
        }

        public void SetSuit(int suit)
        {
            if (accentMat != null) Gfx.SetBase(accentMat, SuitColors[Mathf.Clamp(suit, 0, SuitColors.Length - 1)]);
        }

        public void SetChest(Color c)
        {
            if (chestMat != null) { Gfx.SetBase(chestMat, c); Gfx.SetGlow(chestMat, c, 2f); }
        }

        public void SetLamp(bool on) { lampOn = on; if (lamp != null) lamp.enabled = on; }

        public void Place(Vector3 p, float yawDeg)
        {
            transform.position = p; yaw = yawDeg; vel = Vector3.zero; grounded = true; airTime = 0;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        // --------------------------------------------------------- movement
        public void Tick(float dt, Vector3 camFwd, WorldScene w, bool hasPower)
        {
            Vector3 pos = transform.position;
            Vector2 mv = frozen ? Vector2.zero : GameInput.Move;
            Vector3 fwd = new Vector3(camFwd.x, 0, camFwd.z).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 right = new Vector3(fwd.z, 0, -fwd.x);
            Vector3 wish = fwd * mv.y + right * mv.x;
            float mag = Mathf.Clamp01(wish.magnitude);
            if (mag > 0.001f) wish /= wish.magnitude;
            bool run = GameInput.Run && !frozen;
            float topSpeed = (run ? RunSpeed : WalkSpeed) * (vest ? 0.78f : 1f) * (dusty ? 0.6f : 1f) * speedMul * mag;
            if (gliding) topSpeed = Mathf.Max(topSpeed, 6.5f * Mathf.Max(0.35f, mag));

            Vector3 hv = new Vector3(vel.x, 0, vel.z);
            Vector3 target = wish * topSpeed;
            if (gliding && mag < 0.1f) target = transform.forward * 4.5f;
            float lowG = Mathf.Clamp01((gravity - 1.2f) / 3f);
            float accel = grounded ? Mathf.Lerp(7f, 13f, lowG) * (run ? 1.35f : 1f) : (gliding ? 4f : 2.6f);
            hv = Vector3.MoveTowards(hv, target, accel * dt);

            // jumping / jetpack / glide
            bool jumpDown = GameInput.JumpDown && !frozen, jumpHeld = GameInput.JumpHeld && !frozen;
            jetting = false; bool wasGliding = gliding; gliding = false;
            flapCooldown -= dt;
            if (grounded)
            {
                airTime = 0; flaps = 0;
                if (jumpDown)
                {
                    vel.y = JumpSpeed * (vest ? 0.85f : 1f);
                    grounded = false;
                    if (OnJump != null) OnJump();
                }
            }
            else
            {
                airTime += dt;
                if (titanWings)
                {
                    if (jumpDown && flapCooldown <= 0f && flaps < 4) { vel.y = Mathf.Min(vel.y + 2.4f, 4f); flaps++; flapCooldown = 0.35f; Sfx.Whoosh(); }
                    if (jumpHeld && airTime > 0.15f) { gliding = true; if (vel.y < glideSink) vel.y = Mathf.MoveTowards(vel.y, glideSink, 12f * dt); glideTime += dt; }
                }
                else if (canJet && jumpHeld && airTime > 0.22f && hasPower && transform.position.y < w.land.Height(transform.position.x, transform.position.z) + JetCeiling)
                {
                    jetting = true;
                    vel.y += (gravity + 4.5f) * dt;
                    if (vel.y > 4.5f) vel.y = 4.5f;
                }
            }
            vel.y -= gravity * dt;
            vel.x = hv.x; vel.z = hv.z;

            Vector3 np = pos + vel * dt;

            // terrain
            float g = w.land.Height(np.x, np.z);
            if (grounded)
            {
                // stick to the ground when walking downhill
                if (np.y - g < 0.45f && vel.y <= 0.01f) { np.y = g; vel.y = 0; }
                else grounded = false;
            }
            if (!grounded && np.y <= g && vel.y <= 0)
            {
                float impact = -vel.y;
                np.y = g; vel.y = 0; grounded = true;
                landSquash = Mathf.Clamp01(impact / 5f);
                if (OnLand != null) OnLand(impact);
            }
            if (np.y < g) np.y = g;

            // steep slopes push you down
            Vector3 n = w.land.Normal(np.x, np.z);
            if (grounded && n.y < 0.64f)
            {
                Vector3 down = new Vector3(n.x, 0, n.z).normalized;
                np += down * 2.5f * dt;
                float into = Vector3.Dot(new Vector3(vel.x, 0, vel.z), -down);
                if (into > 0) { vel.x += down.x * into; vel.z += down.z * into; }
            }

            w.Collide(ref np, 0.35f);
            transform.position = np;

            // facing
            Vector3 face = new Vector3(vel.x, 0, vel.z);
            if (face.sqrMagnitude > 0.05f && !frozen)
            {
                float targetYaw = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg;
                yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, 540f * dt);
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            hSpeed = frozen ? 0f : face.magnitude;
            speed01 = Mathf.Clamp01(hSpeed / DrainRefSpeed);

            Animate(dt, wasGliding);
        }

        // --------------------------------------------------------- animation
        void Animate(float dt, bool wasGliding)
        {
            float t = Time.time;
            bool lowG = gravity < 2.5f;
            bool moving = grounded && hSpeed > 0.25f;

            // Blend weights move smoothly, so idle <-> walk <-> run <-> air never snap.
            gaitAmp = Mathf.MoveTowards(gaitAmp, moving ? Mathf.Clamp01(hSpeed / WalkSpeed) : 0f, dt * 4f);
            runBlend = Mathf.MoveTowards(runBlend, Mathf.InverseLerp(WalkSpeed, RunSpeed, hSpeed), dt * 3f);
            airBlend = Mathf.MoveTowards(airBlend, grounded ? 0f : 1f, dt * (grounded ? 9f : 5f));

            // ---- ground pose: alternating legs on every world
            float gBob = 0f, gLegA = 0f, gLegB = 0f, gKneeA = 4f, gKneeB = 4f, gArmA = 0f, gArmB = 0f, gElbow = 12f, gArmOut = 8f, gLean = 0f;
            if (gaitAmp > 0.001f)
            {
                // Stride = metres per step. One walkPhase unit is one step, driven by real ground
                // speed, so the feet keep pace with the ground instead of sliding.
                // Low gravity: longer, floatier lope.
                float stride = lowG ? Mathf.Lerp(0.95f, 1.6f, runBlend) : Mathf.Lerp(0.75f, 1.2f, runBlend);
                walkPhase += dt * Mathf.Max(hSpeed, 0.6f) / stride;
                float s = Mathf.Sin(walkPhase * Mathf.PI), c = Mathf.Cos(walkPhase * Mathf.PI);

                float amp = Mathf.Lerp(lowG ? 30f : 28f, 48f, runBlend) * gaitAmp;
                gLegA = s * amp; gLegB = -gLegA;
                // the swinging (forward-moving) leg bends its knee; the planted leg stays straight
                float knee = Mathf.Lerp(lowG ? 38f : 30f, 75f, runBlend) * gaitAmp;
                gKneeA += Mathf.Max(0f, -c) * knee; gKneeB += Mathf.Max(0f, c) * knee;

                // arms counter-swing; bigger and bent when running
                float armAmp = Mathf.Lerp(0.7f, 1.25f, runBlend);
                gArmA = -gLegA * armAmp - 10f * runBlend; gArmB = -gLegB * armAmp - 10f * runBlend;
                gElbow = Mathf.Lerp(18f, 80f, runBlend);
                gArmOut = lowG ? 14f : 9f;

                // body is highest as the legs pass each other; low gravity lingers at the top
                float up = 1f - Mathf.Abs(s);
                float h = lowG ? Mathf.Lerp(0.035f, 0.07f, runBlend) : Mathf.Lerp(0.03f, 0.06f, runBlend); // kept small so steps never read as hops
                gBob = Mathf.Pow(up, lowG ? 0.6f : 1f) * h * gaitAmp;
                gLean = Mathf.Lerp(5f, 16f, runBlend) * gaitAmp;

                if (moving)
                {
                    float stepPhase = Mathf.Floor(walkPhase);
                    if (stepPhase != lastStepPhase)
                    {
                        lastStepPhase = stepPhase;
                        if (OnStep != null) OnStep(transform.position + transform.right * (((int)stepPhase % 2 == 0) ? -0.12f : 0.12f));
                    }
                }
            }
            // idle breathing fades in as the gait fades out
            float idle = 1f - gaitAmp;
            gBob += Mathf.Sin(t * 2f) * 0.008f * idle;
            gArmA += Mathf.Sin(t * 1.3f) * 3f * idle; gArmB += Mathf.Sin(t * 1.3f) * 3f * idle;

            // ---- air pose
            float aLegA = -28f, aLegB = 12f, aKneeA = 45f, aKneeB = 18f, aArmA = -40f, aArmB = -40f, aElbow = 25f, aArmOut = 30f, aLean = 0f;
            if (jetting) { aArmA = aArmB = -20f; aArmOut = 18f; aLegA = -8f; aLegB = 6f; aKneeA = 15f; aKneeB = 10f; aElbow = 15f; }
            if (gliding) { aArmA = aArmB = -85f; aArmOut = 85f; aLegA = 10f; aLegB = 10f; aKneeA = aKneeB = 8f; aElbow = 0f; aLean = 12f; }

            float k = airBlend;
            float bob = Mathf.Lerp(gBob, 0f, k), lean = Mathf.Lerp(gLean, aLean, k);
            float armOut = Mathf.Lerp(gArmOut, aArmOut, k), elbow = Mathf.Lerp(gElbow, aElbow, k);

            landSquash = Mathf.MoveTowards(landSquash, 0f, dt * 3f);
            body.localPosition = new Vector3(0, bob - landSquash * 0.12f, 0);
            body.localRotation = Quaternion.Euler(lean, 0, 0);
            legL.localRotation = Quaternion.Euler(Mathf.Lerp(gLegA, aLegA, k) - landSquash * 20f, 0, 0);
            legR.localRotation = Quaternion.Euler(Mathf.Lerp(gLegB, aLegB, k) - landSquash * 20f, 0, 0);
            kneeL.localRotation = Quaternion.Euler(Mathf.Lerp(gKneeA, aKneeA, k) + landSquash * 40f, 0, 0);
            kneeR.localRotation = Quaternion.Euler(Mathf.Lerp(gKneeB, aKneeB, k) + landSquash * 40f, 0, 0);
            armL.localRotation = Quaternion.Euler(Mathf.Lerp(gArmA, aArmA, k), 0, -armOut);
            armR.localRotation = Quaternion.Euler(Mathf.Lerp(gArmB, aArmB, k), 0, armOut);
            elbowL.localRotation = elbowR.localRotation = Quaternion.Euler(-elbow, 0, 0);
            float still = idle * (1f - k);
            head.localRotation = Quaternion.Euler(Mathf.Lerp(-lean * 0.5f, Mathf.Sin(t * 0.5f) * 4f, still), Mathf.Sin(t * 0.35f) * 20f * still, 0);

            float fl = jetting ? 1f + Mathf.Sin(t * 60f) * 0.2f : 0f;
            flameL.localScale = flameR.localScale = new Vector3(fl, fl * (1.2f + Mathf.Sin(t * 47f) * 0.3f), fl);
            Sfx.Jet(jetting ? 1f : 0f);

            float wing = Mathf.MoveTowards(wingL.localScale.x, gliding || (!grounded && titanWings) ? 1f : 0.001f, dt * 4f);
            wingL.localScale = wingR.localScale = new Vector3(wing, 1, 1);
            if (titanWings && !grounded && flapCooldown > 0f)
            {
                float f = Mathf.Sin((0.35f - flapCooldown) / 0.35f * Mathf.PI) * 35f;
                wingL.localRotation = Quaternion.Euler(0, 0, f); wingR.localRotation = Quaternion.Euler(0, 0, -f);
            }
            else { wingL.localRotation = Quaternion.Euler(0, 0, 8f); wingR.localRotation = Quaternion.Euler(0, 0, -8f); }
        }
    }
}
