using UnityEngine;

namespace FishingSim
{
    /// <summary>Keeps the rod in the fisherman's hand, bends the blank, spins the reel, and draws the line.</summary>
    [DefaultExecutionOrder(10)]
    public class RodRig : MonoBehaviour
    {
        public Transform rod, grip, aim;            // rod instance and the two hand bones
        public LineRenderer line;
        [HideInInspector] public Transform lineEnd; // bobber, lure, or fish mouth
        [HideInInspector] public float tension;     // 0..1 bend amount
        [HideInInspector] public float reelSpeed;   // turns per second
        [HideInInspector] public float slack = 1;

        const int Count = 9;
        readonly Transform[] bones = new Transform[Count];
        readonly Quaternion[] rest = new Quaternion[Count];
        readonly Vector3[] pts = new Vector3[26];
        Transform tip, handle, rotor;
        float bend, whip;
        public Vector3 Tip => tip.position;

        public static Transform Find(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var r = Find(c, n); if (r) return r; }
            return null;
        }

        void Awake()
        {
            for (int i = 0; i < Count; i++) { bones[i] = Find(rod, "Rod" + i); rest[i] = bones[i].localRotation; }
            handle = Find(rod, "Reel_Handle");
            rotor = Find(rod, "Reel_Rotor");
            tip = new GameObject("Tip").transform;
            tip.position = rod.TransformPoint(new Vector3(0, 0, 2.25f));
            tip.SetParent(bones[Count - 1], true);
            line.positionCount = pts.Length;
        }

        /// <summary>The rod is put away while walking or steering.</summary>
        public void Show(bool on)
        {
            enabled = on;
            rod.gameObject.SetActive(on);
            line.enabled = on;
        }

        public void Whip(float amount) => whip = amount;

        void LateUpdate()
        {
            var dir = (aim.position - grip.position).normalized;
            rod.SetPositionAndRotation(grip.position, Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > .97f ? Vector3.back : Vector3.up));
            bend = Mathf.Lerp(bend, tension, Time.deltaTime * 7);
            whip = Mathf.Lerp(whip, 0, Time.deltaTime * 6);
            for (int i = 0; i < Count; i++) bones[i].localRotation = rest[i];
            var pull = lineEnd ? (lineEnd.position - rod.position).normalized : dir;
            var axis = Vector3.Cross(dir, pull);
            if (axis.sqrMagnitude > 1e-4f)
            {
                axis.Normalize();
                float limit = Vector3.Angle(dir, pull) * .85f;
                float total = Mathf.Min(limit, bend * 88 + 2 + Mathf.Sin(Time.time * 31) * bend * 2);
                for (int i = 0; i < Count; i++) bones[i].Rotate(axis, total * (i + 1) / 45f, Space.World);     // more curve near the tip
            }
            if (Mathf.Abs(whip) > .01f) for (int i = 0; i < Count; i++) bones[i].Rotate(rod.right, whip * (i + 1) / 45f, Space.World);
            if (Mathf.Abs(reelSpeed) > .01f)
            {
                handle.RotateAround(handle.position, rod.right, reelSpeed * 360 * Time.deltaTime);
                rotor.RotateAround(rotor.position, rod.forward, reelSpeed * 1500 * Time.deltaTime);
            }
            DrawLine();
        }

        void DrawLine()
        {
            line.enabled = lineEnd;
            if (!lineEnd) return;
            Vector3 a = tip.position, b = lineEnd.position;
            float sag = slack * Mathf.Min(Vector3.Distance(a, b) * .11f, 2.2f);
            for (int i = 0; i < pts.Length; i++)
            {
                float t = i / (pts.Length - 1f);
                var p = Vector3.Lerp(a, b, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * sag;
                if (i < pts.Length - 1) p.y = Mathf.Max(p.y, WaterSurface.Height(p) + .015f);
                pts[i] = p;
            }
            line.SetPositions(pts);
        }
    }
}
