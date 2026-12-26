using UnityEngine;

namespace FishingSim
{
    public enum DayPhase { Pagi, Siang, Senja, Malam }

    /// <summary>Drives sun, sky, fog, lanterns, and the lighthouse from one clock.</summary>
    [DefaultExecutionOrder(-50)]
    public class DayNight : MonoBehaviour
    {
        public static DayNight Instance;
        public Light sun;
        public Material lanternMat, lampMat, beamMaterial;
        public Vector3 lighthouseTop = new Vector3(34, 18, 92);
        public Vector3[] lanternPoints;
        public float hour = 6.6f;
        public float hoursPerSecond = 1f / 22f;

        Light[] lanterns;
        Transform beam;
        float probeHour = -9;

        struct Key { public float h; public Color top, hor, glow, cloud, sun, amb; public float power, water; }
        static Color C(float r, float g, float b) => new Color(r, g, b);
        static readonly Key[] Keys =
        {
            new Key { h=0,    top=C(.010f,.018f,.055f), hor=C(.035f,.060f,.115f), glow=C(.02f,.03f,.06f), cloud=C(.045f,.055f,.09f), sun=C(.50f,.62f,.95f), amb=C(.085f,.115f,.20f), power=.38f, water=.16f },
            new Key { h=4.6f, top=C(.018f,.032f,.085f), hor=C(.075f,.090f,.155f), glow=C(.06f,.05f,.07f), cloud=C(.07f,.075f,.12f), sun=C(.50f,.60f,.90f), amb=C(.10f,.13f,.21f), power=.30f, water=.18f },
            new Key { h=6.0f, top=C(.17f,.27f,.48f), hor=C(.95f,.60f,.42f), glow=C(1f,.55f,.26f), cloud=C(.92f,.66f,.58f), sun=C(1f,.66f,.42f), amb=C(.36f,.36f,.42f), power=.95f, water=.62f },
            new Key { h=7.6f, top=C(.17f,.38f,.70f), hor=C(.76f,.79f,.80f), glow=C(1f,.80f,.55f), cloud=C(1f,.95f,.90f), sun=C(1f,.88f,.72f), amb=C(.50f,.54f,.60f), power=1.45f, water=.90f },
            new Key { h=12f,  top=C(.12f,.36f,.76f), hor=C(.62f,.78f,.90f), glow=C(1f,.95f,.85f), cloud=C(1.05f,1.05f,1.05f), sun=C(1f,.97f,.90f), amb=C(.56f,.62f,.70f), power=1.75f, water=1f },
            new Key { h=16f,  top=C(.15f,.35f,.68f), hor=C(.78f,.77f,.74f), glow=C(1f,.82f,.55f), cloud=C(1f,.96f,.90f), sun=C(1f,.88f,.70f), amb=C(.52f,.55f,.60f), power=1.50f, water=.92f },
            new Key { h=17.9f,top=C(.17f,.18f,.42f), hor=C(1f,.47f,.23f), glow=C(1f,.45f,.16f), cloud=C(.95f,.50f,.42f), sun=C(1f,.55f,.28f), amb=C(.38f,.32f,.40f), power=1.05f, water=.56f },
            new Key { h=19.0f,top=C(.045f,.060f,.18f), hor=C(.36f,.21f,.27f), glow=C(.42f,.18f,.14f), cloud=C(.22f,.16f,.24f), sun=C(.60f,.55f,.75f), amb=C(.17f,.17f,.28f), power=.34f, water=.24f },
            new Key { h=20.2f,top=C(.012f,.022f,.065f), hor=C(.045f,.070f,.130f), glow=C(.03f,.03f,.06f), cloud=C(.05f,.06f,.10f), sun=C(.50f,.62f,.95f), amb=C(.09f,.12f,.21f), power=.38f, water=.16f },
            new Key { h=24,   top=C(.010f,.018f,.055f), hor=C(.035f,.060f,.115f), glow=C(.02f,.03f,.06f), cloud=C(.045f,.055f,.09f), sun=C(.50f,.62f,.95f), amb=C(.085f,.115f,.20f), power=.38f, water=.16f },
        };

        public DayPhase Phase => hour < 5 || hour >= 19 ? DayPhase.Malam : hour < 10 ? DayPhase.Pagi : hour < 16.5f ? DayPhase.Siang : DayPhase.Senja;
        public string Clock => $"{(int)hour:00}:{(int)(hour % 1 * 6) * 10:00}";
        public float NightAmount => 1 - Mathf.Clamp01(hour < 12 ? (hour - 5.2f) / 1.2f : (19.2f - hour) / 1.4f);

        void Awake()
        {
            Instance = this;
            lanterns = new Light[lanternPoints.Length];
            for (int i = 0; i < lanterns.Length; i++)
            {
                var l = new GameObject("Lantern Light").AddComponent<Light>();
                l.transform.SetParent(transform);
                l.transform.position = lanternPoints[i];
                l.type = LightType.Point;
                l.color = new Color(1f, .66f, .32f);
                l.range = 11;
                l.shadows = LightShadows.None;
                lanterns[i] = l;
            }
            BuildBeam();
        }

