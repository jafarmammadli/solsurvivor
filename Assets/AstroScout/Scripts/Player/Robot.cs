using UnityEngine;

namespace AstroScout
{
    // Bip — the floating helper robot. Follows the astronaut, points to discoveries, scans and talks.
    public class Robot : MonoBehaviour
    {
        Transform shell, eyeL, eyeR, antennaBall, ringT, beamT;
        Material eyeMat, antMat, beamMat;
        Vector3 smoothVel;
        float blinkT = 2f;
        public Vector3 scanTarget; public bool scanning;
        public Transform lookTarget;

        public void Build()
        {
            Mats.Init();
            shell = Gfx.Obj("Shell", transform, Vector3.zero).transform;
            Gfx.Prim(PrimitiveType.Sphere, Mats.White, shell, Vector3.zero, Vector3.one * 0.62f);
            var face = Gfx.Prim(PrimitiveType.Sphere, Gfx.Lit(Gfx.Hex("#101626"), 0.8f), shell, new Vector3(0, 0.03f, 0.2f), new Vector3(0.48f, 0.36f, 0.3f), false);
            face.name = "Face";
            eyeMat = Gfx.Emissive(Gfx.Hex("#4cc9f0"), Gfx.Hex("#4cc9f0"), 3f);
            eyeL = Gfx.Prim(PrimitiveType.Capsule, eyeMat, shell, new Vector3(-0.09f, 0.04f, 0.345f), new Vector3(0.07f, 0.06f, 0.03f), false).transform;
            eyeR = Gfx.Prim(PrimitiveType.Capsule, eyeMat, shell, new Vector3(0.09f, 0.04f, 0.345f), new Vector3(0.07f, 0.06f, 0.03f), false).transform;
            ringT = Gfx.MeshObj("Ring", MeshKit.Torus(0.33f, 0.035f, 32, 8), Mats.GlowCyan, shell, new Vector3(0, -0.06f, 0), Vector3.one, false).transform;
            Gfx.Rod(new Vector3(0, 0.28f, 0), new Vector3(0, 0.5f, 0), 0.015f, Mats.Metal, shell);
            antMat = Gfx.Emissive(Gfx.Hex("#5ddc8a"), Gfx.Hex("#5ddc8a"), 3f);
            antennaBall = Gfx.Prim(PrimitiveType.Sphere, antMat, shell, new Vector3(0, 0.52f, 0), Vector3.one * 0.08f, false).transform;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Gfx.Prim(PrimitiveType.Cylinder, Mats.Gray, shell, new Vector3(0.33f * s, -0.02f, 0), new Vector3(0.14f, 0.05f, 0.14f)).transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
            beamMat = Gfx.Hologram(Gfx.Hex("#4cc9f0"), 1.2f, 40f);
            beamT = Gfx.MeshObj("Scan beam", MeshKit.Cylinder(0.05f, 1f, 1f, 24, false, false), beamMat, transform, Vector3.zero, Vector3.one, false, false).transform;
            beamT.gameObject.SetActive(false);
        }

        public void SetMood(int m)  // 0 ok, 1 warn, 2 danger
        {
            Color c = m == 0 ? Gfx.Hex("#5ddc8a") : m == 1 ? Gfx.Hex("#ffd166") : Gfx.Hex("#ff5d5d");
            Gfx.SetBase(antMat, c); Gfx.SetGlow(antMat, c, 3f);
            Color e = m == 2 ? Gfx.Hex("#ff8a8a") : Gfx.Hex("#4cc9f0");
            Gfx.SetBase(eyeMat, e); Gfx.SetGlow(eyeMat, e, 3f);
        }

        public void Snap(Vector3 p) { transform.position = p; smoothVel = Vector3.zero; }

        public void Tick(float dt, Astronaut a, Vector3 camPos)
        {
            float t = Time.time;
            Vector3 goal;
            if (scanning)
                goal = scanTarget + Vector3.up * 3.2f;
            else
            {
                Vector3 side = a.transform.right * 1.1f - a.transform.forward * 0.4f;
                goal = a.transform.position + side + Vector3.up * (2.1f + Mathf.Sin(t * 1.7f) * 0.12f);
            }
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref smoothVel, scanning ? 0.35f : 0.45f, 25f, dt);

            // Bip always looks at the player (the camera), even while scanning: the scan beam aims on its own.
            // lookTarget (nearest discovery) is no longer used for facing; the compass shows the way.
            Vector3 dir = camPos - transform.position; dir.y *= 0.8f;
            if (dir.sqrMagnitude > 0.01f)
                shell.rotation = Quaternion.Slerp(shell.rotation, Quaternion.LookRotation(dir), dt * 6f);
            shell.localPosition = new Vector3(0, Mathf.Sin(t * 2.3f) * 0.04f, 0);
            ringT.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 8f, t * 90f, 0);

            blinkT -= dt;
            float eyeY = 0.06f;
            if (blinkT < 0.12f) eyeY = 0.008f;
            if (blinkT < 0f) blinkT = Random.Range(1.8f, 4.5f);
            eyeL.localScale = eyeR.localScale = new Vector3(0.07f, eyeY, 0.03f);

            if (scanning)
            {
                beamT.gameObject.SetActive(true);
                Vector3 from = transform.position, to = scanTarget;
                float len = Mathf.Max(0.5f, Vector3.Distance(from, to));
                beamT.position = from;
                beamT.rotation = Quaternion.FromToRotation(Vector3.up, to - from);
                float pulse = 1.6f + Mathf.Sin(t * 12f) * 0.25f;
                beamT.localScale = new Vector3(pulse, len, pulse);
            }
            else if (beamT.gameObject.activeSelf) beamT.gameObject.SetActive(false);
        }

        public void Talk() { Sfx.Beep(); }
    }
}
