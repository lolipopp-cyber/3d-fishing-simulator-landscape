using System.Collections.Generic;
using UnityEngine;

namespace FishingSim
{
    /// <summary>Procedural sprites, splash particles, and ripple rings.</summary>
    [DefaultExecutionOrder(-40)]
    public class Effects : MonoBehaviour
    {
        public static Effects Instance;
        public Material particleMaterial;
        ParticleSystem drops, mist, rings;

        void Awake()
        {
            Instance = this;
            drops = Make("Drops", Disc(false), 1.7f, ParticleSystemRenderMode.Stretch);
            mist = Make("Mist", Disc(true), .25f, ParticleSystemRenderMode.Billboard);
            rings = Make("Rings", Ring(), 0, ParticleSystemRenderMode.HorizontalBillboard);
            var s = rings.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .15f, 1, 1));
        }

        ParticleSystem Make(string n, Texture2D tex, float gravity, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform);
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main;
            m.playOnAwake = false;
            m.gravityModifier = gravity;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 900;
            var e = p.emission; e.enabled = false;
            var sh = p.shape; sh.enabled = false;
            var c = p.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .5f), new GradientAlphaKey(0, 1) });
            c.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = mode;
            r.velocityScale = .035f;
            r.lengthScale = 1.2f;
            r.material = new Material(particleMaterial);
            r.material.SetTexture("_BaseMap", tex);
            p.Play();
            return p;
        }

        static Color Lit(float a)
        {
            float l = Mathf.Lerp(.95f, .30f, DayNight.Instance.NightAmount);
            return new Color(l, l, l, a);
        }

        public void Splash(Vector3 p, float power)
        {
            p.y = WaterSurface.Height(p) + .03f;
            for (int i = 0; i < (int)(16 + 46 * power); i++)
            {
                var d = Random.insideUnitCircle;
                drops.Emit(new ParticleSystem.EmitParams
                {
                    position = p + new Vector3(d.x, 0, d.y) * .1f * power,
                    velocity = new Vector3(d.x * 1.8f, Random.Range(1.4f, 4.2f), d.y * 1.8f) * Mathf.Sqrt(power),
                    startSize = Random.Range(.02f, .07f) * (.6f + power * .5f), startLifetime = Random.Range(.45f, .95f), startColor = Lit(.9f)
                }, 1);
            }
            for (int i = 0; i < (int)(5 + 8 * power); i++)
            {
                var d = Random.insideUnitCircle;
                mist.Emit(new ParticleSystem.EmitParams
                {
                    position = p + new Vector3(d.x, .1f, d.y) * .25f * power,
                    velocity = new Vector3(d.x * .5f, Random.Range(.4f, 1.3f) * power, d.y * .5f),
                    startSize = Random.Range(.25f, .7f) * power, startLifetime = Random.Range(.4f, .8f), startColor = Lit(.28f)
                }, 1);
            }
            for (int i = 0; i < 3; i++) Ripple(p, (1.1f + i * .8f) * (.6f + power), 1.0f + i * .5f);
        }

        /// <summary>Short burst of droplets thrown sideways by a moving hull.</summary>
        public void Spray(Vector3 p, Vector3 v, float power)
        {
            p.y = WaterSurface.Height(p) + .1f;
            for (int i = 0; i < 6; i++)
                drops.Emit(new ParticleSystem.EmitParams { position = p, velocity = v + new Vector3(Random.Range(-.6f, .6f), Random.Range(.8f, 2.6f) * (.5f + power), Random.Range(-.6f, .6f)), startSize = Random.Range(.02f, .06f), startLifetime = Random.Range(.4f, .8f), startColor = Lit(.8f) }, 1);
            mist.Emit(new ParticleSystem.EmitParams { position = p, velocity = v * .5f + Vector3.up * .7f, startSize = Random.Range(.4f, .9f) * (.5f + power), startLifetime = .7f, startColor = Lit(.22f) }, 1);
        }

        public void Ripple(Vector3 p, float size, float life)
        {
            p.y = WaterSurface.Height(p) + .035f;
            rings.Emit(new ParticleSystem.EmitParams { position = p, velocity = Vector3.zero, startSize = size, startLifetime = life, startColor = Lit(.45f) }, 1);
        }

        // ---------------------------------------------------------------- generated textures
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Texture2D Paint(int n, System.Func<float, float, float> alpha)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var c = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                c[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha((x + .5f) / n * 2 - 1, (y + .5f) / n * 2 - 1)));
            t.SetPixels(c);
            t.Apply();
            return t;
        }

        static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);
        static Texture2D Disc(bool soft) => Paint(64, (x, y) => soft ? Mathf.Pow(Mathf.Clamp01(1 - Len(x, y)), 1.6f) : (1 - Len(x, y)) * 4);
        static Texture2D Ring() => Paint(128, (x, y) => Mathf.Exp(-Mathf.Pow((Len(x, y) - .85f) / .045f, 2)) + .4f * Mathf.Exp(-Mathf.Pow((Len(x, y) - .62f) / .04f, 2)));

        /// <summary>Nine-sliced rounded rectangle, or only its outline.</summary>
        public static Sprite Rounded(int radius, float outline = 0)
        {
            string k = radius + "/" + outline;
            if (cache.TryGetValue(k, out var s) && s) return s;
            int n = radius * 2 + 4;
            float inner = n / 2f - radius;
            var t = Paint(n, (x, y) =>
            {
                float px = Mathf.Max(Mathf.Abs(x) * n / 2 - inner, 0), py = Mathf.Max(Mathf.Abs(y) * n / 2 - inner, 0);
                float d = radius - Len(px, py);
                return outline > 0 ? Mathf.Min(d + .5f, outline - d + .5f) : d + .5f;
            });
            return cache[k] = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, Vector4.one * (radius + 1));
        }

        public static Sprite Circle(float inner = 0)
        {
            string k = "c" + inner;
            if (cache.TryGetValue(k, out var s) && s) return s;
            var t = Paint(256, (x, y) => Mathf.Min((.985f - Len(x, y)) * 90, inner > 0 ? (Len(x, y) - inner) * 90 : 1));
            return cache[k] = Sprite.Create(t, new Rect(0, 0, 256, 256), Vector2.one / 2);
        }

        /// <summary>Fades from opaque at one edge to clear at the other: 0 top, 1 bottom, 2 left, 3 right.</summary>
        public static Sprite Fade(int edge)
        {
            string k = "g" + edge;
            if (cache.TryGetValue(k, out var s) && s) return s;
            var t = Paint(64, (x, y) => { float d = edge == 0 ? y : edge == 1 ? -y : edge == 2 ? -x : x; d = d * .5f + .5f; return d * d * (3 - 2 * d); });
            return cache[k] = Sprite.Create(t, new Rect(0, 0, 64, 64), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Line icon from Resources/UI, or a fish portrait from Resources/Icons.</summary>
        public static Sprite Icon(string name, string folder = "UI/")
        {
            string k = folder + name;
            if (cache.TryGetValue(k, out var s) && s) return s;
            var t = Resources.Load<Texture2D>(k);
            return cache[k] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }

        public static Sprite Triangle()
        {
            if (cache.TryGetValue("tri", out var s) && s) return s;
            var t = Paint(128, (x, y) => Mathf.Min((x + .55f) * 40, (.62f - x - Mathf.Abs(y) * 1.35f) * 30));
            return cache["tri"] = Sprite.Create(t, new Rect(0, 0, 128, 128), Vector2.one / 2);
        }
    }
}
