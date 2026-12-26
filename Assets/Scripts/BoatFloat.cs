using UnityEngine;

namespace FishingSim
{
    /// <summary>Bobs and tilts the boat on the same waves that the shader draws.</summary>
    public class BoatFloat : MonoBehaviour
    {
        [HideInInspector] public float lean;      // extra pitch while a fish pulls
        Vector3 origin;
        void Start() => origin = transform.position;
        void Update()
        {
            float f = WaterSurface.Height(origin + Vector3.forward * 2), b = WaterSurface.Height(origin - Vector3.forward * 2);
            float l = WaterSurface.Height(origin - Vector3.right * .8f), r = WaterSurface.Height(origin + Vector3.right * .8f);
            float pitch = Mathf.Atan2(b - f, 4) * Mathf.Rad2Deg + lean, roll = Mathf.Atan2(r - l, 1.6f) * Mathf.Rad2Deg;
            transform.position = Vector3.Lerp(transform.position, origin + Vector3.up * ((f + b + l + r) * .25f), Time.deltaTime * 4);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(pitch, 0, roll), Time.deltaTime * 3);
        }
    }
}
