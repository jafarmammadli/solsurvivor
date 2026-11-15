using UnityEngine;

namespace AstroScout
{
    // Third-person orbit camera that follows the astronaut and stays above the ground.
    public class CameraRig
    {
        public Camera cam;
        public float yaw = 0f, pitch = 16f, dist = 7.5f;
        float idleTimer, curDist = 7.5f;   // curDist glides toward dist (scroll / pinch sets dist)
        Vector3 focus, focusVel;
        public bool cinematic, indoor;
        float punch, punchShown;   // FOV kick on a discovery, added on top of whatever FOV the camera has

        public void Punch(float k) { punch = Mathf.Max(punch, k); }

        public CameraRig(Camera c) { cam = c; }

        public Vector3 Forward { get { return Quaternion.Euler(0, yaw, 0) * Vector3.forward; } }

        public void Snap(Astronaut a, float yawDeg)
        {
            yaw = yawDeg; focus = a.transform.position + Vector3.up * 1.4f; focusVel = Vector3.zero; curDist = dist;
            Apply(null);
        }

        public void Tick(float dt, Astronaut a, Land land)
        {
            Vector2 d = GameInput.CamDelta;
            if (d.sqrMagnitude > 0.0001f)
            {
                yaw += d.x * 0.22f; pitch = Mathf.Clamp(pitch - d.y * 0.18f, -8f, 62f);
                idleTimer = 0f;
            }
            else idleTimer += dt;
            dist = Mathf.Clamp(dist + GameInput.Zoom * 8f, 3f, 18f);   // ~1 m per mouse-wheel notch
            // inside a habitat (roof hidden) look down from above so the walls never block the view
            if (indoor) pitch = Mathf.MoveTowards(pitch, Mathf.Max(pitch, 50f), dt * 120f);
            curDist = Mathf.Lerp(curDist, indoor ? Mathf.Min(dist, 7f) : dist, 1f - Mathf.Exp(-dt * 10f));

            // gently swing behind the astronaut while walking
            float sp = a.speed01;
            if (idleTimer > 1.4f && sp > 0.15f && !a.frozen)
            {
                float behind = a.yaw;
                yaw = Mathf.MoveTowardsAngle(yaw, behind, dt * 40f * sp);
            }

            Vector3 target = a.transform.position + Vector3.up * 1.4f;
            focus = Vector3.SmoothDamp(focus, target, ref focusVel, 0.12f, 60f, dt);
            Apply(land);
        }

        void Apply(Land land)
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 pos = focus - rot * Vector3.forward * curDist;
            if (land != null)
            {
                float g = land.Height(pos.x, pos.z) + 0.7f;
                if (pos.y < g) pos.y = g;
            }
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(focus - pos);
            // the kick decays on real time: it plays during the hit-stop
            punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 1.4f);
            float off = -punch * punch * 14f;
            cam.fieldOfView += off - punchShown; punchShown = off;
        }
    }
}
