using System;
using System.Collections.Generic;
using UnityEngine;

namespace FishingSim
{
    public enum Rarity { Umum, Langka, Epik, Legenda }

    public class FishSpecies
    {
        public string id, name, latin, info, habitat;
        public Rarity rarity;
        public float minKg, maxKg, pricePerKg, power, length;
        public float minDistance;       // cast distance in metres where it starts to appear
        public int minBait;             // lowest bait tier that attracts it
        public float day, dusk, night;  // spawn weights
    }

    public class Gear
    {
        public string name, effect;
        public int price;
        public float value;
        public Gear(string n, string e, int p, float v) { name = n; effect = e; price = p; value = v; }
    }

    public static class GameData
    {
        public static readonly FishSpecies[] Fish =
        {
            new FishSpecies { id="Nila", name="Ikan Nila", latin="Oreochromis niloticus", rarity=Rarity.Umum, minKg=.3f, maxKg=1.8f, pricePerKg=38, power=.28f, length=.42f, minDistance=0, minBait=0, day=1.0f, dusk=.7f, night=.4f,
                habitat="Dekat dermaga, segala waktu", info="Ikan tenang bergaris gelap. Sasaran terbaik untuk pemula." },
            new FishSpecies { id="Mas", name="Ikan Mas", latin="Cyprinus carpio", rarity=Rarity.Umum, minKg=.6f, maxKg=5f, pricePerKg=34, power=.36f, length=.60f, minDistance=0, minBait=0, day=.8f, dusk=.9f, night=.4f,
                habitat="Dekat dermaga, ramai saat senja", info="Bersisik besar keemasan dan bersungut. Tarikannya berat tetapi lambat." },
            new FishSpecies { id="KakapMerah", name="Kakap Merah", latin="Lutjanus campechanus", rarity=Rarity.Umum, minKg=1f, maxKg=8f, pricePerKg=62, power=.46f, length=.65f, minDistance=16, minBait=0, day=.6f, dusk=.8f, night=.5f,
                habitat="Lemparan 16 m ke atas", info="Ikan karang yang laku mahal di pasar pesisir." },
            new FishSpecies { id="Kerapu", name="Ikan Kerapu", latin="Epinephelus coioides", rarity=Rarity.Langka, minKg=2f, maxKg=14f, pricePerKg=82, power=.56f, length=.75f, minDistance=18, minBait=1, day=.4f, dusk=.6f, night=.7f,
                habitat="Karang, aktif senja dan malam", info="Begitu terkait, ia langsung menyelam ke celah batu." },
            new FishSpecies { id="Barakuda", name="Barakuda", latin="Sphyraena barracuda", rarity=Rarity.Langka, minKg=4f, maxKg=22f, pricePerKg=74, power=.68f, length=1.15f, minDistance=22, minBait=1, day=.5f, dusk=.6f, night=.2f,
                habitat="Lemparan 22 m ke atas, siang", info="Pemburu bergigi tajam. Lari pertamanya sangat kencang." },
            new FishSpecies { id="IkanPari", name="Ikan Pari", latin="Hemitrygon sp.", rarity=Rarity.Epik, minKg=8f, maxKg=45f, pricePerKg=58, power=.74f, length=1.1f, minDistance=15, minBait=1, day=.2f, dusk=.4f, night=.6f,
                habitat="Dasar berpasir, malam", info="Menempel di dasar laut. Hati-hati dengan duri ekornya." },
            new FishSpecies { id="TunaSiripBiru", name="Tuna Sirip Biru", latin="Thunnus thynnus", rarity=Rarity.Epik, minKg=40f, maxKg=220f, pricePerKg=30, power=.86f, length=1.8f, minDistance=30, minBait=2, day=.5f, dusk=.5f, night=.1f,
                habitat="Lemparan 30 m ke atas, siang dan senja", info="Perenang tercepat di perairan ini. Siapkan senar kuat." },
            new FishSpecies { id="HiuMartil", name="Hiu Martil", latin="Sphyrna mokarran", rarity=Rarity.Legenda, minKg=150f, maxKg=450f, pricePerKg=26, power=1.0f, length=3.0f, minDistance=32, minBait=2, day=.02f, dusk=.12f, night=.35f,
                habitat="Lemparan 32 m ke atas, malam", info="Penguasa perairan malam. Ikan bos yang jarang terlihat." },
        };

