using UnityEngine;

namespace FishingSim
{
    /// <summary>One camera for every mode. Each mode supplies a pose; mode changes blend between poses.</summary>
    [DefaultExecutionOrder(20)]
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance;
        public Camera cam;
        public float Yaw { get; private set; } = 180;
        [HideInInspector] public Vector2 drag;      // degrees this frame, written by the HUD

        float pitch = 12, orbit, orbitPitch, idle, blend = 1, shake;
        Mode last;
        Vector3 fromPos;
        Quaternion fromRot = Quaternion.identity;
        float fromFov = 50, distance = 3.6f;
        Transform focus;                            // counter shown while trading

        void Awake() => Instance = this;
        public void Shake(float a) => shake = Mathf.Min(.25f, shake + a);
        public void Face(float yaw) { Yaw = yaw; pitch = 12; orbit = orbitPitch = 0; }

        /// <summary>Frames a counter while its panel is open. Null returns to the player.</summary>
        public void Focus(Transform t) { if (focus == t) return; Begin(); focus = t; }

        void Begin()
        {
            fromPos = cam.transform.position;
            fromRot = cam.transform.rotation;
            fromFov = cam.fieldOfView;
            blend = 0;
        }

        void LateUpdate()
        {
            var g = GameFlow.Instance;
            float dt = Time.deltaTime;
            if (g.Mode != last) { Begin(); last = g.Mode; }
            Vector3 p;
            Quaternion r;
            float fov = 56;
            if (focus)
            {
                p = focus.position;
                r = focus.rotation;
                fov = 46;
            }
            else switch (g.Mode)
            {
                case Mode.Menu:
                    float t = Time.time * .05f;
                    p = new Vector3(6.4f + Mathf.Sin(t) * 1.2f, 2.1f, 9.5f + Mathf.Cos(t) * .8f);
                    r = Quaternion.LookRotation(new Vector3(-2.2f, 1.9f, -8) - p);
                    fov = 48;
                    break;
                case Mode.Walk: Walk(g.player.transform.position, out p, out r); break;
                case Mode.Drive: Drive(g.boat, dt, out p, out r); fov = 58 + 8 * Mathf.Clamp01(Mathf.Abs(g.boat.Speed) / 13); break;
                default: FishingController.Instance.CameraPose(dt, out p, out r, out fov); break;
            }
            drag = Vector2.zero;
            blend = Mathf.Min(1, blend + dt / .9f);
            if ((fromPos - p).sqrMagnitude > 900) blend = 1;
            float f = blend * blend * (3 - 2 * blend);
            shake = Mathf.Lerp(shake, 0, dt * 7);
            p += (new Vector3(Mathf.PerlinNoise(Time.time * 23, 0), Mathf.PerlinNoise(0, Time.time * 23), .5f) - Vector3.one * .5f) * shake;
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, p, f), Quaternion.Slerp(fromRot, r, f));
            cam.fieldOfView = Mathf.Lerp(fromFov, fov, f);
        }

        void Walk(Vector3 feet, out Vector3 p, out Quaternion r)
        {
            Yaw = Mathf.Repeat(Yaw + drag.x, 360);
            pitch = Mathf.Clamp(pitch - drag.y, -18, 58);
            r = Quaternion.Euler(pitch, Yaw, 0);
            var pivot = feet + Vector3.up * 1.55f + r * Vector3.right * .38f;
            float want = 3.7f;
            // walls and roofs push the camera in at once; it eases back out
            if (Physics.SphereCast(pivot, .22f, r * Vector3.back, out var hit, want, 1, QueryTriggerInteraction.Ignore)) want = Mathf.Max(.7f, hit.distance);
            distance = want < distance ? want : Mathf.MoveTowards(distance, want, Time.deltaTime * 4);
            p = pivot + r * Vector3.back * distance;
            p.y = Mathf.Max(p.y, .45f);
        }

        void Drive(BoatController b, float dt, out Vector3 p, out Quaternion r)
        {
            if (drag != Vector2.zero) idle = 0; else idle += dt;
            orbit += drag.x;
            orbitPitch = Mathf.Clamp(orbitPitch - drag.y, -10, 35);
            if (idle > 2.2f && Mathf.Abs(b.Speed) > 1)
            {
                orbit = Mathf.LerpAngle(orbit, 0, dt * 1.8f);
                orbitPitch = Mathf.Lerp(orbitPitch, 0, dt * 1.8f);
            }
            Yaw = Mathf.Repeat(b.Heading + orbit, 360);
            r = Quaternion.Euler(13 + orbitPitch, Yaw, 0);
            float size = b.Hull == 0 ? 6.2f : 9.2f;
            p = b.Flat + Vector3.up * (b.Hull == 0 ? 1.5f : 1.9f) + r * Vector3.back * (size + Mathf.Abs(b.Speed) * .12f);
            p.y = Mathf.Max(p.y, .9f);
        }
    }
}
