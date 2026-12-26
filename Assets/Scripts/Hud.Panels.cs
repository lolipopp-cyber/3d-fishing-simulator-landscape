using UnityEngine;
using UnityEngine.UI;
using static FishingSim.UiKit;

namespace FishingSim
{
    /// <summary>Title screen, side sheets (market, shop, bag, guide, options), and the catch card.</summary>
    public partial class Hud
    {
        GameObject menu, sheet, result;
        RectTransform body, sheetCard;
        CanvasGroup sheetGroup;
        Text title, subtitle, resName, resWeight, resInfo, resPrice, resBadge, resRoom;
        RectTransform resButtons;
        System.Action refill;               // redraws the open sheet
        bool trading;
        int shopTab;
        float slide;

        public bool PanelOpen => sheet.activeSelf || result.activeSelf || menu.activeSelf;

        void BuildPanels()
        {
            BuildMenu();
            BuildResult();
            var s = Fill(Node("Sheet", safe));
            sheet = s.gameObject;
            sheet.AddComponent<Canvas>();
            sheet.AddComponent<GraphicRaycaster>();
            sheetGroup = sheet.AddComponent<CanvasGroup>();
            var back = Fill(Img(s, Effects.Fade(3), new Color(0, .02f, .035f, .45f), MC, 0, 0, 0, 0, "Backdrop").rectTransform);
            back.offsetMin = Vector2.one * -300;
            back.offsetMax = Vector2.one * 300;
            Hit(back.GetComponent<Image>(), Close);
            back.GetComponent<Press>().enabled = false;      // closes on tap, without the press animation
            var card = Img(s, Effects.Rounded(28), Ink, MR, -36, 0, 900, 0, "Card");
            card.raycastTarget = true;
            sheetCard = card.rectTransform;
            sheetCard.anchorMin = new Vector2(1, 0);
            sheetCard.anchorMax = Vector2.one;
            title = Label(card.transform, "", 44, White, TL, 48, -34, 640, 60);
            subtitle = Label(card.transform, "", 24, Soft, TL, 50, -92, 700, 36, TextAnchor.MiddleLeft, false);
            var x = Img(card.transform, null, Color.clear, TR, -26, -30, 84, 84, "Close");
            Hit(x, Close);
            Icon(x.transform, "close", White, MC, 0, 0, 40);
            body = Fill(Node("Body", card.transform));
            body.offsetMin = new Vector2(48, 40);
            body.offsetMax = new Vector2(-48, -148);
            sheet.SetActive(false);
        }


        // ------------------------------------------------------------ title
        void BuildMenu()
        {
            menu = Fill(Node("Menu", safe)).gameObject;
            var t = menu.transform;
            var shade = Img(t, Effects.Fade(2), new Color(0, .025f, .045f, .82f), ML, 0, 0, 1150, 0, "Shade").rectTransform;
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = new Vector2(0, 1);
            shade.offsetMin = new Vector2(-200, -80);
            shade.offsetMax = new Vector2(1050, 80);
            Label(t, "Dermaga Senja", 108, White, ML, 110, 214, 1000, 130, TextAnchor.MiddleLeft, true, true);
            Label(t, "Hidup sebagai nelayan: melaut, menimbang, menjual.", 31, White, ML, 116, 122, 900, 50, TextAnchor.MiddleLeft, false, true);
            Button(t, SaveData.Current.earned > 0 || SaveData.Current.day > 1 ? "Lanjutkan" : "Mulai", "play", true, ML, 114, -6, 340, 88, StartGame);
            float y = -122;
            foreach (var (s, icon, act) in new (string, string, System.Action)[] { ("Panduan ikan", "book", OpenBook), ("Pengaturan", "gear", OpenSettings), ("Keluar", "exit", Application.Quit) })
            {
                var hit = Img(t, null, Color.clear, ML, 104, y, 380, 66, "Menu " + s);
                Hit(hit, act);
                Icon(hit.transform, icon, Soft, ML, 14, 0, 34);
                Label(hit.transform, s, 30, White, ML, 70, 0, 300, 60, TextAnchor.MiddleLeft, false, true);
                y -= 72;
            }
        }

        void StartGame() { menu.SetActive(false); hud.SetActive(true); G.StartGame(); }

