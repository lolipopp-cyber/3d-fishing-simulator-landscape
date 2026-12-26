using UnityEngine;

namespace FishingSim
{
    /// <summary>Drives and floats the player's boat. Position is flat; waves only tilt and lift it.</summary>
    [DefaultExecutionOrder(-12)]
    public class BoatController : MonoBehaviour
    {
        public static BoatController Instance;
        public GameObject[] hulls;              // index matches GameData.All[GameData.Boat]
        public GameObject mooring;
        public Vector3[] fishSpots, driveSpots; // local standing points per hull
        public Vector3[] halfSize;              // collision box per hull
        public float[] sternZ;

        [HideInInspector] public float lean;            // extra pitch while a fish pulls
        [HideInInspector] public float throttle, steer; // -1..1, written by GameFlow
        [HideInInspector] public bool anchored = true;

        public float Speed { get; private set; }
        public float Heading { get; private set; }
        public bool Rowing => SaveData.Current.fuel <= 0;
        public int Hull => SaveData.Current.gear[GameData.Boat];
        public float MaxSpeed => GameData.All[GameData.Boat][Hull].value;
        public Vector3 Berth => new Vector3(Hull == 0 ? 0 : .2f, 0, 0);
        public Vector3 Flat => new Vector3(pos.x, 0, pos.z);
        public float BerthDistance => Vector3.Distance(Flat, Berth);
        public bool Moored { get; private set; } = true;
        public const int Obstacles = 1;         // Default layer

        Vector3 pos, drift, moorFrom;
        float turn, moorT = -1, moorHeading, bump, warned;
        System.Action onMoored;
        Wake wake;

        void Awake()
        {
            Instance = this;
            wake = GetComponentInChildren<Wake>();
            Refit();
            pos = Berth;
        }

        /// <summary>Shows the owned hull. Called again after buying a new boat.</summary>
        public void Refit()
        {
            for (int i = 0; i < hulls.Length; i++) hulls[i].SetActive(i == Hull);
            if (Moored) pos = Berth;
        }

        Quaternion Yaw => Quaternion.Euler(0, Heading, 0);
        bool Blocked(Vector3 p, float h) => Physics.CheckBox(p + Vector3.up * .15f, halfSize[Hull], Quaternion.Euler(0, h, 0), Obstacles, QueryTriggerInteraction.Ignore);

        public void CastOff() { Moored = false; anchored = false; if (mooring) mooring.SetActive(false); }

        /// <summary>Glides back to the pier, then reports.</summary>
        public void Moor(System.Action done)
        {
            if (moorT >= 0) return;
            moorT = 0;
            moorFrom = pos;
            moorHeading = Heading;
            onMoored = done;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bump = Mathf.Max(0, bump - dt);
            if (moorT >= 0) Berthing(dt); else Drive(dt);
            Float(dt);
            var a = AudioHub.Instance;
            float load = Mathf.Abs(Speed) / MaxSpeed;
            bool engine = !anchored && !Rowing;
            a.EngineVolume = engine ? .22f + .35f * Mathf.Abs(throttle) : 0;
            a.EnginePitch = Mathf.Lerp(Hull == 0 ? .85f : .70f, Hull == 0 ? 2.0f : 1.7f, load * .6f + Mathf.Abs(throttle) * .4f);
            a.WashVolume = Mathf.Clamp01(load) * .5f;
            wake.Step(transform.TransformPoint(0, 0, sternZ[Hull]), Yaw * Vector3.forward, Speed, halfSize[Hull].x);
        }

        void Berthing(float dt)
        {
            moorT += dt / 1.6f;
            float f = Mathf.SmoothStep(0, 1, moorT);
            pos = Vector3.Lerp(moorFrom, Berth, f);
            Heading = Mathf.LerpAngle(moorHeading, 0, f);
            Speed = Mathf.MoveTowards(Speed, 0, dt * 6);
            if (moorT < 1) return;
            moorT = -1;
            pos = Berth;
            Heading = Speed = 0;
            drift = Vector3.zero;
            Moored = anchored = true;
            if (mooring) mooring.SetActive(true);
            onMoored?.Invoke();
        }

