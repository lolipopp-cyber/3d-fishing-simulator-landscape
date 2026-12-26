using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using static FishingSim.UiKit;

namespace FishingSim
{
    /// <summary>In-game overlay: clock, purse, compass, stick, context actions, helm gauges, sonar, and the line-tension readout.
    /// Panels live in Hud.Panels.cs. The HUD only displays state and forwards input.</summary>
    [DefaultExecutionOrder(-20)]
    public partial class Hud : MonoBehaviour
    {
        public static Hud Instance;
        static readonly CultureInfo Id = CultureInfo.InvariantCulture;

        RectTransform safe;
        Rect lastSafe;
        GameObject hud, helm, sonarBox, fight, baitChip;
        Text clock, day, money, zone, prompt, toast, speed, fuelText, depth, schoolText, fishName, fishMeta, mainLabel, sideLabel, baitLabel, boxText;
        Image dayIcon, fuelBar, staminaBar, mainIcon, mainFill, mainRing, sideIcon, sideDot, schoolArrow, toastIcon;
        RectTransform strip;
        RawImage sonarImage;
        CanvasGroup promptGroup, toastGroup, mainGroup, sideGroup;
        Press main, side;
        Stick stick;
        Sonar sonar;
        readonly RectTransform[] ticks = new RectTransform[24];
        RectTransform[] marks;
        CanvasGroup[] markGroups;
        float shownMoney, toastTime, promptTime, slow;
        bool promptOn;

        static FishingController F => FishingController.Instance;
        static GameFlow G => GameFlow.Instance;
        static BoatController B => BoatController.Instance;

        void Awake()
        {
            Instance = this;
            var c = gameObject.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 10;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = .6f;
            gameObject.AddComponent<GraphicRaycaster>();
            sonar = new Sonar();
            shownMoney = SaveData.Current.money;
            Build();
        }

        void Build()
        {
            var look = Fill(Node("Look", transform)).gameObject.AddComponent<Image>();
            look.color = Color.clear;
            look.raycastTarget = true;
            look.gameObject.AddComponent<LookArea>();
            safe = Fill(Node("Safe", transform));
            BuildHud();
            BuildPanels();
            BuildToast();
            hud.SetActive(false);
        }

        // ------------------------------------------------------------ formatting
        public static string Money(float v)
        {
            bool cents = Mathf.Abs(v - Mathf.Round(v)) > .004f && v < 1000;
            var s = v.ToString(cents ? "N2" : "N0", Id);
            return "$" + s.Replace(',', '_').Replace('.', ',').Replace('_', '.');
        }
        public static string Kg(float v) => v.ToString(v < 100 ? "0.00" : "0.0", Id).Replace('.', ',') + " kg";
        static string Num(float v, string f = "0.0") => v.ToString(f, Id).Replace('.', ',');

        // ------------------------------------------------------------ layout
        void BuildHud()
        {
            hud = Fill(Node("HUD", safe)).gameObject;
            hud.AddComponent<Canvas>();             // own canvas: per-frame changes never rebuild the panels
            hud.AddComponent<GraphicRaycaster>();
            var h = hud.transform;
            var shade = Img(h, Effects.Fade(0), new Color(0, .03f, .05f, .50f), TC, 0, 0, 0, 190, "Shade").rectTransform;
            shade.anchorMin = new Vector2(0, 1);
            shade.anchorMax = Vector2.one;
            shade.offsetMin = new Vector2(-200, -190);
            shade.offsetMax = new Vector2(200, 60);

            // clock and purse, bare text on the shade
            dayIcon = Icon(h, "sunrise", Gold, TL, 44, -36, 46);
            clock = Label(h, "06:40", 42, White, TL, 104, -32, 150, 54, TextAnchor.MiddleLeft, true, true);
            day = Label(h, "Pagi, hari 1", 24, White, TL, 234, -34, 230, 54, TextAnchor.MiddleLeft, false, true);
            var skip = Img(h, null, Color.clear, TL, 30, -22, 420, 74, "Skip time");
            Hit(skip, () => { DayNight.Instance.SkipPhase(); Toast("Waktu dimajukan ke " + DayNight.Instance.Phase.ToString().ToLower(), "clock"); });
            Icon(h, "coin", Mint, TL, 46, -98, 40);
            money = Label(h, "$0", 34, White, TL, 104, -94, 300, 48, TextAnchor.MiddleLeft, true, true);

            BuildCompass(h);
            float x = -34;
            foreach (var (icon, act) in new (string, System.Action)[] { ("gear", OpenSettings), ("book", OpenBook), ("bag", OpenBag) })
            {
                var hit = Img(h, null, Color.clear, TR, x, -22, 84, 84, "Tap " + icon);
                Hit(hit, act);
                Soften(Icon(hit.transform, icon, White, MC, 0, 0, 44));
                x -= 92;
            }

            prompt = Label(h, "", 28, White, TC, 0, -152, 1100, 44, TextAnchor.MiddleCenter, false, true);
            promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
            promptGroup.blocksRaycasts = false;

            BuildStick(h);
            BuildActions(h);
            BuildHelm(h);
            BuildSonar(h);
            BuildFight(h);
        }