        // ------------------------------------------------------------ catch card
        void BuildResult()
        {
            var c = Img(safe, Effects.Rounded(28), Ink, MR, -70, 0, 660, 690, "Result");
            c.raycastTarget = true;
            result = c.gameObject;
            var t = c.transform;
            resBadge = Label(t, "", 25, Gold, TL, 50, -44, 560, 36);
            resName = Label(t, "", 54, White, TL, 48, -84, 580, 72);
            resWeight = Label(t, "", 82, White, TL, 46, -172, 580, 100);
            resInfo = Label(t, "", 25, Soft, TL, 50, -284, 560, 110, TextAnchor.UpperLeft, false);
            Rule(t, -410, 50);
            Icon(t, "scale", Mint, TL, 50, -430, 36);
            resPrice = Label(t, "", 27, White, TL, 104, -426, 510, 44, TextAnchor.MiddleLeft, false);
            Icon(t, "ice", Mint, TL, 50, -482, 36);
            resRoom = Label(t, "", 27, White, TL, 104, -478, 510, 44, TextAnchor.MiddleLeft, false);
            resButtons = At(Node("Buttons", t), BC, 0, 40, 560, 90);
            result.SetActive(false);
        }

        public void ShowResult()
        {
            var f = F.Species;
            var s = SaveData.Current;
            int i = GameData.IndexOf(f);
            resBadge.text = f.rarity + (F.FirstCatch ? "  \u2022  Spesies baru" : F.NewRecord ? "  \u2022  Rekor baru" : "");
            resBadge.color = GameData.RarityColor(f.rarity);
            resName.text = f.name;
            resWeight.text = Kg(F.Weight);
            resInfo.text = f.latin + "\n" + f.info;
            resPrice.text = $"Harga pasar sekitar {Money(GameData.SaleValue(i, F.Weight, s.day))}";
            bool fits = s.Fits(F.Weight);
            resRoom.text = fits ? $"Boks es {Num(s.BoxKg, "0")} dari {Num(s.BoxLimit, "0")} kg terisi" : $"Tidak muat. Sisa ruang {Kg(Mathf.Max(0, s.BoxLimit - s.BoxKg))}";
            resRoom.color = fits ? White : Alert;
            Clear(resButtons);
            Button(resButtons, "Simpan", "ice", true, ML, 0, 0, 330, 88, () => EndResult(true), fits);
            Button(resButtons, "Lepas", "release", false, MR, 0, 0, 212, 88, () => EndResult(false));
            hud.SetActive(false);
            result.SetActive(true);
            slide = 0;
        }

        void EndResult(bool keep)
        {
            result.SetActive(false);
            hud.SetActive(true);
            F.CloseResult(keep);
        }

        // ------------------------------------------------------------ sheets
        void Show(string name, float width, System.Action fill)
        {
            sheetCard.sizeDelta = new Vector2(width, -72);
            title.text = name;
            refill = fill;
            slide = 0;
            sheet.SetActive(true);
            hud.SetActive(false);
            Redraw();
        }

        void Redraw() { Clear(body); refill(); }

        public void Close()
        {
            if (!sheet.activeSelf) return;
            sheet.SetActive(false);
            Clear(body);
            if (!menu.activeSelf) hud.SetActive(true);
            if (trading) { trading = false; G.TradeClosed(); }
        }

        void PanelTick(float dt)
        {
            if (!sheet.activeSelf && !result.activeSelf) return;
            slide = Mathf.Min(1, slide + dt * 4.5f);
            float e = 1 - Mathf.Pow(1 - slide, 3);
            sheetGroup.alpha = e;
            sheetCard.anchoredPosition = new Vector2(-36 + (1 - e) * 90, 0);
            result.transform.localScale = Vector3.one * Mathf.Lerp(.95f, 1, e);
            if (result.activeSelf && Input.GetKeyDown(KeyCode.Return) && SaveData.Current.Fits(F.Weight)) EndResult(true);
        }

        static Image Portrait(Transform p, int species, bool known, Vector2 a, float x, float y, float w, float h)
        {
            var i = Img(p, Effects.Icon(GameData.Fish[species].id, "Icons/"), known ? Color.white : new Color(.55f, .75f, .85f, .16f), a, x, y, w, h, "Portrait");
            i.preserveAspect = true;
            return i;
        }

        // market ------------------------------------------------------
        bool prices;
        public void OpenMarket() { trading = true; prices = false; AudioHub.Instance.Play("scale"); Show("Pasar Ikan", 900, FillMarket); }

        void Tabs(string[] names, int active, System.Action<int> pick)
        {
            float x = 0;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                float w = 34 + names[i].Length * 15.5f;
                var hit = Img(body, null, Color.clear, TL, x, 0, w, 60, "Tab " + names[i]);
                Hit(hit, () => { pick(k); Redraw(); });
                Label(hit.transform, names[i], 26, i == active ? White : Soft, MC, 0, 2, w, 56, TextAnchor.MiddleCenter, i == active);
                if (i == active) Img(hit.transform, Effects.Rounded(2), Accent, BC, 0, 0, w - 34, 4, "Line");
                x += w;
            }
            Rule(body, -60);
        }