        void Drive(float dt)
        {
            var s = SaveData.Current;
            float gas = anchored ? 0 : throttle;
            float top = Rowing ? 1.5f : MaxSpeed;
            float want = gas >= 0 ? gas * top : gas * top * .35f;
            Speed = Mathf.MoveTowards(Speed, want, dt * (Mathf.Abs(want) > Mathf.Abs(Speed) ? top * .42f : top * .48f + (anchored ? 2.5f : 0)));
            if (!Rowing && gas != 0)
            {
                s.fuel = Mathf.Max(0, s.fuel - GameData.Burn[Hull] * Mathf.Abs(gas) * dt);
                if (s.fuel <= 0) Hud.Instance.Toast("Bensin habis. Dayung perahu ke dermaga");
            }
            float grip = Mathf.Clamp01(Mathf.Abs(Speed) / 2.2f) * Mathf.Sign(Speed == 0 ? 1 : Speed);
            float rate = Mathf.Lerp(58, 34, Mathf.Abs(Speed) / MaxSpeed);
            turn = Mathf.Lerp(turn, anchored ? 0 : steer * grip * rate, dt * 3);
            var fwd = Yaw * Vector3.forward;
            drift = Vector3.Lerp(drift, fwd * Speed, dt * (Speed > 4 ? 1.8f : 3.5f));      // hull slides a little in fast turns

            var next = pos + drift * dt;
            float nextH = Heading + turn * dt;
            bool stuck = Blocked(pos, Heading);
            if (!stuck && Blocked(next, nextH))
            {
                if (bump <= 0 && Mathf.Abs(Speed) > 1)
                {
                    AudioHub.Instance.Play("board", Mathf.Clamp01(Mathf.Abs(Speed) / 5));
                    CameraRig.Instance.Shake(Mathf.Abs(Speed) * .02f);
                }
                bump = .4f;
                Speed *= -.25f;
                drift *= -.3f;
                turn = 0;
                return;
            }
            if (new Vector2(next.x, next.z - 30).magnitude > 240)
            {
                if (Time.time > warned) { warned = Time.time + 4; Hud.Instance.Toast("Batas perairan. Putar balik"); }
                Speed = Mathf.MoveTowards(Speed, 0, dt * 20);
                drift = (new Vector3(0, 0, 30) - pos).normalized * 1.5f;
                next = pos + drift * dt;
            }
            pos = next;
            Heading = nextH;
            if (Speed > 5 && Random.value < dt * Speed * .8f)      // spray off the bow
            {
                var side = Yaw * Vector3.right * (Random.value < .5f ? -1 : 1) * halfSize[Hull].x * .8f;
                Effects.Instance.Spray(pos + fwd * halfSize[Hull].z * .55f + side, side.normalized * 2.2f + fwd * Speed * .4f, Speed / 13f);
            }
        }

        void Float(float dt)
        {
            Vector3 f = Yaw * Vector3.forward * 2, r = Yaw * Vector3.right * .9f;
            float hf = WaterSurface.Height(pos + f), hb = WaterSurface.Height(pos - f), hl = WaterSurface.Height(pos - r), hr = WaterSurface.Height(pos + r);
            float plane = Mathf.Clamp01(Mathf.Abs(Speed) / 11);
            float pitch = Mathf.Atan2(hb - hf, 4) * Mathf.Rad2Deg + lean - plane * 5.5f, roll = Mathf.Atan2(hr - hl, 1.8f) * Mathf.Rad2Deg - turn * plane * .22f;
            var p = pos + Vector3.up * ((hf + hb + hl + hr) * .25f + plane * .10f);
            p.y = Mathf.Lerp(transform.position.y, p.y, dt * 5);
            transform.position = p;
            var tilt = Quaternion.Slerp(Quaternion.Inverse(Quaternion.Euler(0, lastYaw, 0)) * transform.rotation, Quaternion.Euler(pitch, 0, roll), dt * 3.5f);
            transform.rotation = Yaw * tilt;
            lastYaw = Heading;
        }
        float lastYaw;
    }
}
