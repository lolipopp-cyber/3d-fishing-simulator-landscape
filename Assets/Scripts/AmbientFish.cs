using UnityEngine;

namespace FishingSim
{
    /// <summary>Slow schools near the boat so the water never looks empty.</summary>
    public class AmbientFish : MonoBehaviour
    {
        public GameObject[] prefabs;
        Transform[] fish;
        Vector4[] path;     // centre x, centre z, radius, phase

        void Start()
        {
            fish = new Transform[9];
            path = new Vector4[9];
            for (int i = 0; i < fish.Length; i++)
            {
                fish[i] = Instantiate(prefabs[i % prefabs.Length], transform).transform;
                fish[i].localScale = Vector3.one * Random.Range(.6f, .95f);
                path[i] = new Vector4(Random.Range(5f, 9f), Random.Range(3.5f, 9f), Random.Range(1.6f, 3.6f), Random.value * 6.28f);
            }
        }

        void Update()
        {
            for (int i = 0; i < fish.Length; i++)
            {
                float dir = i % 2 == 0 ? 1 : -1, r = path[i].z;
                float a = path[i].w + Time.time * .5f / r * dir;
                var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                fish[i].position = new Vector3(path[i].x, -.55f - i * .05f, path[i].y) + o * r;
                fish[i].rotation = Quaternion.LookRotation(new Vector3(-o.z, 0, o.x) * dir);
            }
        }
    }
}
