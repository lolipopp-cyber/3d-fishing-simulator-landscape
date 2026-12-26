using UnityEngine;

namespace FishingSim
{
    public enum FishState { Menu, Ready, Charging, Casting, Waiting, Bite, Hooked, Landing, Result }

    /// <summary>Full loop: charge, cast, wait, strike, fight, land, sell.</summary>
    [DefaultExecutionOrder(-10)]
    public class FishingController : MonoBehaviour
    {
        public static FishingController Instance;
        public Animator fisher;
        public Transform fisherRig;
        public RodRig rod;
        public BoatFloat boat;
        public Camera cam;
        public Transform bobber, lure;
        public GameObject[] fishPrefabs;        // same order as GameData.Fish

        public FishState State { get; private set; } = FishState.Menu;
        public float Power { get; private set; }
        public float Tension { get; private set; }
        public float Distance { get; private set; }
        public float Stamina { get; private set; }
        public float FishSide { get; private set; }     // -1 left, +1 right
        public FishSpecies Species { get; private set; }
        public float Weight { get; private set; }
        public int Value { get; private set; }
        public bool NewRecord { get; private set; }
        public bool FirstCatch { get; private set; }

        // written by the HUD each frame
        [HideInInspector] public bool hold;
        [HideInInspector] public float steer;
        [HideInInspector] public bool blocked;      // a panel is open

        const string ReadyHint = "Tahan LEMPAR untuk mengatur tenaga, lalu lepas";
        const float Release = 1.02f;                // moment in Cast_Rod where the line leaves the tip
        float aim, turn, t, waitFor, castDistance, snapTimer, slackTimer, sidePhase, runTimer, nibble, chargeDir = 1, dangle;
        bool running, released, needRelease;
        Vector3 castFrom, castTo, fishPos, camPos, camLook;
        Quaternion fisherRest;
        GameObject fish;
        Animator fishAnim;
        Transform mouth;

        static SaveData Save => SaveData.Current;
        public float MaxCast => GameData.Rods[Save.gear[0]].value;

        void Awake()
        {
            Instance = this;
            fisherRest = fisherRig.localRotation;
            camPos = new Vector3(4.6f, 1.75f, 5.4f);
            camLook = new Vector3(-1.7f, 1.35f, -1.2f);
        }

        void Start() { Hang(); fisher.Play("Idle"); }

        public void Begin() { ToReady(); Hud.Instance.Prompt(ReadyHint); }

        void Set(FishState s) { State = s; t = 0; }
        void ToReady() { Set(FishState.Ready); needRelease = true; }