        void FillMarket()
        {
            var s = SaveData.Current;
            subtitle.text = $"Harga hari ke-{s.day}. Uang tunai {Money(s.money)}";
            Tabs(new[] { "Timbangan", "Harga hari ini" }, prices ? 1 : 0, i => prices = i == 1);
            var c = Scroll(body, 0, 72, 0, prices ? 0 : 130);
            float y = 0;
            if (prices)
            {
                for (int i = 0; i < GameData.Fish.Length; i++, y -= 92)
                {
                    float now = GameData.PriceToday(i, s.day), was = GameData.PriceToday(i, s.day - 1);
                    Portrait(c, i, true, TL, 0, y - 10, 120, 72);
                    Label(c, GameData.Fish[i].name, 28, White, TL, 140, y - 8, 330, 76);
                    Label(c, Num(now, "0.00").Insert(0, "$") + " /kg", 28, White, TR, -70, y - 8, 260, 76, TextAnchor.MiddleRight);
                    bool up = now >= was;
                    Icon(c, Mathf.Abs(now - was) < .05f ? "minus" : up ? "up" : "down", up ? Mint : Alert, TR, -8, y - 28, 36);
                    Rule(c, y - 91);
                }
                c.sizeDelta = new Vector2(0, -y);
                return;
            }
            if (s.box.Count == 0)
            {
                Icon(body, "ice", Soft, MC, 0, 60, 88);
                Label(body, "Boks es masih kosong. Tangkap ikan dulu, lalu bawa ke sini.", 27, Soft, MC, 0, -40, 620, 90, TextAnchor.MiddleCenter, false);
            }
            for (int i = 0; i < s.box.Count; i++, y -= 104)
            {
                var f = s.box[i];
                int k = i;
                Portrait(c, f.species, true, TL, 0, y - 12, 130, 80);
                Label(c, GameData.Fish[f.species].name, 28, White, TL, 152, y - 12, 330, 42);
                Label(c, $"{Kg(f.kg)} x ${Num(GameData.PriceToday(f.species, s.day), "0.00")}", 23, Soft, TL, 152, y - 52, 340, 34, TextAnchor.MiddleLeft, false);
                Label(c, Money(GameData.SaleValue(f.species, f.kg, s.day)), 30, Gold, TR, -150, y - 14, 200, 76, TextAnchor.MiddleRight);
                Button(c, "Jual", null, false, TR, 0, y - 22, 122, 60, () => SellOne(k));
                Rule(c, y - 103);
            }
            c.sizeDelta = new Vector2(0, -y);
            Label(body, "Total timbangan", 23, Soft, BL, 0, 60, 300, 34, TextAnchor.MiddleLeft, false);
            Label(body, Kg(s.BoxKg), 36, White, BL, 0, 10, 340, 50);
            Button(body, s.box.Count > 0 ? "Jual semua " + Money(s.BoxValue()) : "Belum ada ikan", "coin", true, BR, 0, 8, 440, 92, SellAll, s.box.Count > 0);
        }

        void SellOne(int i)
        {
            var s = SaveData.Current;
            if (i >= s.box.Count) return;
            int v = GameData.SaleValue(s.box[i].species, s.box[i].kg, s.day);
            s.box.RemoveAt(i);
            s.money += v;
            s.earned += v;
            s.Store();
            Sold(v);
        }

        void SellAll() { int v = SaveData.Current.SellAll(); if (v > 0) Sold(v); }

        void Sold(int v)
        {
            AudioHub.Instance.Play("cash");
            Toast($"Terjual. Uang tunai +{Money(v)}", "coin");
            Redraw();
        }

        // shop --------------------------------------------------------
        public void OpenShop() { trading = true; Show("Toko Alat Pancing", 980, FillShop); }