        void BuildCompass(Transform h)
        {
            var view = At(Node("Compass", h), TC, 0, -26, 640, 62);
            view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(110, 0);
            strip = Fill(Node("Strip", view));
            string[] names = { "U", "", "", "TL", "", "", "T", "", "", "TG", "", "", "S", "", "", "BD", "", "", "B", "", "", "BL", "", "" };
            for (int i = 0; i < 24; i++)
            {
                ticks[i] = At(Node("Tick", strip), TC, 0, 0, 60, 40);
                if (names[i] != "") Label(ticks[i], names[i], names[i].Length == 1 ? 27 : 21, names[i] == "U" ? Accent : names[i].Length == 1 ? White : Soft, TC, 0, 0, 60, 34, TextAnchor.MiddleCenter, true, true);
                else Img(ticks[i], null, new Color(1, 1, 1, .45f), TC, 0, -11, 2, 12);
            }
            marks = new RectTransform[GameData.Zones.Length + 2];
            markGroups = new CanvasGroup[marks.Length];
            for (int i = 0; i < marks.Length; i++)
            {
                bool pier = i == 0, school = i == marks.Length - 1;
                marks[i] = At(Node("Mark", strip), BC, 0, 0, 26, 26);
                Fill(Icon(marks[i], pier ? "anchor" : school ? "fish" : "pin", pier ? Mint : school ? Accent : Gold, MC, 0, 0, 26).rectTransform);
                markGroups[i] = marks[i].gameObject.AddComponent<CanvasGroup>();
            }
            Img(h, Effects.Rounded(2), Accent, TC, 0, -20, 4, 8, "Needle");
            zone = Label(h, "", 24, White, TC, 0, -94, 700, 34, TextAnchor.MiddleCenter, false, true);
        }

        void BuildStick(Transform h)
        {
            var baseImg = Img(h, Effects.Circle(), new Color(.01f, .04f, .06f, .20f), BL, 70, 62, 270, 270, "Stick");
            Img(baseImg.transform, Effects.Circle(.965f), new Color(1, 1, 1, .42f), MC, 0, 0, 270, 270, "Rim");
            stick = baseImg.gameObject.AddComponent<Stick>();
            baseImg.raycastTarget = true;
            var knob = Img(baseImg.transform, Effects.Circle(), new Color(1, 1, 1, .88f), MC, 0, 0, 98, 98, "Knob");
            stick.knob = knob.rectTransform;
        }

        void BuildActions(Transform h)
        {
            var m = Img(h, Effects.Circle(), Glass, BR, -78, 92, 204, 204, "Main");
            main = Hit(m, null);
            main.tapped = () => { if (G.Main.Valid) { AudioHub.Instance.Play("tick"); G.Main.act(); } };
            mainGroup = m.gameObject.AddComponent<CanvasGroup>();
            Img(m.transform, Effects.Circle(.955f), new Color(1, 1, 1, .30f), MC, 0, 0, 204, 204, "Track");
            mainRing = Img(m.transform, Effects.Circle(.925f), Accent, MC, 0, 0, 204, 204, "Ring");
            mainRing.type = Image.Type.Filled;
            mainRing.fillMethod = Image.FillMethod.Radial360;
            mainRing.fillOrigin = 2;
            mainFill = m;
            mainIcon = Icon(m.transform, "rod", White, MC, 0, 0, 82);
            mainLabel = Label(m.transform, "", 25, White, BC, 0, -46, 320, 36, TextAnchor.MiddleCenter, true, true);

            var s = Img(h, Effects.Circle(), Glass, BR, -316, 86, 124, 124, "Side");
            side = Hit(s, null);
            side.tapped = () => { if (G.Side.Valid) { AudioHub.Instance.Play("tick"); G.Side.act(); } };
            sideGroup = s.gameObject.AddComponent<CanvasGroup>();
            Img(s.transform, Effects.Circle(.94f), new Color(1, 1, 1, .50f), MC, 0, 0, 124, 124, "Rim");
            sideIcon = Icon(s.transform, "anchor", White, MC, 0, 0, 50);
            sideLabel = Label(s.transform, "", 22, White, BC, 0, -40, 220, 32, TextAnchor.MiddleCenter, true, true);

            baitChip = Img(h, Effects.Rounded(18), Glass, BR, -472, 104, 300, 76, "Bait").gameObject;
            var bi = baitChip.GetComponent<Image>();
            Hit(bi, () => SaveData.Current.CycleBait());
            Icon(baitChip.transform, "bait", Mint, ML, 20, 0, 40);
            baitLabel = Label(baitChip.transform, "", 22, White, ML, 74, 0, 216, 70);
        }

