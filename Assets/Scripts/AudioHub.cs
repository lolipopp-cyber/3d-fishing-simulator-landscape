using System.Collections.Generic;
using UnityEngine;

namespace FishingSim
{
    /// <summary>Ambience beds that follow the clock, reel loops, and one-shot effects.</summary>
    [DefaultExecutionOrder(-30)]
    public class AudioHub : MonoBehaviour
    {
        public static AudioHub Instance;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource sea, gulls, night, reel, drag, shot;
        public float ReelVolume { get; set; }
        public float DragVolume { get; set; }

        AudioClip Clip(string n) => clips.TryGetValue(n, out var c) ? c : clips[n] = Resources.Load<AudioClip>("Audio/" + n);

        AudioSource Loop(string n)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = Clip(n);
            s.loop = true;
            s.volume = 0;
            s.Play();
            return s;
        }

        void Awake()
        {
            Instance = this;
            sea = Loop("ambience_sea");
            gulls = Loop("ambience_gulls");
            night = Loop("ambience_night");
            reel = Loop("reel_loop");
            drag = Loop("drag_loop");
            shot = gameObject.AddComponent<AudioSource>();
        }

        public void Play(string n, float volume = 1) => shot.PlayOneShot(Clip(n), volume);

        void Update()
        {
            AudioListener.volume = SaveData.Current.volume;
            float n = DayNight.Instance.NightAmount, k = Time.deltaTime * 2, q = Time.deltaTime * 14;
            sea.volume = Mathf.Lerp(sea.volume, .55f, k);
            gulls.volume = Mathf.Lerp(gulls.volume, .45f * (1 - n), k);
            night.volume = Mathf.Lerp(night.volume, .5f * n, k);
            reel.volume = Mathf.Lerp(reel.volume, ReelVolume, q);
            drag.volume = Mathf.Lerp(drag.volume, DragVolume, q);
        }
    }
}