        void FillShop()
        {
            var s = SaveData.Current;
            subtitle.text = $"Uang tunai {Money(s.money)}";
            Tabs(new[] { "Umpan", "Joran", "Reel", "Senar", "Boks Es", "Perahu" }, shopTab, i => shopTab = i);
            var c = Scroll(body, 0, 72, 0, 0);
            float y = 0;
            if (shopTab == 0)
                for (int i = 0; i < GameData.Baits.Length; i++, y -= 134)
                {
                    var b = GameData.Baits[i];
                    int k = i;
                    Row(c, y, "bait", b.name, b.effect, b.pack == 0 ? "Selalu tersedia" : $"Persediaan {s.baits[i]}", s.bait == i);
                    if (b.pack > 0) Button(c, $"{b.pack} ekor  {Money(b.price)}", null, true, TR, 0, y - 32, 270, 70, () => { if (SaveData.Current.BuyBait(k)) Bought(GameData.Baits[k].name); }, s.money >= b.price);
                }
            else
            {
                int slot = shopTab - 1;
                for (int i = 0; i < GameData.All[slot].Length; i++, y -= 134)
                {
                    var g = GameData.All[slot][i];
                    int own = s.gear[slot], k = i;
                    Row(c, y, GameData.GearIcons[slot], g.name, g.effect, i == own ? "Dipakai" : i < own ? "Sudah diganti" : i > own + 1 ? "Beli tingkat sebelumnya dulu" : s.money < g.price ? $"Kurang {Money(g.price - s.money)}" : "Tersedia", i == own);
                    if (i > own) Button(c, Money(g.price), null, true, TR, 0, y - 32, 210, 70, () => Buy(slot, k), i == own + 1 && s.money >= g.price);
                }
            }
            c.sizeDelta = new Vector2(0, -y);
        }

        static void Row(Transform c, float y, string icon, string name, string effect, string state, bool active)
        {
            Icon(c, icon, active ? Mint : Soft, TL, 8, y - 38, 54);
            Label(c, name, 30, White, TL, 90, y - 14, 470, 42);
            Label(c, effect, 23, Soft, TL, 90, y - 52, 470, 32, TextAnchor.MiddleLeft, false);
            Label(c, state, 21, active ? Mint : Soft, TL, 90, y - 84, 470, 30, TextAnchor.MiddleLeft, false);
            Rule(c, y - 133);
        }

        void Buy(int slot, int level)
        {
            if (!SaveData.Current.BuyGear(slot, level)) return;
            if (slot == GameData.Boat) G.NewBoat();
            Bought(GameData.All[slot][level].name);
        }

        void Bought(string what)
        {
            AudioHub.Instance.Play("cash", .8f);
            Toast(what + " dibeli", "check");
            Redraw();
        }

        // bag ---------------------------------------------------------
        void OpenBag() => Show("Boks Es dan Perlengkapan", 980, FillBag);

        void FillBag()
        {
            var s = SaveData.Current;
            subtitle.text = $"{GameData.All[GameData.IceBox][s.gear[GameData.IceBox]].name}, {Kg(s.BoxKg)} dari {Num(s.BoxLimit, "0")} kg";
            var bar = Bar(body, TL, 0, 0, 884, 8, Mint);
            SetBar(bar, s.BoxKg / s.BoxLimit);
            bar.color = s.BoxKg > s.BoxLimit * .9f ? Alert : Mint;
            var c = Scroll(body, 0, 32, 0, 236);
            if (s.box.Count == 0) Label(c, "Belum ada ikan. Hasil tangkapan akan muncul di sini.", 26, Soft, TC, 0, -120, 700, 60, TextAnchor.MiddleCenter, false);
            for (int i = 0; i < s.box.Count; i++)
            {
                var f = s.box[i];
                var k = Img(c, Effects.Rounded(18), new Color(1, 1, 1, .045f), TL, i % 3 * 300, -(i / 3) * 218, 284, 202, "Fish card");
                Portrait(k.transform, f.species, true, TC, 0, -12, 220, 110);
                Label(k.transform, GameData.Fish[f.species].name, 23, White, BL, 18, 42, 250, 32);
                Label(k.transform, Kg(f.kg), 22, Soft, BL, 18, 12, 130, 30, TextAnchor.MiddleLeft, false);
                Label(k.transform, "\u2248 " + Money(GameData.SaleValue(f.species, f.kg, s.day)), 22, Gold, BR, -18, 12, 130, 30, TextAnchor.MiddleRight, false);
            }
            c.sizeDelta = new Vector2(0, Mathf.Ceil(s.box.Count / 3f) * 218);
            Rule(body, 0);
            for (int i = 0; i < 4; i++)
            {
                int slot = new[] { GameData.Rod, GameData.Reel, GameData.Line, GameData.Boat }[i];
                float x = i % 2 * 450, y = 142 - i / 2 * 76;
                Icon(body, GameData.GearIcons[slot], Mint, BL, x, y + 10, 38);
                Label(body, GameData.All[slot][s.gear[slot]].name, 25, White, BL, x + 56, y + 26, 380, 34);
                Label(body, GameData.All[slot][s.gear[slot]].effect, 20, Soft, BL, x + 56, y - 2, 380, 28, TextAnchor.MiddleLeft, false);
            }
            Icon(body, "bait", Mint, BL, 0, 6, 34);
            Label(body, $"Udang {s.baits[1]}   Layang {s.baits[2]}   Cumi {s.baits[3]}   Cacing tak terbatas", 23, Soft, BL, 56, 4, 800, 38, TextAnchor.MiddleLeft, false);
        }

