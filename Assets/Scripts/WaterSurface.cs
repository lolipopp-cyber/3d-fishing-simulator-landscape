using UnityEngine;
using UnityEngine.Rendering;

namespace FishingSim
{
    /// <summary>Animated water sheet that follows the camera, with a matching C# height query.</summary>
    [DefaultExecutionOrder(50)]
    public class WaterSurface : MonoBehaviour
    {
        public Camera mainCamera;
        const int WaterLayer = 4;

        // must stay in step with the vertex shader: xy direction * frequency, z amplitude, w speed
        static readonly Vector4[] Waves =
        {
            new Vector4(.18f, .34f, .070f, 1.10f), new Vector4(-.42f, .30f, .038f, 1.55f),
            new Vector4(.75f, .62f, .020f, 2.10f), new Vector4(-.20f, 1.15f, .014f, 2.60f),
        };
        static readonly int TimeId = Shader.PropertyToID("_WaterTime"), OnId = Shader.PropertyToID("_ReflectionOn"), CentreId = Shader.PropertyToID("_WaterCentre"), CloudId = Shader.PropertyToID("_CloudTime");
        static Vector3 centre;

        void Awake()
        {
            gameObject.layer = WaterLayer;
            GetComponent<MeshFilter>().sharedMesh = BuildMesh();
            Shader.SetGlobalVectorArray("_WaveA", Waves);
        }

        public static float Height(Vector3 p)
        {
            float t = Time.time, y = 0;
            foreach (var w in Waves) y += Mathf.Sin(p.x * w.x + p.z * w.y + t * w.w) * w.z;
            // calm near the harbour, higher swell in the open sea
            return y * Mathf.Clamp01(1.2f - new Vector2(p.x - centre.x, p.z - centre.z).magnitude / 140f) * (1 + 1.1f * Mathf.Clamp01((p.z - 90) / 90));
        }

        void LateUpdate()
        {
            // the dense part of the grid stays under the camera; waves depend on world position only
            var c = mainCamera.transform.position;
            centre = new Vector3(c.x, 0, c.z);
            transform.position = centre;
            Shader.SetGlobalVector(CentreId, centre);
            Shader.SetGlobalFloat(TimeId, Time.time);
            Shader.SetGlobalFloat(CloudId, Time.time);
            Shader.SetGlobalFloat(OnId, SaveData.Current.reflections ? 1 : 0);
        }

        /// <summary>Grid whose cells grow with distance, so close waves stay smooth.</summary>
        static Mesh BuildMesh()
        {
            const int n = 220;
            float Map(int i)
            {
                float s = i / (float)n * 2 - 1, a = Mathf.Abs(s);
                return Mathf.Sign(s) * (a * 42 + Mathf.Pow(a, 5) * 700);
            }
            var v = new Vector3[(n + 1) * (n + 1)];
            for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++) v[z * (n + 1) + x] = new Vector3(Map(x), 0, Map(z));
            var t = new int[n * n * 6];
            int k = 0;
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                int a = z * (n + 1) + x, b = a + n + 1;
                t[k++] = a; t[k++] = b; t[k++] = a + 1; t[k++] = a + 1; t[k++] = b; t[k++] = b + 1;
            }
            return new Mesh { name = "Water", indexFormat = IndexFormat.UInt32, vertices = v, triangles = t, bounds = new Bounds(Vector3.zero, new Vector3(1500, 4, 1500)) };
        }
    }
}
