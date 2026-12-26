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

        // sky: top, horizon, glow (alpha spreads it along the horizon), cloud light, cloud shade
        struct Key { public float h; public Color top, hor, glow, cloud, shade, sun, amb; public float power, water, cover; }
        static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);
        static readonly Key Night = new Key { top=C(.0022f,.0050f,.018f), hor=C(.012f,.023f,.050f), glow=C(.012f,.018f,.035f,0), cloud=C(.026f,.034f,.056f), shade=C(.005f,.008f,.018f), sun=C(.50f,.62f,.95f), amb=C(.070f,.100f,.19f), power=.42f, water=.10f, cover=.48f };
        static Key At(float h, Key k) { k.h = h; return k; }
        static readonly Key[] Keys =
        {
            At(0, Night), At(4.5f, Night),
            new Key { h=5.4f, top=C(.018f,.045f,.15f), hor=C(.34f,.17f,.15f), glow=C(.50f,.16f,.08f,.8f), cloud=C(.34f,.20f,.22f), shade=C(.05f,.06f,.12f), sun=C(.8f,.5f,.4f), amb=C(.17f,.18f,.27f), power=.5f, water=.26f, cover=.54f },
            new Key { h=6.4f, top=C(.045f,.13f,.34f), hor=C(.66f,.36f,.20f), glow=C(1f,.40f,.13f,.75f), cloud=C(.95f,.60f,.40f), shade=C(.20f,.20f,.32f), sun=C(1f,.66f,.42f), amb=C(.36f,.36f,.42f), power=1.0f, water=.60f, cover=.56f },
            new Key { h=8.2f, top=C(.045f,.15f,.41f), hor=C(.44f,.49f,.55f), glow=C(.90f,.62f,.36f,.30f), cloud=C(.98f,.88f,.76f), shade=C(.28f,.33f,.44f), sun=C(1f,.88f,.72f), amb=C(.48f,.53f,.60f), power=1.5f, water=.86f, cover=.56f },
            new Key { h=12f,  top=C(.018f,.105f,.36f), hor=C(.26f,.46f,.68f), glow=C(.50f,.47f,.40f,.05f), cloud=C(.98f,.98f,.98f), shade=C(.30f,.37f,.48f), sun=C(1f,.97f,.90f), amb=C(.54f,.61f,.70f), power=1.85f, water=1f, cover=.56f },
            new Key { h=15.8f,top=C(.030f,.12f,.36f), hor=C(.38f,.46f,.56f), glow=C(.80f,.56f,.32f,.25f), cloud=C(.98f,.92f,.82f), shade=C(.28f,.33f,.43f), sun=C(1f,.88f,.70f), amb=C(.50f,.54f,.60f), power=1.55f, water=.90f, cover=.56f },
            new Key { h=17.7f,top=C(.050f,.080f,.25f), hor=C(.66f,.24f,.095f), glow=C(1f,.30f,.06f,.85f), cloud=C(.98f,.42f,.20f), shade=C(.17f,.12f,.22f), sun=C(1f,.55f,.28f), amb=C(.38f,.31f,.38f), power=1.1f, water=.54f, cover=.58f },
            new Key { h=18.7f,top=C(.022f,.032f,.12f), hor=C(.36f,.12f,.085f), glow=C(.55f,.13f,.05f,.85f), cloud=C(.42f,.17f,.15f), shade=C(.06f,.05f,.11f), sun=C(.70f,.50f,.55f), amb=C(.20f,.18f,.28f), power=.45f, water=.26f, cover=.56f },
            At(20f, Night), At(24, Night),
        };

        public DayPhase Phase => hour < 5 || hour >= 19 ? DayPhase.Malam : hour < 10 ? DayPhase.Pagi : hour < 16.5f ? DayPhase.Siang : DayPhase.Senja;
        public string Clock => $"{(int)hour:00}:{(int)(hour % 1 * 6) * 10:00}";
        public float NightAmount => 1 - Mathf.Clamp01(hour < 12 ? (hour - 5.2f) / 1.2f : (19.2f - hour) / 1.4f);

        void Awake()
        {
            Instance = this;
            hour = SaveData.Current.hour;
            lanterns = new Light[lanternPoints.Length];
            for (int i = 0; i < lanterns.Length; i++)
            {
                var l = new GameObject("Lantern Light").AddComponent<Light>();
                l.transform.SetParent(transform);
                l.transform.position = lanternPoints[i];
                l.type = LightType.Point;
                l.color = new Color(1f, .66f, .32f);
                l.range = 12;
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
        public void SkipPhase()
        {
            float to = Phase switch { DayPhase.Pagi => 12f, DayPhase.Siang => 17.4f, DayPhase.Senja => 21f, _ => 6.4f };
            if (to < hour) NewDay();
            hour = to;
        }

        void NewDay() { SaveData.Current.day++; DayChanged?.Invoke(); }
        public event System.Action DayChanged;

        void Update()
        {
            hour += Time.deltaTime * hoursPerSecond;
            if (hour >= 24) { hour -= 24; NewDay(); }
            int i = 0;
            while (i < Keys.Length - 2 && Keys[i + 1].h <= hour) i++;
            Key a = Keys[i], b = Keys[i + 1];
            float f = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.h, b.h, hour));
            Color hor = Color.Lerp(a.hor, b.hor, f), amb = Color.Lerp(a.amb, b.amb, f), top = Color.Lerp(a.top, b.top, f);

            // the sun crosses the open water in front of the pier
            float p = (hour - 5.4f) / 13.4f;
            float el = Mathf.Sin(p * Mathf.PI) * 62;
            var sunDir = Quaternion.Euler(-el, Mathf.Lerp(70, -58, p), 0) * Vector3.forward;
            var moonDir = new Vector3(-.36f, .46f, .81f).normalized;
            bool night = hour < 5.4f || hour > 18.8f;
            if (night) sunDir = new Vector3(sunDir.x, -Mathf.Abs(sunDir.y), sunDir.z);
            sun.transform.rotation = Quaternion.LookRotation(-(night ? moonDir : new Vector3(sunDir.x, Mathf.Max(sunDir.y, .06f), sunDir.z).normalized));
            sun.color = Color.Lerp(a.sun, b.sun, f);
            float dip = Mathf.Clamp01(Mathf.Min(Mathf.Abs(hour - 5.4f), Mathf.Abs(hour - 18.8f)) * 5);     // hide the sun/moon swap
            sun.intensity = Mathf.Lerp(a.power, b.power, f) * dip;

            RenderSettings.ambientSkyColor = amb;
            RenderSettings.ambientEquatorColor = Color.Lerp(amb, hor, .35f) * .9f;
            RenderSettings.ambientGroundColor = amb * .50f;
            RenderSettings.fogColor = Color.Lerp(hor, top, .15f).gamma;
            // authored in linear light, so they are sent as plain vectors
            Shader.SetGlobalVector("_SkyTop", top);
            Shader.SetGlobalVector("_SkyHorizon", hor);
            Shader.SetGlobalVector("_SkyGlow", Color.Lerp(a.glow, b.glow, f));
            Shader.SetGlobalVector("_CloudCol", Color.Lerp(a.cloud, b.cloud, f));
            Shader.SetGlobalVector("_CloudShade", Color.Lerp(a.shade, b.shade, f));
            Shader.SetGlobalFloat("_CloudCover", Mathf.Lerp(a.cover, b.cover, f));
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
