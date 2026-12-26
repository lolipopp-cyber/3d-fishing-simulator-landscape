using UnityEngine;

namespace FishingSim
{
    /// <summary>Lets a buoy ride the waves.</summary>
    public class Bobbing : MonoBehaviour
    {
        Vector3 home;
        Quaternion rest;
        void Awake() { home = transform.position; rest = transform.rotation; }
        void Update()
        {
            float h = WaterSurface.Height(home);
            transform.position = home + Vector3.up * h;
            transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f + home.x) * 5, 0, Mathf.Sin(Time.time * .9f + home.z) * 5) * rest;
        }
    }
}