        public static readonly Gear[] Rods =
        {
            new Gear("Joran Bambu", "Lemparan 24 m", 0, 24), new Gear("Joran Fiber", "Lemparan 32 m", 450, 32),
            new Gear("Joran Karbon", "Lemparan 40 m", 1800, 40), new Gear("Joran Samudra", "Lemparan 46 m", 6000, 46),
        };
        public static readonly Gear[] Lines =
        {
            new Gear("Senar Nilon 8 lb", "Kekuatan 1,0x", 0, 1f), new Gear("Senar Mono 20 lb", "Kekuatan 1,35x", 350, 1.35f),
            new Gear("Senar PE 40 lb", "Kekuatan 1,8x", 1500, 1.8f), new Gear("Senar Baja 80 lb", "Kekuatan 2,4x", 5200, 2.4f),
        };
        public static readonly Gear[] Baits =
        {
            new Gear("Cacing", "Ikan umum", 0, 1f), new Gear("Udang Segar", "Menarik ikan langka", 300, 1.35f),
            new Gear("Lure Minnow", "Menarik tuna dan hiu", 1600, 1.8f), new Gear("Lure Emas", "Ikan langka dan besar", 4800, 2.5f),
        };
        public static readonly Gear[][] All = { Rods, Lines, Baits };
        public static readonly string[] GearNames = { "JORAN", "SENAR", "UMPAN" };

        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Umum => new Color(.62f, .78f, .84f), Rarity.Langka => new Color(.36f, .72f, 1f),
            Rarity.Epik => new Color(.80f, .52f, 1f), _ => new Color(1f, .74f, .24f),
        };

        /// <summary>Weighted pick from species that match distance, bait, and time of day.</summary>
        public static FishSpecies Pick(float distance, int bait, DayPhase phase)
        {
            float total = 0;
            var pool = new List<(FishSpecies f, float w)>();
            foreach (var f in Fish)
            {
                if (distance < f.minDistance || bait < f.minBait) continue;
                float w = phase == DayPhase.Malam ? f.night : phase == DayPhase.Senja ? f.dusk : f.day;
                if (f.rarity != Rarity.Umum) w *= Baits[bait].value; else w /= Mathf.Sqrt(Baits[bait].value);
                pool.Add((f, w));
                total += w;
            }
            float r = UnityEngine.Random.value * total;
            foreach (var (f, w) in pool) { if (r <= w) return f; r -= w; }
            return pool[pool.Count - 1].f;
        }
    }

    [Serializable]
    public class SaveData
    {
        public int coins;
        public int[] gear = { 0, 0, 0 };
        public int[] caught = new int[8];
        public float[] best = new float[8];
        public float volume = .8f;
        public bool reflections;        // mirrored scenery; costs a second render of the world

        const string Key = "fishing.save.v1";
        static SaveData current;
        public static SaveData Current => current ??= Load();

        static SaveData Load()
        {
            var s = PlayerPrefs.HasKey(Key) ? JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key)) : null;
            s ??= new SaveData();
            if (s.gear == null || s.gear.Length != 3) s.gear = new int[3];
            for (int i = 0; i < 3; i++) s.gear[i] = Mathf.Clamp(s.gear[i], 0, GameData.All[i].Length - 1);
            if (s.caught == null) s.caught = new int[0];
            if (s.best == null) s.best = new float[0];
            if (s.caught.Length != GameData.Fish.Length) Array.Resize(ref s.caught, GameData.Fish.Length);
            if (s.best.Length != GameData.Fish.Length) Array.Resize(ref s.best, GameData.Fish.Length);
            return s;
        }

        public void Store()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