        void BuildHelm(Transform h)
        {
            helm = At(Node("Helm", h), BC, -80, 46, 420, 110).gameObject;
            var t = helm.transform;
            speed = Label(t, "0", 62, White, BL, 0, 26, 130, 74, TextAnchor.LowerRight, true, true);
            Label(t, "knot", 23, Soft, BL, 142, 36, 80, 34, TextAnchor.LowerLeft, false, true);
            Icon(t, "fuel", White, BL, 232, 38, 32);
            fuelText = Label(t, "", 23, White, BL, 274, 38, 150, 34, TextAnchor.MiddleLeft, false, true);
            fuelBar = Bar(t, BL, 232, 20, 188, 6, Mint);
        }

        void BuildSonar(Transform h)
        {
            var b = Img(h, Effects.Rounded(18), new Color(.012f, .055f, .085f, .92f), TR, -40, -124, 348, 246, "Sonar");
            sonarBox = b.gameObject;
            var view = At(Node("Screen", b.transform), TC, 0, -10, 328, 184);
            sonarImage = view.gameObject.AddComponent<RawImage>();
            sonarImage.texture = sonar.texture;
            sonarImage.raycastTarget = false;
            depth = Label(b.transform, "", 25, White, TL, 24, -18, 200, 34, TextAnchor.MiddleLeft, true, true);
            schoolArrow = Icon(b.transform, "nav", Accent, BL, 20, 11, 26);
            schoolText = Label(b.transform, "", 20, White, BL, 56, 7, 280, 34, TextAnchor.MiddleLeft, false);
        }

        void BuildFight(Transform h)
        {
            fight = At(Node("Fight", h), BC, 0, 58, 620, 130).gameObject;
            var t = fight.transform;
            fishName = Label(t, "", 30, White, TL, 0, 0, 380, 42, TextAnchor.MiddleLeft, true, true);
            fishMeta = Label(t, "", 30, Gold, TR, 0, 0, 230, 42, TextAnchor.MiddleRight, true, true);
            staminaBar = Bar(t, TL, 0, -52, 620, 8, White);
            Label(t, "Tenaga ikan", 20, Soft, TL, 0, -66, 200, 30, TextAnchor.MiddleLeft, false, true);
            var track = Img(t, Effects.Rounded(2), new Color(1, 1, 1, .30f), BC, 0, 10, 300, 4, "Track");
            Img(track.transform, Effects.Rounded(2), new Color(1, 1, 1, .6f), MC, 0, 0, 4, 18, "Mid");
            sideDot = Icon(track.transform, "fish", Accent, MC, 0, 0, 40);
        }

        void BuildToast()
        {
            var b = Img(safe, Effects.Rounded(18), new Color(.02f, .045f, .065f, .88f), TC, 0, -214, 640, 70, "Toast");
            toastGroup = b.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0;
            toastGroup.blocksRaycasts = false;
            toastIcon = Icon(b.transform, "check", Mint, ML, 24, 0, 34);
            toast = Label(b.transform, "", 26, White, ML, 74, 0, 552, 66, TextAnchor.MiddleLeft, false);
        }

        // ------------------------------------------------------------ messages
        public void Prompt(string s, bool alarm = false)
        {
            promptOn = s != "";
            promptTime = alarm || G.Mode == Mode.Fish ? 999 : 9;
            if (!promptOn) return;
            prompt.text = s;
            prompt.color = alarm ? Accent : White;
        }

        public void Toast(string s, string icon = "pin")
        {
            toast.text = s;
            toastIcon.sprite = Effects.Icon(icon);
            toastTime = 2.8f;
        }

        // ------------------------------------------------------------ per frame
        void Update()
        {
            if (Screen.safeArea != lastSafe && Screen.width > 0)
            {
                lastSafe = Screen.safeArea;
                safe.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
                safe.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
            }
            ReadInput();
            Refresh(Time.unscaledDeltaTime);
        }