        void BuildBeam()
        {
            beam = new GameObject("Lighthouse Beam").transform;
            beam.SetParent(transform);
            beam.position = lighthouseTop;
            const int seg = 28;
            var v = new Vector3[seg * 2]; var n = new Vector3[seg * 2]; var uv = new Vector2[seg * 2]; var t = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                v[i] = d * .5f; v[i + seg] = d * 9 + Vector3.forward * 120;
                n[i] = n[i + seg] = d;
                uv[i] = Vector2.zero; uv[i + seg] = Vector2.up;
                int j = (i + 1) % seg;
                t[i * 6] = i; t[i * 6 + 1] = j; t[i * 6 + 2] = i + seg; t[i * 6 + 3] = j; t[i * 6 + 4] = j + seg; t[i * 6 + 5] = i + seg;
            }
            var mesh = new Mesh { name = "Beam", vertices = v, normals = n, uv = uv, triangles = t };
            foreach (var yaw in new[] { 0f, 180f })
            {
                var go = new GameObject("Cone", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(beam, false);
                go.transform.localRotation = Quaternion.Euler(2, yaw, 0);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = beamMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Jump to the start of the next phase.</summary>
        public void SkipPhase() => hour = Phase switch { DayPhase.Pagi => 12f, DayPhase.Siang => 17.6f, DayPhase.Senja => 21f, _ => 6.3f };

        void Update()
        {
            hour = (hour + Time.deltaTime * hoursPerSecond) % 24;
            int i = 0;
            while (i < Keys.Length - 2 && Keys[i + 1].h <= hour) i++;
            Key a = Keys[i], b = Keys[i + 1];
            float f = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.h, b.h, hour));
            Color hor = Color.Lerp(a.hor, b.hor, f), amb = Color.Lerp(a.amb, b.amb, f), top = Color.Lerp(a.top, b.top, f);

            // the sun crosses the open water in front of the pier
            float p = (hour - 5.4f) / 13.4f;
            float el = Mathf.Sin(p * Mathf.PI) * 62;
            var sunDir = Quaternion.Euler(-el, Mathf.Lerp(62, -48, p), 0) * Vector3.forward;
            var moonDir = new Vector3(-.36f, .46f, .81f).normalized;
            bool night = hour < 5.4f || hour > 18.8f;
            if (night) sunDir = new Vector3(sunDir.x, -Mathf.Abs(sunDir.y), sunDir.z);
            sun.transform.rotation = Quaternion.LookRotation(-(night ? moonDir : new Vector3(sunDir.x, Mathf.Max(sunDir.y, .06f), sunDir.z).normalized));
            sun.color = Color.Lerp(a.sun, b.sun, f);
            float dip = Mathf.Clamp01(Mathf.Min(Mathf.Abs(hour - 5.4f), Mathf.Abs(hour - 18.8f)) * 5);     // hide the sun/moon swap
            sun.intensity = Mathf.Lerp(a.power, b.power, f) * dip;

            RenderSettings.ambientSkyColor = amb;
            RenderSettings.ambientEquatorColor = Color.Lerp(amb, hor, .30f) * .85f;
            RenderSettings.ambientGroundColor = amb * .50f;
            RenderSettings.fogColor = Color.Lerp(hor, top, .12f);
            Shader.SetGlobalColor("_SkyTop", top);
            Shader.SetGlobalColor("_SkyHorizon", hor);
            Shader.SetGlobalColor("_SkyGlow", Color.Lerp(a.glow, b.glow, f));
            Shader.SetGlobalColor("_CloudCol", Color.Lerp(a.cloud, b.cloud, f));
            Shader.SetGlobalVector("_SunDirW", sunDir);
            Shader.SetGlobalVector("_MoonDirW", moonDir);
            float n = NightAmount;
            Shader.SetGlobalFloat("_StarAmt", n);
            Shader.SetGlobalFloat("_WaterLight", Mathf.Lerp(a.water, b.water, f));

            for (int k = 0; k < lanterns.Length; k++)
            {
                lanterns[k].enabled = n > .02f;
                lanterns[k].intensity = n * 9f * (.92f + .08f * Mathf.PerlinNoise(Time.time * 5, k * 9));
            }
            if (lanternMat) lanternMat.SetColor("_EmissionColor", new Color(1f, .55f, .20f) * (.15f + n * 5f));
            if (lampMat) lampMat.SetColor("_EmissionColor", new Color(1f, .85f, .55f) * (.2f + n * 6f));
            beam.gameObject.SetActive(n > .05f);
            beam.Rotate(0, Time.deltaTime * 24, 0);
            if (beamMaterial) beamMaterial.SetColor("_Color", new Color(.55f, .47f, .32f) * n);

            if (Mathf.Abs(hour - probeHour) > .5f) { probeHour = hour; DynamicGI.UpdateEnvironment(); }     // refresh metal reflections
        }
    }
}
