using UnityEngine;

namespace FishingSim
{
    /// <summary>Scrolling echogram. Echoes are drawn at slant range, so passing over a school draws the usual arch.</summary>
    public class Sonar
    {
        public const int W = 150, H = 84;
        public readonly Texture2D texture = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "Sonar" };
        public float Depth { get; private set; }
        public float Range { get; private set; } = 10;
        public float Scroll => head / (float)W;

        const float Beam = 13;
        readonly Color32[] column = new Color32[H];
        readonly float[] echo = new float[H];
        float timer;
        int head;

        public Sonar()
        {
            var c = new Color32[W * H];
            for (int i = 0; i < c.Length; i++) c[i] = Tone(0);
            texture.SetPixels32(c);
            texture.Apply();
        }

        static Color32 Tone(float e)
        {
            // deep blue, cyan, yellow, red: weak to strong
            var a = new Color(.012f, .055f, .085f);
            Color c = e < .35f ? Color.Lerp(a, new Color(.05f, .45f, .55f), e / .35f) : e < .7f ? Color.Lerp(new Color(.05f, .45f, .55f), new Color(1f, .80f, .28f), (e - .35f) / .35f) : Color.Lerp(new Color(1f, .80f, .28f), new Color(.96f, .32f, .18f), (e - .7f) / .3f);
            return c;
        }

        public static float Bottom(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, .1f, p.z), Vector3.down, out var h, 60, 1, QueryTriggerInteraction.Ignore)) return -h.point.y;
            return 46 + 9 * Mathf.PerlinNoise(p.x * .021f, p.z * .021f);
        }

        public bool Tick(Vector3 p, float dt)
        {
            timer += dt;
            if (timer < .085f) return false;
            timer = 0;
            Depth = Bottom(p);
            float want = Depth < 8 ? 10 : Depth < 17 ? 20 : 60;
            Range = Mathf.Lerp(Range, want, .08f);
            for (int y = 0; y < H; y++)
            {
                float d = y / (float)H * Range;
                float e = Mathf.Pow(Random.value, 7) * .28f + (d < Range * .035f ? .55f : 0);
                float under = d - Depth;
                if (under > 0) e = Mathf.Max(e, Mathf.Clamp01(1.05f - under / (Range * .20f)) * (.85f + .15f * Random.value));
                echo[y] = e;
            }
            foreach (var s in FishSchools.Instance.all)
            {
                float flat = new Vector2(s.pos.x - p.x, s.pos.z - p.z).magnitude;
                if (flat > Beam) continue;
                float size = Mathf.Clamp(s.species.length, .5f, 2.2f), strength = Mathf.Cos(flat / Beam * Mathf.PI / 2);
                for (int i = 0; i < Mathf.Min(s.count, 4); i++)
                {
                    float real = Mathf.Min(-s.pos.y + (i - 1.5f) * Range * .045f, Depth - Range * .04f);
                    float slant = Mathf.Sqrt(real * real + flat * flat * .30f);
                    int y0 = (int)(slant / Range * H), half = 1 + (int)(size * 1.4f);
                    for (int y = y0 - half; y <= y0 + half; y++) if (y >= 0 && y < H) echo[y] = Mathf.Max(echo[y], strength * (1.02f - Mathf.Abs(y - y0) / (half + 1f)) * (.72f + .2f * size));
                }
            }
            for (int y = 0; y < H; y++) column[H - 1 - y] = Tone(Mathf.Clamp01(echo[y]));
            texture.SetPixels32(head, 0, 1, H, column);
            texture.Apply(false);
            head = (head + 1) % W;
            return true;
        }
    }
}