        void ReadInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { if (PanelOpen) Close(); else if (hud.activeSelf) OpenSettings(); }
            var v = stick.Value;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) v.x -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) v.x += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v.y -= 1;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v.y += 1;
            v = Vector2.ClampMagnitude(v, 1);
            G.stick = v;
            stick.Show(v);
            bool open = PanelOpen;
            F.blocked = open;
            F.steer = open ? 0 : v.x;
            F.hold = !open && G.Mode == Mode.Fish && (main.Held || Input.GetKey(KeyCode.Space));
            if (!hud.activeSelf || open) return;
            if (Input.GetKeyDown(KeyCode.E) && G.Main.Valid) G.Main.act();
            else if (Input.GetKeyDown(KeyCode.F) && G.Side.Valid) G.Side.act();
            else if (Input.GetKeyDown(KeyCode.B) && baitChip.activeSelf) SaveData.Current.CycleBait();
            else if (Input.GetKeyDown(KeyCode.Tab)) OpenBag();
        }

        void Refresh(float dt)
        {
            var s = SaveData.Current;
            shownMoney = Mathf.Abs(shownMoney - s.money) < 1 ? s.money : Mathf.Lerp(shownMoney, s.money, dt * 5);
            promptTime -= dt;
            toastTime -= dt;
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, promptOn && promptTime > 0 ? 1 : 0, dt * 4);
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, toastTime > 0 ? 1 : 0, dt * 5);
            PanelTick(dt);
            if (!hud.activeSelf) return;

            var mode = G.Mode;
            bool fishing = mode == Mode.Fish, water = fishing || mode == Mode.Drive;
            var st = F.State;
            Compass(water ? B.Flat : G.player.transform.position);
            Actions(dt, fishing, st);
            helm.SetActive(mode == Mode.Drive);
            sonarBox.SetActive(water && (st == FishState.Off || st == FishState.Ready || st == FishState.Waiting));
            fight.SetActive(fishing && st == FishState.Hooked);
            baitChip.SetActive(fishing && st == FishState.Ready);
            stick.gameObject.SetActive(!fishing || st == FishState.Ready || st == FishState.Charging || st == FishState.Hooked);
            if (sonarBox.activeSelf && sonar.Tick(B.Flat, dt)) sonarImage.uvRect = new Rect(sonar.Scroll, 0, 1, 1);
            if (fight.activeSelf) Fight();

            slow -= dt;                 // text that nobody reads at 60 Hz
            if (slow > 0) return;
            slow = .1f;
            var dn = DayNight.Instance;
            clock.text = dn.Clock;
            day.text = $"{dn.Phase}, hari {s.day}";
            dayIcon.sprite = Effects.Icon(dn.Phase switch { DayPhase.Pagi => "sunrise", DayPhase.Siang => "sun", DayPhase.Senja => "sunset", _ => "moon" });
            dayIcon.color = dn.Phase == DayPhase.Malam ? new Color(.75f, .84f, 1f) : Gold;
            money.text = Money(Mathf.Abs(shownMoney - s.money) < .01f ? s.money : Mathf.Round(shownMoney));
            baitLabel.text = GameData.Baits[s.bait].name + (GameData.Baits[s.bait].pack == 0 ? "" : $"  {s.baits[s.bait]}");
            if (mode == Mode.Drive)
            {
                speed.text = (Mathf.Abs(B.Speed) * 1.94f).ToString("0", Id);
                fuelText.text = B.Rowing ? "Dayung" : Num(s.fuel) + " L";
                float f = s.fuel / s.TankSize;
                SetBar(fuelBar, f);
                fuelBar.color = f < .2f ? Alert : Mint;
            }
            if (sonarBox.activeSelf)
            {
                depth.text = Num(sonar.Depth) + " m";
                var near = FishSchools.Instance.Nearest(B.Flat, out float d);
                bool found = near != null && d < 70;
                schoolArrow.enabled = found && d > 6;
                schoolText.text = !found ? "Tidak ada kawanan terdeteksi" : d <= 6 ? "Kawanan tepat di bawah" : $"Kawanan {d:0} m";
                if (found) schoolArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 45 - Mathf.DeltaAngle(B.Heading, Mathf.Atan2(near.pos.x - B.Flat.x, near.pos.z - B.Flat.z) * Mathf.Rad2Deg));
            }
        }

        const float PerDegree = 4.6f;

        void Compass(Vector3 from)
        {
            float yaw = CameraRig.Instance.cam.transform.eulerAngles.y;
            for (int i = 0; i < 24; i++)
            {
                float d = Mathf.DeltaAngle(yaw, i * 15);
                ticks[i].anchoredPosition = new Vector2(d * PerDegree, 0);
            }
            int here = GameData.ZoneAt(from);
            for (int i = 0; i < marks.Length; i++)
            {
                Vector3 to;
                bool on = true;
                if (i == 0) to = new Vector3(-2, 0, 0);
                else if (i <= GameData.Zones.Length) { var z = GameData.Zones[i - 1]; to = new Vector3(z.centre.x, 0, z.centre.y); on = here != i - 1; }
                else { var s = FishSchools.Instance.Nearest(from, out float near); to = s?.pos ?? from; on = s != null && near < 70 && G.Mode != Mode.Walk; }
                float d = Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg);
                marks[i].anchoredPosition = new Vector2(d * PerDegree, 0);
                markGroups[i].alpha = on ? 1 : 0;
            }
            zone.text = G.Mode == Mode.Walk ? from.z < -19 ? "Pelabuhan dan Pasar Ikan" : "Dermaga" : here >= 0 ? GameData.Zones[here].name : AheadText(from, yaw);
        }

        static string AheadText(Vector3 from, float yaw)
        {
            // names whichever zone the player is looking at, with its distance
            string best = "Perairan lepas";
            float edge = 14;
            foreach (var z in GameData.Zones)
            {
                var to = new Vector2(z.centre.x - from.x, z.centre.y - from.z);
                float off = Mathf.Abs(Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg));
                if (off < edge) { edge = off; best = $"{z.name}, {Mathf.Max(0, to.magnitude - z.radius):0} m"; }
            }
            return best;
        }

        void Actions(float dt, bool fishing, FishState st)
        {
            string icon, label;
            Color fill = Glass, ring = Accent;
            float amount = 0;
            bool on = true;
            if (fishing)
            {
                icon = st == FishState.Hooked || st == FishState.Waiting ? "reel" : st == FishState.Bite ? "hook" : "cast";
                label = st switch { FishState.Hooked => "Gulung", FishState.Waiting => "Tarik umpan", FishState.Bite => "Tarik!", FishState.Charging => Mathf.Lerp(8, F.MaxCast, F.Power).ToString("0") + " m", _ => "Lempar" };
                if (st == FishState.Charging) { amount = F.Power; ring = Color.Lerp(Mint, Gold, F.Power); }
                if (st == FishState.Hooked)
                {
                    float t = F.Tension;
                    amount = Mathf.Clamp01(t);
                    ring = t < .55f ? Mint : t < .8f ? Color.Lerp(Mint, Gold, (t - .55f) / .25f) : Color.Lerp(Gold, Alert, (t - .8f) / .12f);
                    if (t > .9f) label = "Lepas!";
                }
                if (st == FishState.Bite) { fill = Color.Lerp(Accent, Alert, .5f + .5f * Mathf.Sin(Time.unscaledTime * 16)); amount = 1; }
                on = st != FishState.Casting && st != FishState.Landing && st != FishState.Result;
            }
            else
            {
                on = G.Main.Valid;
                icon = on ? G.Main.icon : null;
                label = on ? G.Main.label : null;
                amount = 1;
            }
            Reveal(mainGroup, on, dt);
            if (icon != null) mainIcon.sprite = Effects.Icon(icon);
            if (label != null) mainLabel.text = label;
            mainFill.color = Color.Lerp(mainFill.color, fill, dt * 14);
            mainRing.fillAmount = amount;
            mainRing.color = ring;
            bool two = G.Side.Valid;
            Reveal(sideGroup, two, dt);
            if (two) { sideIcon.sprite = Effects.Icon(G.Side.icon); sideLabel.text = G.Side.label; }
        }

        static void Reveal(CanvasGroup g, bool on, float dt)
        {
            g.alpha = Mathf.MoveTowards(g.alpha, on ? 1 : 0, dt * 6);
            g.blocksRaycasts = on;
        }

        void Fight()
        {
            bool known = SaveData.Current.caught[GameData.IndexOf(F.Species)] > 0;
            fishName.text = known ? F.Species.name : "Ikan misterius";
            fishMeta.text = F.Distance.ToString("0", Id) + " m";
            SetBar(staminaBar, F.Stamina);
            sideDot.rectTransform.anchoredPosition = new Vector2(F.FishSide * 140, 0);
            sideDot.rectTransform.localScale = new Vector3(F.FishSide < 0 ? -1 : 1, 1, 1);
        }
    }
}