        void Hang()
        {
            rod.lineEnd = lure;
            rod.slack = 0;
            rod.tension = .04f;
            bobber.gameObject.SetActive(true);
            lure.gameObject.SetActive(true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (blocked) hold = false;
            if (needRelease) { if (hold) hold = false; else needRelease = false; }     // a held key never starts the next cast
            AudioHub.Instance.ReelVolume = AudioHub.Instance.DragVolume = 0;
            rod.reelSpeed = 0;
            float lean = 0;
            switch (State)
            {
                case FishState.Menu: Dangle(); break;
                case FishState.Ready:
                    Dangle();
                    Aim(dt);
                    if (hold) { Power = 0; chargeDir = 1; Set(FishState.Charging); }
                    break;
                case FishState.Charging:
                    Dangle();
                    Aim(dt);
                    Power += chargeDir * dt * .85f;
                    if (Power >= 1) { Power = 1; chargeDir = -1; }
                    if (Power <= 0) { Power = 0; chargeDir = 1; }
                    if (blocked) ToReady(); else if (!hold) Cast();
                    break;
                case FishState.Casting: UpdateCast(); break;
                case FishState.Waiting: UpdateWait(); break;
                case FishState.Bite: UpdateBite(); break;
                case FishState.Hooked: UpdateFight(dt); lean = Tension * 3.5f; break;
                case FishState.Landing: UpdateLanding(); break;
                case FishState.Result: Dangle(); break;
            }
            boat.lean = Mathf.Lerp(boat.lean, lean, dt * 3);
        }

        void LateUpdate()
        {
            float target = State == FishState.Hooked ? Mathf.Atan2(fishPos.x, fishPos.z) * Mathf.Rad2Deg * .8f : State == FishState.Result || State == FishState.Menu ? 0 : aim;
            turn = Mathf.LerpAngle(turn, target, Time.deltaTime * 5);
            fisherRig.localRotation = Quaternion.AngleAxis(turn, Vector3.up) * fisherRest;
            MoveCamera(Time.deltaTime);
            if (State == FishState.Result) ShowFish();
        }

        void Aim(float dt) => aim = Mathf.Clamp(aim + steer * 45 * dt, -34, 34);

        // ------------------------------------------------------------ idle tackle
        void Dangle()
        {
            dangle += Time.deltaTime;
            var tip = rod.Tip;
            var swing = new Vector3(Mathf.Sin(dangle * 1.7f) * .05f, 0, Mathf.Sin(dangle * 1.3f) * .05f);
            bobber.SetPositionAndRotation(tip + Vector3.down * .55f + swing, Quaternion.Euler(swing.z * 90, 0, -swing.x * 90));
            lure.SetPositionAndRotation(tip + Vector3.down * .78f + swing * 1.4f, Quaternion.Euler(-75, dangle * 20, 0));
        }

        // ------------------------------------------------------------ cast
        void Cast()
        {
            castDistance = Mathf.Lerp(8, MaxCast, Power);
            released = false;
            Set(FishState.Casting);
            fisher.CrossFadeInFixedTime("Cast_Rod", .12f);
            AudioHub.Instance.Play("cast", .8f);
            Hud.Instance.Prompt("");
        }

        void UpdateCast()
        {
            if (t < Release) { Dangle(); return; }
            if (!released)
            {
                released = true;
                castFrom = rod.Tip;
                castTo = Quaternion.Euler(0, aim, 0) * Vector3.forward * castDistance;
                rod.Whip(-45);
                rod.lineEnd = bobber;
                lure.gameObject.SetActive(false);
            }
            float f = Mathf.Clamp01((t - Release) / Mathf.Lerp(.9f, 1.7f, castDistance / 46));
            var p = Vector3.Lerp(castFrom, castTo, f);
            p.y = Mathf.Lerp(castFrom.y, WaterSurface.Height(castTo), f) + Mathf.Sin(f * Mathf.PI) * (2f + castDistance * .13f);
            bobber.position = p;
            bobber.Rotate(Vector3.right, 500 * Time.deltaTime);
            rod.slack = -.25f * Mathf.Sin(f * Mathf.PI);
            if (f < 1) return;
            Effects.Instance.Splash(castTo, .45f);
            AudioHub.Instance.Play("splash_small", .8f);
            waitFor = Random.Range(3.5f, 8.5f) / Mathf.Sqrt(GameData.Baits[Save.gear[2]].value);
            nibble = waitFor * .45f;
            Set(FishState.Waiting);
            needRelease = true;
            fisher.CrossFadeInFixedTime("Idle", .3f);
            Hud.Instance.Prompt($"Jarak {castDistance:0} m. Tunggu pelampung tenggelam");
        }

        void FloatBobber(float sink, float tilt)
        {
            var p = castTo;
            p.y = WaterSurface.Height(p) - sink;
            float tw = Mathf.Sin(Time.time * 1.7f) * 6;
            bobber.SetPositionAndRotation(p, Quaternion.Euler(tw + tilt, 0, tw * .7f));
        }

        void UpdateWait()
        {
            rod.slack = Mathf.Lerp(rod.slack, .75f, Time.deltaTime * 3);
            rod.tension = .03f;
            float s = 0;
            if (t > nibble && t < nibble + .35f) s = Mathf.Sin((t - nibble) / .35f * Mathf.PI) * .045f;
            else if (t >= nibble + .35f)
            {
                Effects.Instance.Ripple(castTo, .8f, 1);
                nibble = t + Random.Range(.8f, 1.8f);
            }
            FloatBobber(s, 0);
            if (hold) { Retrieve("Umpan digulung kembali"); return; }
            if (t < waitFor) return;
            Species = GameData.Pick(castDistance, Save.gear[2], DayNight.Instance.Phase);
            Set(FishState.Bite);
            Effects.Instance.Splash(castTo, .7f);
            AudioHub.Instance.Play("bite");
            Hud.Instance.Prompt("IKAN MENGGIGIT! Tekan TARIK sekarang!", true);
        }

        void UpdateBite()
        {
            FloatBobber(.13f + .05f * Mathf.Sin(t * 22), 18);
            rod.tension = .25f + .1f * Mathf.Sin(t * 20);
            if (hold) Hook();
            else if (t > 1.9f) Retrieve("Terlambat. Ikan lepas");
        }

        void Retrieve(string msg)
        {
            ToReady();
            Hang();
            fisher.CrossFadeInFixedTime("Idle", .3f);
            Hud.Instance.Toast(msg);
            Hud.Instance.Prompt(ReadyHint);
        }

        // ------------------------------------------------------------ fight
        void Hook()
        {
            float roll = Mathf.Pow(Random.value, Save.gear[2] == 3 ? 1.1f : 2.2f);
            Weight = Mathf.Lerp(Species.minKg, Species.maxKg, roll);
            Distance = castDistance;
            Tension = .35f;
            Stamina = 1;
            FishSide = snapTimer = slackTimer = 0;
            running = true;
            runTimer = 1.6f;
            sidePhase = Random.value * 6;
            fishPos = castTo;
            SpawnFish();
            fishAnim.Play("Struggle_Hooked");
            bobber.gameObject.SetActive(false);
            rod.lineEnd = mouth;
            Set(FishState.Hooked);
            fisher.CrossFadeInFixedTime("Reeling_Tension", .25f);
            AudioHub.Instance.Play("splash_big", .7f);
            Effects.Instance.Splash(fishPos, 1.1f);
            Hud.Instance.Prompt("Tahan GULUNG. Lepas saat bar merah. Arahkan joran melawan ikan");
        }

        void SpawnFish()
        {
            if (fish) Destroy(fish);
            fish = Instantiate(fishPrefabs[System.Array.IndexOf(GameData.Fish, Species)], fishPos, Quaternion.identity);
            fish.transform.localScale = Vector3.one * Mathf.Lerp(.72f, 1.18f, Mathf.Pow(Mathf.InverseLerp(Species.minKg, Species.maxKg, Weight), .4f));
            fishAnim = fish.GetComponent<Animator>();
            fishAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            mouth = new GameObject("Mouth").transform;
            mouth.SetParent(fish.transform, false);
        }

        void UpdateFight(float dt)
        {
            float strength = Mathf.Pow(GameData.Lines[Save.gear[1]].value, .62f);
            float kg = Mathf.InverseLerp(Species.minKg, Species.maxKg, Weight);
            runTimer -= dt;
            if (runTimer <= 0)
            {
                running = !running;
                runTimer = running ? Random.Range(1.2f, 2.6f) : Random.Range(1.3f, 2.4f) + (1 - Stamina) * 1.4f;
                if (running)
                {
                    sidePhase += Random.Range(1.5f, 3.5f);
                    Effects.Instance.Splash(fishPos, .5f + Species.power * .8f);
                    AudioHub.Instance.Play("splash_big", .35f + .4f * Species.power);
                }
            }
            sidePhase += dt * (running ? .9f : .35f);
            FishSide = Mathf.Lerp(FishSide, Mathf.Clamp(Mathf.Sin(sidePhase) * 1.5f, -1, 1), dt * 2.5f);
            float pull = Species.power * (.85f + .35f * kg) * (running ? 1 : .32f) * (.35f + .65f * Stamina);
            // steering against the fish takes load off the line
            float counter = Mathf.Abs(FishSide) > .2f ? -steer * Mathf.Sign(FishSide) : 0;
            pull *= counter > .1f ? .66f : counter < -.1f ? 1.22f : 1;

            float target;
            if (hold)
            {
                target = (.36f + pull * 1.25f) / strength;
                Distance -= dt * Mathf.Lerp(3.6f, .5f, Mathf.Clamp01(pull)) * (1.12f - .35f * Species.power);
                rod.reelSpeed = 1.9f;
                AudioHub.Instance.ReelVolume = .55f;
            }
            else
            {
                target = pull * .42f / strength;
                Distance += dt * pull * 2.3f;
                if (running) AudioHub.Instance.DragVolume = .5f * Mathf.Clamp01(pull * 1.4f);
            }
            Tension = Mathf.MoveTowards(Tension, target, dt * (hold ? .85f : 1.25f));
            Tension = Mathf.Clamp(Tension + Mathf.Sin(Time.time * 17) * pull * dt * .45f, 0, 1.05f);
            Stamina = Mathf.Max(0, Stamina - dt * Mathf.Lerp(.02f, .085f, Mathf.Clamp01(Tension)) * (1.35f - .75f * Species.power) * (counter > .1f ? 1.5f : 1));
            Distance = Mathf.Min(Distance, castDistance + 14);

            // fish motion
            var home = Quaternion.Euler(0, aim + FishSide * 24, 0) * Vector3.forward * Mathf.Max(Distance, 2.4f);
            fishPos = Vector3.Lerp(fishPos, home, dt * 2.2f);
            fishPos.y = 0;
            float depth = Mathf.Lerp(.55f, .10f, Mathf.InverseLerp(18, 3, Distance)) + (running ? .02f : .1f) + Species.length * .05f;
            var face = running ? fishPos.normalized + new Vector3(Mathf.Cos(sidePhase), 0, 0) * .9f : -fishPos.normalized;
            if (face.sqrMagnitude > .01f)
                fish.transform.rotation = Quaternion.Slerp(fish.transform.rotation, Quaternion.LookRotation(face) * Quaternion.Euler(running ? 0 : -14, 0, Mathf.Sin(Time.time * 6) * 16), dt * 3.5f);
            fish.transform.position = fishPos + Vector3.up * (WaterSurface.Height(fishPos) - depth) + fish.transform.forward * Species.length * .4f;
            fishAnim.speed = running ? 1.35f : .7f;
            if (Random.value < dt * (running ? 5 : 1.5f)) Effects.Instance.Ripple(fishPos, .8f + Species.length, .9f);
            if (running && Random.value < dt * 2.2f) Effects.Instance.Splash(fishPos, .25f + .4f * Species.power);

            rod.tension = Mathf.Clamp01(Tension);
            rod.slack = Mathf.Lerp(.35f, 0, Tension * 3);
            snapTimer = Tension >= .97f ? snapTimer + dt : Mathf.Max(0, snapTimer - dt * 2);
            slackTimer = Tension < .06f && running ? slackTimer + dt : Mathf.Max(0, slackTimer - dt);
            if (snapTimer > .55f) { AudioHub.Instance.Play("snap"); Lose("Senar putus! Lepas tombol saat bar merah"); }
            else if (slackTimer > 2.2f) Lose("Senar kendur. Ikan melepaskan kail");
            else if (Distance <= 2.6f) Land();
        }

        void Lose(string msg)
        {
            Retrieve(msg);          // moves the line off the fish before it is destroyed
            Destroy(fish);
            fish = null;
            AudioHub.Instance.Play("lost", .7f);
        }

        // ------------------------------------------------------------ catch
        void Land()
        {
            Set(FishState.Landing);
            int i = System.Array.IndexOf(GameData.Fish, Species);
            FirstCatch = Save.caught[i] == 0;
            NewRecord = Weight > Save.best[i];
            Value = Mathf.Max(5, Mathf.RoundToInt(Weight * Species.pricePerKg));
            Save.caught[i]++;
            Save.best[i] = Mathf.Max(Save.best[i], Weight);
            Save.coins += Value;
            Save.Store();
            Effects.Instance.Splash(fishPos, 1.5f);
            AudioHub.Instance.Play("splash_big");
            castFrom = fish.transform.position;
            rod.tension = .1f;
            Hud.Instance.Prompt("");
        }

        void UpdateLanding()
        {
            float f = Mathf.Clamp01(t / .85f);
            fish.transform.position = Vector3.Lerp(castFrom, new Vector3(.2f, 1.3f, 1.7f), f) + Vector3.up * Mathf.Sin(f * Mathf.PI) * 1.3f;
            fish.transform.Rotate(0, 160 * Time.deltaTime, 60 * Time.deltaTime);
            if (f < 1) return;
            Set(FishState.Result);
            Hang();
            fishAnim.CrossFadeInFixedTime("Swim", .2f);
            fishAnim.speed = .8f;
            fisher.CrossFadeInFixedTime("Catch_Celebrate", .25f);
            AudioHub.Instance.Play("catch");
            Hud.Instance.ShowResult();
        }

        /// <summary>Presents the catch beside the result card, scaled so every species fills the same space.</summary>
        void ShowFish()
        {
            bool ray = Species.id == "IkanPari";
            float len = Species.length * (ray ? 1.55f : 1.22f);
            var ct = cam.transform;
            var centre = ct.position + ct.forward * 2.35f - ct.right * .55f + ct.up * (.02f + .03f * Mathf.Sin(t * 1.4f));
            var rot = Quaternion.LookRotation(-ct.right, Vector3.up) * Quaternion.Euler(0, Mathf.Sin(t * .7f) * 38 - 8, 0);
            if (ray) rot *= Quaternion.Euler(12, 0, 48);
            var tr = fish.transform;
            tr.localScale = Vector3.Lerp(tr.localScale, Vector3.one * (1.15f / len), Time.deltaTime * 5);
            tr.rotation = Quaternion.Slerp(tr.rotation, rot, Time.deltaTime * 6);
            var want = centre + tr.forward * len * .5f * tr.localScale.x;
            tr.position = t < .8f ? Vector3.Lerp(tr.position, want, Time.deltaTime * 8) : want;
        }

        public void CloseResult()
        {
            if (State != FishState.Result) return;
            Destroy(fish);
            fish = null;
            AudioHub.Instance.Play("coin");
            fisher.CrossFadeInFixedTime("Idle", .3f);
            ToReady();
            Hud.Instance.Prompt(ReadyHint);
        }

        // ------------------------------------------------------------ camera
        void MoveCamera(float dt)
        {
            Vector3 p, l;
            float speed = 2.2f, fov = 52;
            var q = Quaternion.Euler(0, aim * .75f, 0);
            switch (State)
            {
                case FishState.Menu:
                    p = new Vector3(4.6f + Mathf.Sin(Time.time * .12f) * .5f, 1.75f, 5.4f); l = new Vector3(-1.7f, 1.35f, -1.2f); fov = 50; break;
                case FishState.Waiting: case FishState.Bite:
                    p = q * new Vector3(.95f, 2.55f, -2.5f); l = Vector3.Lerp(q * new Vector3(0, 1.0f, 6), castTo, .45f); fov = State == FishState.Bite ? 36 : 42; break;
                case FishState.Hooked:
                    p = q * new Vector3(1.15f, 2.65f, -2.9f); l = Vector3.Lerp(new Vector3(0, 1.25f, 2.5f), fishPos, .42f); fov = Mathf.Lerp(50, 43, Distance / 30); break;
                case FishState.Landing: case FishState.Result:
                    p = new Vector3(1.55f, 1.95f, 4.1f); l = new Vector3(.25f, 1.32f, 0); fov = 44; speed = 4; break;
                default:
                    p = q * new Vector3(1.15f, 2.75f, -3.5f); l = q * new Vector3(-.15f, 1.35f, 7); break;
            }
            camPos = Vector3.Lerp(camPos, p, dt * speed);
            camLook = Vector3.Lerp(camLook, l, dt * speed * 1.2f);
            cam.transform.position = camPos;
            cam.transform.LookAt(camLook);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, dt * speed);
        }
    }
}
