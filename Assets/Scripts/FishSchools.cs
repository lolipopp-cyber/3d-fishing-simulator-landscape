using System.Collections.Generic;
using UnityEngine;

namespace FishingSim
{
    public class School
    {
        public FishSpecies species;
        public int zone;
        public Vector3 pos, goal;       // y is the depth shown on the sonar, negative
        public float until;
        public int count;
        public Transform[] bodies;
    }

    /// <summary>Schools that wander inside each zone. The sonar reads them and bites come faster near them.</summary>
    [DefaultExecutionOrder(-8)]
    public class FishSchools : MonoBehaviour
    {
        public static FishSchools Instance;
        public GameObject[] prefabs;            // same order as GameData.Fish
        public readonly List<School> all = new List<School>();

        void Awake() => Instance = this;

        void Start()
        {
            for (int z = 0; z < GameData.Zones.Length; z++) for (int i = 0; i < 5; i++) { var s = new School { zone = z }; all.Add(s); Refill(s); }
        }

        static Vector3 Point(int z)
        {
            var q = GameData.Zones[z];
            for (int i = 0; i < 40; i++)
            {
                var c = q.centre + Random.insideUnitCircle * q.radius * .85f;
                if (z == 0 && (c.y < 2 || (c.x < 2.5f && c.y < 6))) continue;       // keep clear of the pier and beach
                return new Vector3(c.x, 0, c.y);
            }
            return new Vector3(q.centre.x, 0, q.centre.y);
        }

        void Refill(School s)
        {
            Hide(s);
            float total = 0;
            var phase = DayNight.Instance.Phase;
            foreach (var f in GameData.Fish) total += GameData.Weight(f, s.zone, 2, phase);
            float r = Random.value * total;
            s.species = GameData.Fish[0];
            foreach (var f in GameData.Fish)
            {
                float w = GameData.Weight(f, s.zone, 2, phase);
                if (w <= 0) continue;
                s.species = f;
                if (r <= w) break;
                r -= w;
            }
            s.pos = Point(s.zone);
            s.pos.y = -GameData.Zones[s.zone].depth * Random.Range(.35f, .8f);
            s.goal = Point(s.zone);
            s.count = s.species.rarity == Rarity.Legenda ? 1 : s.species.rarity == Rarity.Epik ? 3 : 6;
            s.until = Time.time + Random.Range(100, 220);
        }

        public School Nearest(Vector3 p, out float distance)
        {
            School best = null;
            distance = float.MaxValue;
            foreach (var s in all)
            {
                float d = new Vector2(s.pos.x - p.x, s.pos.z - p.z).magnitude;
                if (d < distance) { distance = d; best = s; }
            }
            return best;
        }

        void Hide(School s)
        {
            if (s.bodies == null) return;
            foreach (var b in s.bodies) if (b) Destroy(b.gameObject);
            s.bodies = null;
        }

        void Update()
        {
            var eye = CameraRig.Instance.cam.transform.position;
            foreach (var s in all)
            {
                float depth = s.pos.y;
                var to = s.goal - s.pos;
                to.y = 0;
                if (to.magnitude < 2) s.goal = Point(s.zone);
                s.pos += to.normalized * Time.deltaTime * .55f;
                s.pos.y = depth;
                float d = new Vector2(s.pos.x - eye.x, s.pos.z - eye.z).magnitude;
                if (Time.time > s.until && d > 45) Refill(s);
                if (d < 38 && s.bodies == null) Show(s); else if (d > 50) Hide(s);
                if (s.bodies != null) Swim(s, to.normalized);
            }
        }

        void Show(School s)
        {
            s.bodies = new Transform[s.count];
            var p = prefabs[GameData.IndexOf(s.species)];
            for (int i = 0; i < s.count; i++)
            {
                s.bodies[i] = Instantiate(p, transform).transform;
                s.bodies[i].localScale = Vector3.one * Random.Range(.65f, 1f);
            }
        }

        void Swim(School s, Vector3 dir)
        {
            float len = s.species.length;
            for (int i = 0; i < s.bodies.Length; i++)
            {
                float a = i * 2.4f + Time.time * .45f / (1 + len * .4f) * (i % 2 == 0 ? 1 : -1), r = (1.1f + .45f * i) * (.7f + len * .7f);
                var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                // drawn shallow enough to be seen through the surface
                s.bodies[i].position = new Vector3(s.pos.x, -.75f - .12f * i - len * .25f, s.pos.z) + o * r;
                s.bodies[i].rotation = Quaternion.LookRotation(new Vector3(-o.z, 0, o.x) * (i % 2 == 0 ? 1 : -1) + dir * .4f);
            }
        }
    }
}
