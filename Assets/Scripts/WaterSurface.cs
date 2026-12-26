using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FishingSim
{
    /// <summary>Animated water sheet, matching C# height query, and optional planar reflection camera.</summary>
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
        static readonly int TimeId = Shader.PropertyToID("_WaterTime"), OnId = Shader.PropertyToID("_ReflectionOn");
        Camera refl;
        RenderTexture rt;
        bool inverted;

        void Awake()
        {
            gameObject.layer = WaterLayer;
            GetComponent<MeshFilter>().sharedMesh = BuildMesh();
            Shader.SetGlobalVectorArray("_WaveA", Waves);
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            GL.invertCulling = false;
            if (rt) rt.Release();
        }

        void Begin(ScriptableRenderContext c, Camera cam) { if (refl && cam == refl) { GL.invertCulling = true; inverted = true; } }
        void End(ScriptableRenderContext c, Camera cam) { if (inverted) { GL.invertCulling = false; inverted = false; } }

        public static float Height(Vector3 p)
        {
            float t = Time.time, y = 0;
            foreach (var w in Waves) y += Mathf.Sin(p.x * w.x + p.z * w.y + t * w.w) * w.z;
            return y * Mathf.Clamp01(1.2f - new Vector2(p.x, p.z).magnitude / 140f);
        }

        void LateUpdate()
        {
            Shader.SetGlobalFloat(TimeId, Time.time);
            bool on = SaveData.Current.reflections;
            Shader.SetGlobalFloat(OnId, on ? 1 : 0);
            if (!on) { if (refl) refl.enabled = false; return; }
            EnsureCamera();
            refl.enabled = true;
            refl.fieldOfView = mainCamera.fieldOfView;
            refl.aspect = mainCamera.aspect;
            refl.nearClipPlane = mainCamera.nearClipPlane;
            refl.farClipPlane = mainCamera.farClipPlane;
            var m = Matrix4x4.identity;
            m.m11 = -1;                                         // mirror across y = 0
            var tr = mainCamera.transform;
            Vector3 p = tr.position, f = tr.forward, u = tr.up;
            refl.transform.SetPositionAndRotation(new Vector3(p.x, -p.y, p.z), Quaternion.LookRotation(new Vector3(f.x, -f.y, f.z), new Vector3(u.x, -u.y, u.z)));
            refl.worldToCameraMatrix = mainCamera.worldToCameraMatrix * m;
            var v = refl.worldToCameraMatrix;
            var cp = v.MultiplyPoint(new Vector3(0, .02f, 0));
            var cn = v.MultiplyVector(Vector3.up).normalized;
            refl.projectionMatrix = mainCamera.CalculateObliqueMatrix(new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cp, cn)));
        }

        void EnsureCamera()
        {
            int w = Mathf.Max(256, Screen.width / 2), h = Mathf.Max(144, Screen.height / 2);
            if (!refl)
            {
                refl = new GameObject("Reflection Camera").AddComponent<Camera>();
                refl.depth = -10;
                refl.cullingMask = ~((1 << WaterLayer) | (1 << 5));
                refl.clearFlags = CameraClearFlags.Skybox;
                refl.allowMSAA = false;
                var d = refl.GetUniversalAdditionalCameraData();
                d.renderShadows = false;
                d.renderPostProcessing = false;
                d.requiresColorTexture = false;
                d.requiresDepthTexture = false;
            }
            if (rt && rt.width == w && rt.height == h) return;
            if (rt) { refl.targetTexture = null; rt.Release(); }
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "Reflection", wrapMode = TextureWrapMode.Clamp };
            refl.targetTexture = rt;
            Shader.SetGlobalTexture("_ReflectionTex", rt);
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
