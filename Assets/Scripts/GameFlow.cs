using UnityEngine;

namespace FishingSim
{
    public enum Mode { Menu, Walk, Drive, Fish }

    /// <summary>An action offered where the player stands.</summary>
    public struct Offer
    {
        public string label, icon;
        public System.Action act;
        public Offer(string l, string i, System.Action a) { label = l; icon = i; act = a; }
        public bool Valid => act != null;
    }

    /// <summary>Owns the mode, moves the player between shore, helm, and rod, and decides which actions are on offer.</summary>
    [DefaultExecutionOrder(-15)]
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance;
        public PlayerWalker player;
        public BoatController boat;
        public Transform marketSpot, shopSpot, fuelSpot, marketView, shopView;
        public Animator vendor, keeper;

        public Mode Mode { get; private set; } = Mode.Menu;
        public Offer Main { get; private set; }      // large button
        public Offer Side { get; private set; }      // small button above it
        [HideInInspector] public Vector2 stick;      // written by the HUD
        bool busy;
        float autosave;

        static readonly Vector3 PierSpot = new Vector3(-2.2f, .84f, .2f);
        static FishingController Fishing => FishingController.Instance;

        void Awake() { Instance = this; Application.targetFrameRate = 60; }
        void Start() { player.PutAshore(PierSpot, 205); }
        void OnApplicationPause(bool p) { if (p) SaveData.Current.Store(); }
        void OnApplicationQuit() => SaveData.Current.Store();

        public void StartGame()
        {
            Mode = Mode.Walk;
            CameraRig.Instance.Face(180);
            var s = SaveData.Current;
            Hud.Instance.Prompt(s.box.Count > 0 ? "Bawa ikan ke Pasar Ikan, atau naik perahu untuk melaut" : "Dekati perahu lalu naik untuk melaut");
        }

        void Update()
        {
            bool open = Hud.Instance.PanelOpen;
            player.input = Mode == Mode.Walk && !open ? stick : Vector2.zero;
            boat.throttle = Mode == Mode.Drive && !open && !busy ? stick.y : 0;
            boat.steer = Mode == Mode.Drive && !open && !busy ? stick.x : 0;
            Main = Side = default;
            if (!open && !busy) Offers();
            autosave += Time.deltaTime;
            if (autosave > 30) { autosave = 0; SaveData.Current.Store(); }
        }

        static bool Near(Vector3 a, Vector3 b, float r) => new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude < r * r;

        void Offers()
        {
            var p = player.transform.position;
            switch (Mode)
            {
                case Mode.Walk:
                    if (Near(p, new Vector3(-1.7f, 0, 0), 2.6f)) Main = new Offer("Naik perahu", "boat", Board);
                    else if (Near(p, marketSpot.position, 2.4f)) Main = new Offer("Timbang ikan", "scale", () => Trade(vendor, marketView, Hud.Instance.OpenMarket));
                    else if (Near(p, shopSpot.position, 2.8f)) Main = new Offer("Belanja", "store", () => Trade(keeper, shopView, Hud.Instance.OpenShop));
                    else if (Near(p, fuelSpot.position, 2.2f)) Main = new Offer("Isi bensin", "fuel", Refuel);
                    break;
                case Mode.Drive:
                    if (Mathf.Abs(boat.Speed) < 1.6f) Main = new Offer("Memancing", "rod", StartFishing);
                    if (boat.Moored) Side = new Offer("Turun", "walk", () => Leave());
                    else if (boat.BerthDistance < 11 && Mathf.Abs(boat.Speed) < 4.5f) Side = new Offer("Bersandar", "anchor", Dock);
                    break;
                case Mode.Fish:
                    if (Fishing.CanLeave) Side = new Offer("Kemudi", "wheel", ToHelm);
                    break;
            }
        }

        // ------------------------------------------------------------ shore and boat
        void Board()
        {
            AudioHub.Instance.Play("board", .7f);
            ToHelm();
            Hud.Instance.Prompt("Dorong tuas untuk melaju. Ikuti kompas ke zona ikan");
        }

        void ToHelm()
        {
            if (Mode == Mode.Fish) Fishing.End();
            Mode = Mode.Drive;
            boat.anchored = false;
            player.PutAboard(boat.transform, boat.driveSpots[boat.Hull]);
            player.rod.Show(false);
            player.Play(boat.Hull == 0 ? "Drive_Tiller" : "Drive_Wheel");
        }

        void StartFishing()
        {
            boat.anchored = true;
            Mode = Mode.Fish;
            Fishing.Begin();
        }

        void Dock()
        {
            busy = true;
            boat.Moor(() => { busy = false; Leave(); });
        }

        void Leave()
        {
            Mode = Mode.Walk;
            boat.anchored = true;
            player.PutAshore(PierSpot, 180);
            CameraRig.Instance.Face(180);
            AudioHub.Instance.Play("board", .6f);
            SaveData.Current.Store();
            var s = SaveData.Current;
            Hud.Instance.Prompt(s.box.Count > 0 ? $"Boks es berisi {Hud.Kg(s.BoxKg)}. Bawa ke Pasar Ikan" : "");
        }

        void LateUpdate()
        {
            // the first push on the throttle unties the boat
            if (Mode == Mode.Drive && boat.Moored && !busy && Mathf.Abs(boat.throttle) > .1f) { boat.CastOff(); Hud.Instance.Prompt(""); }
        }

        // ------------------------------------------------------------ trade
        void Trade(Animator who, Transform view, System.Action open)
        {
            who.CrossFadeInFixedTime("Talk", .3f);
            CameraRig.Instance.Focus(view);
            player.animator.gameObject.SetActive(false);     // keeps the counter in clear view
            Hud.Instance.Prompt("");
            open();
        }

        public void TradeClosed()
        {
            vendor.CrossFadeInFixedTime("Stand", .4f);
            keeper.CrossFadeInFixedTime("Stand", .4f);
            CameraRig.Instance.Focus(null);
            player.animator.gameObject.SetActive(true);
            player.Refresh();
        }

        void Refuel()
        {
            var s = SaveData.Current;
            if (s.TankSize - s.fuel < .1f) { Hud.Instance.Toast("Tangki sudah penuh"); return; }
            float money = s.money, l = s.Refuel();
            if (l <= 0) { Hud.Instance.Toast("Uang tidak cukup untuk bensin"); return; }
            AudioHub.Instance.Play("fuel", .8f);
            Hud.Instance.Toast($"Bensin +{l:0.0} L untuk {Hud.Money(money - s.money)}".Replace('.', ','));
        }

        public void NewBoat()
        {
            boat.Refit();
            SaveData.Current.fuel = Mathf.Max(SaveData.Current.fuel, 20);
        }
    }
}
