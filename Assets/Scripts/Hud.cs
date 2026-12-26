using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FishingSim
{
    /// <summary>Press-and-hold button that also scales while pressed.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Held { get; private set; }
        public void OnPointerDown(PointerEventData e) => Held = true;
        public void OnPointerUp(PointerEventData e) => Held = false;
        void OnDisable() => Held = false;
        void Update() => transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * (Held ? .92f : 1), Time.unscaledDeltaTime * 18);
    }

    /// <summary>Builds and drives the whole landscape interface.</summary>
    [DefaultExecutionOrder(-20)]
    public class Hud : MonoBehaviour
    {
        public static Hud Instance;
        static readonly Color Ink = new Color(.03f, .075f, .115f, .82f), Deep = new Color(.025f, .06f, .095f, .96f), Edge = new Color(1, 1, 1, .14f);
        static readonly Color Gold = new Color(1f, .77f, .32f), Teal = new Color(.12f, .62f, .62f), Soft = new Color(.72f, .82f, .87f), Red = new Color(.95f, .30f, .24f), Green = new Color(.35f, .82f, .50f);

        Font bold, medium;
        RectTransform safe;
        Rect lastSafe;
        GameObject menu, hud, meter, fight, steerPad, result, shop, book, settings;
        Text coins, clock, phase, prompt, toast, actionLabel, meterText, distText, fishText, resName, resInfo, resWeight, resValue, resBadge, shopCoins, bookTitle;
        Image meterFill, tensionFill, staminaFill, sideDot, actionFace, promptBack;
        CanvasGroup promptGroup, toastGroup;
        HoldButton action, left, right;
        Transform shopList, bookList;
        float toastTime, shownCoins;
        bool urgent;

        FishingController C => FishingController.Instance;

        void Awake()
        {
            Instance = this;
            bold = Resources.Load<Font>("Fonts/Poppins-SemiBold");
            medium = Resources.Load<Font>("Fonts/Poppins-Medium");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            safe = Node("Safe", transform);
            Stretch(safe);
            shownCoins = SaveData.Current.coins;
            BuildHud();
            BuildResult();
            shop = Panel("Toko Pancing", out shopList, out shopCoins);
            book = Panel("Ensiklopedia Ikan", out bookList, out bookTitle);
            BuildSettings();
            BuildMenu();
            BuildToast();
            hud.SetActive(false);
        }

        // ------------------------------------------------------------ building blocks
        static RectTransform Node(string n, Transform p)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(p, false);
            return r;
        }

        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        static RectTransform Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        static Image Img(string n, Transform p, Sprite s, Color c, Vector2 anchor, Vector2 pos, Vector2 size, bool sliced = true)
        {
            var i = Node(n, p).gameObject.AddComponent<Image>();
            i.sprite = s;
            i.color = c;
            i.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            i.raycastTarget = false;
            Place(i.rectTransform, anchor, pos, size);
            return i;
        }

        static Image Card(string n, Transform p, Color c, Vector2 anchor, Vector2 pos, Vector2 size, int radius = 28)
        {
            var i = Img(n, p, Effects.Rounded(radius), c, anchor, pos, size);
            var e = Img("Edge", i.transform, Effects.Rounded(radius, 2), Edge, Vector2.one / 2, Vector2.zero, Vector2.zero);
            Stretch(e.rectTransform);
            return i;
        }

        Text Label(Transform p, string s, int size, Color c, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor a = TextAnchor.MiddleCenter, bool heavy = true)
        {
            var t = Node("Text", p).gameObject.AddComponent<Text>();
            t.font = heavy ? bold : medium;
            t.fontSize = size;
            t.color = c;
            t.text = s;
            t.alignment = a;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Place(t.rectTransform, anchor, pos, box);
            return t;
        }

        Button Btn(Transform p, string s, Color c, Vector2 anchor, Vector2 pos, Vector2 size, Action click, int font = 30)
        {
            var i = Card(s, p, c, anchor, pos, size, 22);
            i.raycastTarget = true;
            var b = i.gameObject.AddComponent<Button>();
            i.gameObject.AddComponent<HoldButton>();
            var col = b.colors;
            col.highlightedColor = new Color(.90f, .97f, 1f);
            col.pressedColor = new Color(.75f, .82f, .85f);
            col.disabledColor = new Color(.55f, .55f, .55f, .7f);
            b.colors = col;
            b.navigation = new Navigation { mode = Navigation.Mode.None };      // space must not press focused buttons
            var dark = c.r + c.g + c.b > 1.9f;
            Stretch(Label(i.transform, s, font, dark ? new Color(.12f, .08f, .02f) : Color.white, Vector2.one / 2, Vector2.zero, size).rectTransform);
            b.onClick.AddListener(() => { AudioHub.Instance.Play("click"); click(); });
            return b;
        }

        static string Money(float v) => Mathf.RoundToInt(v).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
        static string Kg(float v) => v.ToString(v < 100 ? "0.00" : "0.0").Replace('.', ',') + " kg";

        // ------------------------------------------------------------ in-game HUD
        void BuildHud()
        {
            hud = Node("HUD", safe).gameObject;
            Stretch((RectTransform)hud.transform);
            var h = hud.transform;

            var purse = Card("Coins", h, Ink, new Vector2(0, 1), new Vector2(36, -32), new Vector2(270, 76));
            Img("Coin", purse.transform, Effects.Circle(), Gold, new Vector2(0, .5f), new Vector2(18, 0), new Vector2(44, 44), false);
            Img("CoinRing", purse.transform, Effects.Circle(.74f), new Color(.72f, .46f, .10f), new Vector2(0, .5f), new Vector2(23, 0), new Vector2(34, 34), false);
            coins = Label(purse.transform, "0", 36, Color.white, new Vector2(0, .5f), new Vector2(76, 0), new Vector2(180, 60), TextAnchor.MiddleLeft);

            var time = Card("Clock", h, Ink, new Vector2(.5f, 1), new Vector2(0, -32), new Vector2(330, 76));
            time.raycastTarget = true;
            var tb = time.gameObject.AddComponent<Button>();
            tb.navigation = new Navigation { mode = Navigation.Mode.None };
            tb.onClick.AddListener(() => { AudioHub.Instance.Play("click"); DayNight.Instance.SkipPhase(); });
            clock = Label(time.transform, "06:00", 36, Color.white, new Vector2(0, .5f), new Vector2(22, 0), new Vector2(120, 60), TextAnchor.MiddleLeft);
            phase = Label(time.transform, "Pagi", 28, Gold, new Vector2(1, .5f), new Vector2(-70, 0), new Vector2(120, 60), TextAnchor.MiddleRight);
            Img("Skip", time.transform, Effects.Triangle(), Soft, new Vector2(1, .5f), new Vector2(-24, 0), new Vector2(34, 34), false);

            Btn(h, "Toko", Ink, new Vector2(1, 1), new Vector2(-376, -32), new Vector2(150, 76), () => Open(shop));
            Btn(h, "Ikan", Ink, new Vector2(1, 1), new Vector2(-212, -32), new Vector2(150, 76), () => Open(book));
            Btn(h, "Opsi", Ink, new Vector2(1, 1), new Vector2(-36, -32), new Vector2(162, 76), () => Open(settings));

            promptBack = Card("Prompt", h, Ink, new Vector2(.5f, 1), new Vector2(0, -138), new Vector2(920, 72));
            promptGroup = promptBack.gameObject.AddComponent<CanvasGroup>();
            promptGroup.blocksRaycasts = false;
            prompt = Label(promptBack.transform, "", 30, Color.white, Vector2.one / 2, Vector2.zero, new Vector2(890, 66), TextAnchor.MiddleCenter, false);

            // power meter
            meter = Card("Meter", h, Ink, new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(660, 118)).gameObject;
            Label(meter.transform, "TENAGA", 24, Soft, new Vector2(0, 1), new Vector2(30, -14), new Vector2(200, 34), TextAnchor.MiddleLeft);
            meterText = Label(meter.transform, "", 28, Gold, new Vector2(1, 1), new Vector2(-30, -14), new Vector2(200, 34), TextAnchor.MiddleRight);
            meterFill = Bar(meter.transform, new Vector2(0, 26), new Vector2(600, 32));

            // fight panel
            fight = Card("Fight", h, Ink, new Vector2(.5f, 0), new Vector2(0, 46), new Vector2(780, 214)).gameObject;
            var f = fight.transform;
            fishText = Label(f, "", 28, Color.white, new Vector2(0, 1), new Vector2(30, -14), new Vector2(420, 38), TextAnchor.MiddleLeft);
            distText = Label(f, "", 28, Gold, new Vector2(1, 1), new Vector2(-30, -14), new Vector2(240, 38), TextAnchor.MiddleRight);
            Label(f, "KETEGANGAN SENAR", 20, Soft, new Vector2(0, 1), new Vector2(30, -56), new Vector2(360, 28), TextAnchor.MiddleLeft);
            tensionFill = Bar(f, new Vector2(0, 88), new Vector2(720, 36));
            Img("Danger", tensionFill.transform.parent, Effects.Rounded(4), new Color(1, 1, 1, .75f), new Vector2(0, .5f), new Vector2(720 * .86f, 0), new Vector2(4, 36));
            Label(f, "TENAGA IKAN", 20, Soft, new Vector2(0, 0), new Vector2(30, 46), new Vector2(200, 28), TextAnchor.MiddleLeft);
            staminaFill = Bar(f, new Vector2(-190, 24), new Vector2(340, 16));
            Label(f, "ARAH IKAN", 20, Soft, new Vector2(1, 0), new Vector2(-30, 46), new Vector2(200, 28), TextAnchor.MiddleRight);
            var track = Img("Track", f, Effects.Rounded(8), new Color(1, 1, 1, .14f), new Vector2(.5f, 0), new Vector2(190, 24), new Vector2(340, 16));
            sideDot = Img("Dot", track.transform, Effects.Circle(), Gold, Vector2.one / 2, Vector2.zero, new Vector2(34, 34), false);

            // thumb controls
            steerPad = Node("Steer", h).gameObject;
            Place((RectTransform)steerPad.transform, Vector2.zero, new Vector2(48, 48), new Vector2(340, 160));
            left = Round(steerPad.transform, new Vector2(0, 0), new Vector2(0, 0), 152, true);
            right = Round(steerPad.transform, new Vector2(1, 0), new Vector2(0, 0), 152, false);
            var a = Img("Action", h, Effects.Circle(), Teal, new Vector2(1, 0), new Vector2(-54, 48), new Vector2(236, 236), false);
            a.raycastTarget = true;
            a.alphaHitTestMinimumThreshold = 0;
            action = a.gameObject.AddComponent<HoldButton>();
            actionFace = a;
            Img("Ring", a.transform, Effects.Circle(.90f), new Color(1, 1, 1, .55f), Vector2.one / 2, Vector2.zero, new Vector2(214, 214), false);
            actionLabel = Label(a.transform, "LEMPAR", 38, Color.white, Vector2.one / 2, Vector2.zero, new Vector2(220, 70));
        }

        static Image Bar(Transform p, Vector2 pos, Vector2 size)
        {
            var b = Img("Bar", p, Effects.Rounded((int)(size.y / 2)), new Color(1, 1, 1, .14f), new Vector2(.5f, 0), pos, size);
            var f = Img("Fill", b.transform, Effects.Rounded((int)(size.y / 2)), Color.white, new Vector2(0, .5f), Vector2.zero, size);
            return f;
        }

        static void Fill(Image i, float v)
        {
            var full = ((RectTransform)i.transform.parent).sizeDelta;
            i.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(full.y, full.x, Mathf.Clamp01(v)), full.y);
        }

        HoldButton Round(Transform p, Vector2 anchor, Vector2 pos, float size, bool flip)
        {
            var i = Img(flip ? "Left" : "Right", p, Effects.Circle(), Ink, anchor, pos, new Vector2(size, size), false);
            i.raycastTarget = true;
            Img("Ring", i.transform, Effects.Circle(.95f), new Color(1, 1, 1, .35f), Vector2.one / 2, Vector2.zero, new Vector2(size, size), false);
            var t = Img("Arrow", i.transform, Effects.Triangle(), Color.white, Vector2.one / 2, new Vector2(flip ? -4 : 4, 0), new Vector2(72, 72), false);
            if (flip) t.rectTransform.localScale = new Vector3(-1, 1, 1);
            return i.gameObject.AddComponent<HoldButton>();
        }

        // ------------------------------------------------------------ overlays
        void BuildMenu()
        {
            menu = Node("Menu", safe).gameObject;
            Stretch((RectTransform)menu.transform);
            var side = Card("Side", menu.transform, new Color(.02f, .055f, .09f, .74f), new Vector2(0, .5f), new Vector2(90, 0), new Vector2(640, 760), 36);
            var t = side.transform;
            Label(t, "Dermaga\nSenja", 104, Color.white, new Vector2(0, 1), new Vector2(56, -52), new Vector2(560, 260), TextAnchor.UpperLeft).lineSpacing = .82f;
            Label(t, "Simulator memancing 3D", 32, Gold, new Vector2(0, 1), new Vector2(60, -306), new Vector2(520, 44), TextAnchor.MiddleLeft, false);
            Btn(t, "Mulai Memancing", Gold, new Vector2(.5f, 1), new Vector2(0, -400), new Vector2(528, 104), () => { menu.SetActive(false); hud.SetActive(true); C.Begin(); }, 38);
            Btn(t, "Toko", new Color(.10f, .22f, .29f), new Vector2(0, 1), new Vector2(56, -524), new Vector2(256, 84), () => Open(shop));
            Btn(t, "Ensiklopedia", new Color(.10f, .22f, .29f), new Vector2(1, 1), new Vector2(-56, -524), new Vector2(256, 84), () => Open(book));
            Btn(t, "Pengaturan", new Color(.10f, .22f, .29f), new Vector2(0, 1), new Vector2(56, -626), new Vector2(256, 84), () => Open(settings));
            Btn(t, "Keluar", new Color(.10f, .22f, .29f), new Vector2(1, 1), new Vector2(-56, -626), new Vector2(256, 84), Application.Quit);
        }

        void BuildResult()
        {
            result = Card("Result", safe, Deep, new Vector2(1, .5f), new Vector2(-90, 0), new Vector2(680, 720), 36).gameObject;
            var t = result.transform;
            resBadge = Label(t, "", 28, Gold, new Vector2(0, 1), new Vector2(52, -44), new Vector2(580, 40), TextAnchor.MiddleLeft);
            resName = Label(t, "", 62, Color.white, new Vector2(0, 1), new Vector2(50, -92), new Vector2(590, 80), TextAnchor.MiddleLeft);
            resWeight = Label(t, "", 78, Color.white, new Vector2(0, 1), new Vector2(50, -200), new Vector2(590, 96), TextAnchor.MiddleLeft);
            resInfo = Label(t, "", 27, Soft, new Vector2(0, 1), new Vector2(52, -316), new Vector2(576, 150), TextAnchor.UpperLeft, false);
            Img("CoinIcon", t, Effects.Circle(), Gold, new Vector2(0, 0), new Vector2(52, 206), new Vector2(50, 50), false);
            resValue = Label(t, "", 48, Gold, new Vector2(0, 0), new Vector2(118, 196), new Vector2(500, 70), TextAnchor.MiddleLeft);
            Btn(t, "Jual dan Lanjut", Gold, new Vector2(.5f, 0), new Vector2(0, 48), new Vector2(576, 104), CloseResult, 38);
            result.SetActive(false);
        }

        void CloseResult() { result.SetActive(false); hud.SetActive(true); C.CloseResult(); }

        GameObject Panel(string title, out Transform list, out Text corner)
        {
            var shade = Node(title, safe).gameObject.AddComponent<Image>();
            Stretch(shade.rectTransform);
            shade.rectTransform.offsetMin = Vector2.one * -400;
            shade.rectTransform.offsetMax = Vector2.one * 400;
            shade.color = new Color(0, .02f, .04f, .55f);
            var c = Card("Card", shade.transform, Deep, Vector2.one / 2, Vector2.zero, new Vector2(1640, 930), 36);
            c.raycastTarget = true;
            Label(c.transform, title, 50, Color.white, new Vector2(0, 1), new Vector2(52, -34), new Vector2(800, 70), TextAnchor.MiddleLeft);
            corner = Label(c.transform, "", 34, Gold, new Vector2(1, 1), new Vector2(-250, -34), new Vector2(500, 70), TextAnchor.MiddleRight);
            Btn(c.transform, "Tutup", new Color(.10f, .22f, .29f), new Vector2(1, 1), new Vector2(-48, -34), new Vector2(170, 70), CloseAll, 28);
            var l = Node("List", c.transform);
            l.anchorMin = Vector2.zero;
            l.anchorMax = Vector2.one;
            l.offsetMin = new Vector2(48, 44);
            l.offsetMax = new Vector2(-48, -128);
            list = l;
            shade.gameObject.SetActive(false);
            return shade.gameObject;
        }

        void BuildSettings()
        {
            settings = Panel("Pengaturan", out var l, out _);
            Label(l, "Volume suara", 32, Color.white, new Vector2(0, 1), new Vector2(0, -30), new Vector2(500, 50), TextAnchor.MiddleLeft);
            var vol = Label(l, "", 32, Gold, new Vector2(0, 1), new Vector2(760, -30), new Vector2(150, 50));
            void ShowVol() => vol.text = Mathf.RoundToInt(SaveData.Current.volume * 100) + "%";
            ShowVol();
            void Step(float d) { SaveData.Current.volume = Mathf.Clamp01(SaveData.Current.volume + d); SaveData.Current.Store(); ShowVol(); }
            Btn(l, "\u2212", new Color(.10f, .22f, .29f), new Vector2(0, 1), new Vector2(640, -20), new Vector2(100, 72), () => Step(-.1f), 42);
            Btn(l, "+", new Color(.10f, .22f, .29f), new Vector2(0, 1), new Vector2(930, -20), new Vector2(100, 72), () => Step(.1f), 42);
            Label(l, "Pantulan detail di air", 32, Color.white, new Vector2(0, 1), new Vector2(0, -140), new Vector2(600, 50), TextAnchor.MiddleLeft);
            Button rb = null;
            string R() => SaveData.Current.reflections ? "Nyala" : "Mati";
            rb = Btn(l, R(), new Color(.10f, .22f, .29f), new Vector2(0, 1), new Vector2(640, -130), new Vector2(390, 72), () =>
            {
                SaveData.Current.reflections = !SaveData.Current.reflections;
                SaveData.Current.Store();
                rb.GetComponentInChildren<Text>().text = R();
            });
            Label(l, "Matikan bila gambar tersendat.", 24, Soft, new Vector2(0, 1), new Vector2(0, -186), new Vector2(600, 40), TextAnchor.MiddleLeft, false);
            Label(l, "Kontrol", 32, Gold, new Vector2(0, 1), new Vector2(0, -290), new Vector2(600, 50), TextAnchor.MiddleLeft);
            Label(l, "Sentuh: tombol bulat kanan untuk lempar, tarik, dan gulung. Panah kiri untuk arah.\nKeyboard: Spasi untuk aksi, A dan D atau panah untuk arah, Esc untuk menutup panel.\nKetuk jam untuk melompat ke waktu berikutnya.", 27, Soft, new Vector2(0, 1), new Vector2(0, -344), new Vector2(1500, 160), TextAnchor.UpperLeft, false);
        }

        void BuildToast()
        {
            var c = Card("Toast", safe, Deep, new Vector2(.5f, .5f), new Vector2(0, 170), new Vector2(820, 86));
            toastGroup = c.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0;
            toastGroup.blocksRaycasts = false;
            toast = Label(c.transform, "", 34, Color.white, Vector2.one / 2, Vector2.zero, new Vector2(790, 80));
        }

        // ------------------------------------------------------------ panels
        void Open(GameObject p)
        {
            CloseAll();
            p.SetActive(true);
            p.transform.SetAsLastSibling();
            if (p == shop) FillShop();
            if (p == book) FillBook();
        }

        void CloseAll() { shop.SetActive(false); book.SetActive(false); settings.SetActive(false); }
        bool AnyPanel => shop.activeSelf || book.activeSelf || settings.activeSelf;
        static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject); }

        void FillShop()
        {
            Clear(shopList);
            var s = SaveData.Current;
            shopCoins.text = Money(s.coins) + " koin";
            bool busy = C.State != FishState.Menu && C.State != FishState.Ready;
            for (int k = 0; k < 3; k++)
            {
                Label(shopList, GameData.GearNames[k], 28, Gold, new Vector2(0, 1), new Vector2(k * 520, 0), new Vector2(496, 44), TextAnchor.MiddleLeft);
                for (int i = 0; i < GameData.All[k].Length; i++)
                {
                    var g = GameData.All[k][i];
                    int owned = s.gear[k], kk = k, ii = i;
                    var c = Card(g.name, shopList, i == owned ? new Color(.07f, .27f, .30f) : new Color(.06f, .125f, .17f), new Vector2(0, 1), new Vector2(k * 520, -56 - i * 176), new Vector2(496, 162), 24);
                    Label(c.transform, g.name, 30, Color.white, new Vector2(0, 1), new Vector2(26, -20), new Vector2(450, 40), TextAnchor.MiddleLeft);
                    Label(c.transform, g.effect, 24, Soft, new Vector2(0, 1), new Vector2(26, -60), new Vector2(450, 34), TextAnchor.MiddleLeft, false);
                    if (i <= owned) Label(c.transform, i == owned ? "Dipakai" : "Dimiliki", 26, i == owned ? Green : Soft, new Vector2(0, 0), new Vector2(26, 16), new Vector2(300, 40), TextAnchor.MiddleLeft);
                    else if (i > owned + 1) Label(c.transform, $"{Money(g.price)} koin. Beli tingkat sebelumnya dulu", 22, Soft, new Vector2(0, 0), new Vector2(26, 16), new Vector2(460, 40), TextAnchor.MiddleLeft, false);
                    else
                    {
                        var b = Btn(c.transform, "Beli " + Money(g.price), Gold, new Vector2(0, 0), new Vector2(26, 12), new Vector2(240, 54), () => Buy(kk, ii), 26);
                        b.interactable = s.coins >= g.price && !busy;
                        if (s.coins < g.price) Label(c.transform, "Koin kurang", 22, Soft, new Vector2(1, 0), new Vector2(-24, 18), new Vector2(180, 40), TextAnchor.MiddleRight, false);
                        else if (busy) Label(c.transform, "Selesaikan dulu", 22, Soft, new Vector2(1, 0), new Vector2(-24, 18), new Vector2(190, 40), TextAnchor.MiddleRight, false);
                    }
                }
            }
        }

        void Buy(int k, int i)
        {
            var s = SaveData.Current;
            int price = GameData.All[k][i].price;
            if (s.coins < price || i != s.gear[k] + 1) return;
            s.coins -= price;
            s.gear[k] = i;
            s.Store();
            AudioHub.Instance.Play("coin");
            FillShop();
        }

        void FillBook()
        {
            Clear(bookList);
            var s = SaveData.Current;
            int found = 0;
            for (int i = 0; i < GameData.Fish.Length; i++)
            {
                var f = GameData.Fish[i];
                bool known = s.caught[i] > 0;
                if (known) found++;
                var c = Card(f.id, bookList, new Color(.06f, .125f, .17f), new Vector2(0, 1), new Vector2(i % 4 * 388, -(i / 4) * 380), new Vector2(372, 364), 24);
                var pic = Img("Pic", c.transform, null, known ? Color.white : new Color(.01f, .03f, .045f, .9f), new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(300, 175), false);
                var tex = Resources.Load<Texture2D>("Icons/" + f.id);
                pic.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one / 2);
                pic.preserveAspect = true;
                Label(c.transform, known ? f.name : "???", 29, Color.white, new Vector2(0, 1), new Vector2(22, -192), new Vector2(330, 38), TextAnchor.MiddleLeft);
                Label(c.transform, f.rarity.ToString(), 22, GameData.RarityColor(f.rarity), new Vector2(1, 1), new Vector2(-20, -14), new Vector2(160, 32), TextAnchor.MiddleRight);
                Label(c.transform, known ? f.latin : f.habitat, 21, Soft, new Vector2(0, 1), new Vector2(22, -230), new Vector2(334, 60), TextAnchor.UpperLeft, false);
                if (known) Label(c.transform, $"Rekor {Kg(s.best[i])}\nTertangkap {s.caught[i]} kali", 22, Gold, new Vector2(0, 0), new Vector2(22, 18), new Vector2(334, 66), TextAnchor.LowerLeft, false);
            }
            bookTitle.text = $"{found} dari {GameData.Fish.Length} ditemukan";
        }

        // ------------------------------------------------------------ messages
        public void Prompt(string s, bool alarm = false)
        {
            if (s != "") prompt.text = s;
            urgent = alarm;
            promptOn = s != "";
        }
        bool promptOn;

        public void Toast(string s) { toast.text = s; toastTime = 2.4f; }

        public void ShowResult()
        {
            var f = C.Species;
            resName.text = f.name;
            resWeight.text = Kg(C.Weight);
            resInfo.text = f.latin + "\n" + f.info;
            resValue.text = "+" + Money(C.Value) + " koin";
            resBadge.text = f.rarity + (C.FirstCatch ? "  \u2022  Spesies baru" : C.NewRecord ? "  \u2022  Rekor baru" : "");
            resBadge.color = GameData.RarityColor(f.rarity);
            CloseAll();
            hud.SetActive(false);
            result.SetActive(true);
            result.transform.localScale = Vector3.one * .9f;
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
            if (Input.GetKeyDown(KeyCode.Escape)) { if (AnyPanel) CloseAll(); else if (hud.activeSelf) Open(settings); }
            C.blocked = AnyPanel;
            C.hold = action.Held || Input.GetKey(KeyCode.Space);
            float s = 0;
            if (left.Held || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) s -= 1;
            if (right.Held || Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) s += 1;
            C.steer = AnyPanel ? 0 : s;
            if (result.activeSelf && Input.GetKeyDown(KeyCode.Return)) CloseResult();

            float dt = Time.unscaledDeltaTime;
            shownCoins = Mathf.Abs(shownCoins - SaveData.Current.coins) < 1 ? SaveData.Current.coins : Mathf.Lerp(shownCoins, SaveData.Current.coins, dt * 6);
            coins.text = Money(shownCoins);
            clock.text = DayNight.Instance.Clock;
            phase.text = DayNight.Instance.Phase.ToString();
            result.transform.localScale = Vector3.Lerp(result.transform.localScale, Vector3.one, dt * 12);
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, promptOn ? 1 : 0, dt * 5);
            promptBack.color = urgent ? Color.Lerp(Ink, new Color(.75f, .18f, .12f, .95f), .5f + .5f * Mathf.Sin(Time.unscaledTime * 14)) : Ink;
            toastTime -= dt;
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, toastTime > 0 ? 1 : 0, dt * 5);

            var st = C.State;
            meter.SetActive(st == FishState.Charging);
            fight.SetActive(st == FishState.Hooked);
            steerPad.SetActive(st == FishState.Ready || st == FishState.Charging || st == FishState.Hooked);
            actionLabel.text = st == FishState.Hooked || st == FishState.Waiting ? "GULUNG" : st == FishState.Bite ? "TARIK!" : "LEMPAR";
            actionFace.color = Color.Lerp(actionFace.color, st == FishState.Bite ? Red : st == FishState.Casting ? new Color(.2f, .3f, .35f) : Teal, dt * 10);
            if (st == FishState.Charging)
            {
                Fill(meterFill, C.Power);
                meterFill.color = Color.Lerp(Green, Gold, C.Power);
                meterText.text = Mathf.Lerp(8, C.MaxCast, C.Power).ToString("0") + " m";
            }
            if (st == FishState.Hooked)
            {
                float t = C.Tension;
                Fill(tensionFill, t);
                tensionFill.color = t < .55f ? Color.Lerp(Teal, Green, t / .55f) : t < .8f ? Color.Lerp(Green, Gold, (t - .55f) / .25f) : Color.Lerp(Gold, Red, (t - .8f) / .12f);
                Fill(staminaFill, C.Stamina);
                staminaFill.color = Soft;
                sideDot.rectTransform.anchoredPosition = new Vector2(C.FishSide * 150, 0);
                distText.text = C.Distance.ToString("0") + " m";
                fishText.text = SaveData.Current.caught[Array.IndexOf(GameData.Fish, C.Species)] > 0 ? C.Species.name : "Ikan misterius";
            }
        }
    }
}
