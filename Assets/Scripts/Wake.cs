using System.Collections.Generic;
using UnityEngine;

namespace FishingSim
{
    /// <summary>Foam ribbon behind the boat: a bright prop wash in the middle and two spreading arms.</summary>
    public class Wake : MonoBehaviour
    {
        public Material material;
        const int Max = 90, Across = 7;
        const float Life = 9;
        struct Row { public Vector3 p, side; public float time, power, half; }
        readonly List<Row> rows = new List<Row>();
        readonly Vector3[] v = new Vector3[Max * Across];
        readonly Color[] c = new Color[Max * Across];
        readonly Vector2[] uv = new Vector2[Max * Across];
        static readonly float[] Offset = { -1, -.80f, -.40f, 0, .40f, .80f, 1 }, Alpha = { 0, .75f, .12f, .85f, .12f, .75f, 0 };
        Mesh mesh;
        float travelled;

        void Awake()
        {
            // stays in world space although the component sits on the boat
            var go = new GameObject("Wake Mesh", typeof(MeshFilter), typeof(MeshRenderer));
            var t = new int[(Max - 1) * (Across - 1) * 6];
            int k = 0;
            for (int i = 0; i < Max - 1; i++) for (int j = 0; j < Across - 1; j++)
            {
                int a = i * Across + j, b = a + Across;
                t[k++] = a; t[k++] = a + 1; t[k++] = b; t[k++] = a + 1; t[k++] = b + 1; t[k++] = b;
            }
            mesh = new Mesh { name = "Wake" };
            mesh.MarkDynamic();
            mesh.vertices = v;
            mesh.colors = c;
            mesh.uv = uv;
            mesh.triangles = t;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1200);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public void Step(Vector3 stern, Vector3 forward, float speed, float half)
        {
            stern.y = 0;
            float now = Time.time;
            var row = new Row { p = stern, side = Vector3.Cross(Vector3.up, forward), time = now, power = Mathf.Clamp01((Mathf.Abs(speed) - .6f) / 5), half = half };
            if (rows.Count == 0 || (rows[0].p - stern).sqrMagnitude > .8f)
            {
                rows.Insert(0, row);
                if (rows.Count > Max - 1) rows.RemoveAt(rows.Count - 1);
            }
            while (rows.Count > 0 && now - rows[rows.Count - 1].time > Life) rows.RemoveAt(rows.Count - 1);
            float light = Mathf.Lerp(.95f, .22f, DayNight.Instance.NightAmount), len = 0;
            for (int i = 0; i < Max; i++)
            {
                var w = i == 0 ? row : rows.Count == 0 ? row : rows[Mathf.Min(i - 1, rows.Count - 1)];
                bool end = i > rows.Count;
                float age = now - w.time, spread = w.half * .8f + age * (.35f + .75f * w.power), fade = end ? 0 : Mathf.Pow(Mathf.Clamp01(1 - age / Life), 1.6f) * w.power;
                if (i > 0) len = travelled + Vector3.Distance(w.p, stern);
                for (int j = 0; j < Across; j++)
                {
                    int k = i * Across + j;
                    var p = w.p + w.side * Offset[j] * spread;
                    p.y = WaterSurface.Height(p) + .045f;
                    v[k] = p;
                    float centre = j == 3 ? Mathf.Clamp01(1 - age / 4) : 1;
                    c[k] = new Color(light, light, light, Alpha[j] * fade * centre);
                    uv[k] = new Vector2(p.x, p.z) * .22f;       // foam pattern is fixed to the water
                }
            }
            mesh.vertices = v;
            mesh.colors = c;
            mesh.uv = uv;
        }
    }
}