        // guide -------------------------------------------------------
        void OpenBook() => Show("Panduan Ikan", 1240, FillBook);

        void FillBook()
        {
            var s = SaveData.Current;
            int found = 0;
            foreach (var n in s.caught) if (n > 0) found++;
            subtitle.text = $"{found} dari {GameData.Fish.Length} spesies ditemukan";
            var c = Scroll(body, 0, 0, 0, 0);
            for (int i = 0; i < GameData.Fish.Length; i++)
            {
                var f = GameData.Fish[i];
                bool known = s.caught[i] > 0;
                float x = i % 2 * 580, y = -(i / 2) * 206;
                Portrait(c, i, known, TL, x, y - 24, 210, 130);
                Label(c, known ? f.name : "Belum ditemukan", 29, White, TL, x + 232, y - 14, 330, 40);
                Label(c, f.rarity.ToString(), 21, GameData.RarityColor(f.rarity), TL, x + 232, y - 52, 330, 30);
                Label(c, f.habitat, 21, Soft, TL, x + 232, y - 80, 330, 56, TextAnchor.UpperLeft, false);
                if (known) Label(c, $"Rekor {Kg(s.best[i])}, {s.caught[i]} ekor", 21, Gold, TL, x + 232, y - 142, 330, 30, TextAnchor.MiddleLeft, false);
                if (i % 2 == 0) Rule(c, y - 196);
            }
            c.sizeDelta = new Vector2(0, 4 * 206);
        }

        // options -----------------------------------------------------
        void OpenSettings() => Show("Pengaturan", 900, FillSettings);

        void FillSettings()
        {
            var s = SaveData.Current;
            subtitle.text = "Perubahan langsung disimpan";
            Icon(body, "volume", Soft, TL, 0, -14, 40);
            Label(body, "Volume suara", 29, White, TL, 62, -8, 400, 52);
            void Step(float d) { s.volume = Mathf.Clamp01(Mathf.Round((s.volume + d) * 10) / 10); s.Store(); Redraw(); }
            Button(body, "\u2212", null, false, TR, -210, -4, 72, 64, () => Step(-.1f));
            Label(body, Mathf.RoundToInt(s.volume * 100) + "%", 29, White, TR, -80, -8, 122, 56, TextAnchor.MiddleCenter);
            Button(body, "+", null, false, TR, 0, -4, 72, 64, () => Step(.1f));
            Rule(body, -86);
            Icon(body, "water", Soft, TL, 0, -114, 40);
            Label(body, "Pantulan objek di air", 29, White, TL, 62, -100, 460, 44);
            Label(body, "Matikan bila gambar tersendat", 22, Soft, TL, 62, -140, 460, 32, TextAnchor.MiddleLeft, false);
            Button(body, s.reflections ? "Nyala" : "Mati", null, s.reflections, TR, 0, -108, 190, 64, () => { s.reflections = !s.reflections; s.Store(); Redraw(); });
            Rule(body, -196);
            Label(body, "Kontrol", 27, Gold, TL, 0, -222, 400, 40);
            string[,] k =
            {
                { "Bergerak dan menyetir", "Tuas kiri", "W A S D" }, { "Putar kamera", "Geser layar", "Tarik mouse" }, { "Aksi utama", "Tombol besar", "E" },
                { "Aksi kedua", "Tombol kecil", "F" }, { "Lempar dan gulung", "Tahan tombol besar", "Tahan Spasi" }, { "Ganti umpan", "Ketuk umpan", "B" }, { "Lompati waktu", "Ketuk jam", "Klik jam" },
            };
            for (int i = 0; i < k.GetLength(0); i++)
            {
                float y = -274 - i * 58;
                Label(body, k[i, 0], 24, White, TL, 0, y, 330, 48, TextAnchor.MiddleLeft, false);
                Label(body, k[i, 1], 24, Soft, TL, 340, y, 270, 48, TextAnchor.MiddleLeft, false);
                Label(body, k[i, 2], 24, Soft, TR, 0, y, 200, 48, TextAnchor.MiddleRight, false);
                Rule(body, y - 53);
            }
        }
    }
}
