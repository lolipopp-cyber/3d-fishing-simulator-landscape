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
        public int minBait;             // lowest bait that attracts it
        public float day, dusk, night;  // activity by time of day
        public float[] zone;            // weight in each entry of GameData.Zones
    }

    public class Gear
    {
        public string name, effect;
        public int price;
        public float value;
        public Gear(string n, string e, int p, float v) { name = n; effect = e; price = p; value = v; }
    }

    public class Bait
    {
        public string name, effect;
        public int price, pack;         // pack 0 means unlimited
        public float rare;              // multiplies the weight of uncommon species
        public Bait(string n, string e, int p, int k, float r) { name = n; effect = e; price = p; pack = k; rare = r; }
    }

    public class Zone
    {
        public string name;
        public Vector2 centre;
        public float radius, depth;
        public Zone(string n, float x, float z, float r, float d) { name = n; centre = new Vector2(x, z); radius = r; depth = d; }
    }

    public static class GameData
    {
        public static readonly Zone[] Zones =
        {
            new Zone("Dermaga Dangkal", 5, 12, 30, 5), new Zone("Gugusan Karang", -70, 60, 40, 9),
            new Zone("Bangkai Kapal Tua", 105, 60, 40, 13), new Zone("Laut Dalam", 0, 190, 58, 60),
        };

        public static readonly FishSpecies[] Fish =
        {
            new FishSpecies { id="Nila", name="Ikan Nila", latin="Oreochromis niloticus", rarity=Rarity.Umum, minKg=.3f, maxKg=1.8f, pricePerKg=5, power=.28f, length=.42f, minBait=0, day=1.0f, dusk=.7f, night=.4f, zone=new[]{1f,.05f,0,0},
                habitat="Dermaga Dangkal", info="Ikan tenang bergaris gelap. Sasaran terbaik untuk pemula." },
            new FishSpecies { id="Mas", name="Ikan Mas", latin="Cyprinus carpio", rarity=Rarity.Umum, minKg=.6f, maxKg=5f, pricePerKg=5, power=.36f, length=.60f, minBait=0, day=.8f, dusk=.9f, night=.4f, zone=new[]{.9f,0,0,0},
                habitat="Dermaga Dangkal, ramai saat senja", info="Bersisik besar keemasan dan bersungut. Tarikannya berat tetapi lambat." },
            new FishSpecies { id="KakapMerah", name="Kakap Merah", latin="Lutjanus campechanus", rarity=Rarity.Umum, minKg=1f, maxKg=8f, pricePerKg=12, power=.46f, length=.65f, minBait=0, day=.7f, dusk=.9f, night=.6f, zone=new[]{.12f,1f,.7f,.1f},
                habitat="Gugusan Karang", info="Ikan karang yang laku mahal di pasar pesisir." },
            new FishSpecies { id="Kerapu", name="Ikan Kerapu", latin="Epinephelus coioides", rarity=Rarity.Langka, minKg=2f, maxKg=14f, pricePerKg=17, power=.56f, length=.75f, minBait=1, day=.5f, dusk=.7f, night=.8f, zone=new[]{0,.7f,1f,0},
                habitat="Karang dan bangkai kapal", info="Begitu terkait, ia langsung menyelam ke celah batu." },
            new FishSpecies { id="Barakuda", name="Barakuda", latin="Sphyraena barracuda", rarity=Rarity.Langka, minKg=4f, maxKg=22f, pricePerKg=9, power=.68f, length=1.15f, minBait=1, day=.6f, dusk=.7f, night=.25f, zone=new[]{0,.3f,.9f,.5f},
                habitat="Bangkai Kapal Tua, siang", info="Pemburu bergigi tajam. Lari pertamanya sangat kencang." },
            new FishSpecies { id="IkanPari", name="Ikan Pari", latin="Hemitrygon sp.", rarity=Rarity.Epik, minKg=8f, maxKg=45f, pricePerKg=6, power=.74f, length=1.1f, minBait=1, day=.25f, dusk=.45f, night=.7f, zone=new[]{.04f,.7f,.6f,0},
                habitat="Dasar berpasir, malam", info="Menempel di dasar laut. Hati-hati dengan duri ekornya." },
            new FishSpecies { id="TunaSiripBiru", name="Tuna Sirip Biru", latin="Thunnus thynnus", rarity=Rarity.Epik, minKg=40f, maxKg=220f, pricePerKg=14, power=.86f, length=1.8f, minBait=2, day=.6f, dusk=.6f, night=.15f, zone=new[]{0,0,.03f,1f},
                habitat="Laut Dalam, siang dan senja", info="Perenang tercepat di perairan ini. Siapkan senar kuat dan boks es besar." },
            new FishSpecies { id="HiuMartil", name="Hiu Martil", latin="Sphyrna mokarran", rarity=Rarity.Legenda, minKg=150f, maxKg=450f, pricePerKg=7, power=1.0f, length=3.0f, minBait=2, day=.03f, dusk=.14f, night=.4f, zone=new[]{0,0,.05f,1f},
                habitat="Laut Dalam, malam", info="Penguasa perairan malam. Ikan bos yang jarang terlihat." },
        };

        public const int Rod = 0, Reel = 1, Line = 2, IceBox = 3, Boat = 4;
        public static readonly string[] GearNames = { "Joran", "Reel", "Senar", "Boks Es", "Perahu" };
        public static readonly string[] GearIcons = { "rod", "spool", "line", "ice", "boat" };
        public static readonly Gear[][] All =
        {
            new[] { new Gear("Joran Bambu", "Lemparan 24 m", 0, 24), new Gear("Joran Fiber", "Lemparan 32 m", 160, 32), new Gear("Joran Karbon", "Lemparan 40 m", 620, 40), new Gear("Joran Samudra", "Lemparan 46 m", 1900, 46) },
            new[] { new Gear("Reel Kayu", "Tarikan 1,0x", 0, 1f), new Gear("Reel Spinning", "Tarikan 1,2x", 140, 1.2f), new Gear("Reel Baja", "Tarikan 1,45x", 540, 1.45f), new Gear("Reel Trolling", "Tarikan 1,75x", 1700, 1.75f) },
            new[] { new Gear("Nilon 8 lb", "Kekuatan 1,0x", 0, 1f), new Gear("Mono 20 lb", "Kekuatan 1,35x", 90, 1.35f), new Gear("PE 40 lb", "Kekuatan 1,8x", 420, 1.8f), new Gear("Baja 80 lb", "Kekuatan 2,4x", 1500, 2.4f) },
            new[] { new Gear("Boks Styrofoam", "Muat 40 kg", 0, 40), new Gear("Boks Fiber", "Muat 100 kg", 240, 100), new Gear("Boks Palka", "Muat 260 kg", 850, 260), new Gear("Palka Berpendingin", "Muat 600 kg", 2600, 600) },
            new[] { new Gear("Perahu Kayu", "6 m/s, tangki 20 L", 0, 6f), new Gear("Kapal Motor Bahari", "13 m/s, tangki 60 L", 5200, 13f) },
        };
        public static readonly float[] Tank = { 20, 60 };
        public static readonly float[] Burn = { .10f, .17f };       // litres per second at full throttle
        public const float FuelPrice = 1.6f;

        public static readonly Bait[] Baits =
        {
            new Bait("Cacing", "Ikan umum", 0, 0, 1f), new Bait("Udang Hidup", "Menarik ikan langka", 24, 10, 1.5f),
            new Bait("Ikan Layang Hidup", "Menarik tuna dan hiu", 48, 6, 2.2f), new Bait("Cumi Hidup", "Ikan langka dan besar", 95, 6, 3.2f),
        };

        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Umum => new Color(.66f, .80f, .85f), Rarity.Langka => new Color(.45f, .76f, 1f),
            Rarity.Epik => new Color(.82f, .60f, 1f), _ => new Color(1f, .76f, .32f),
        };

        public static int ZoneAt(Vector3 p)
        {
            for (int i = 0; i < Zones.Length; i++) if ((new Vector2(p.x, p.z) - Zones[i].centre).magnitude < Zones[i].radius) return i;
            return -1;
        }

        /// <summary>How strongly a species shows up in a zone with a bait at a time of day.</summary>
        public static float Weight(FishSpecies f, int zone, int bait, DayPhase phase)
        {
            if (bait < f.minBait) return 0;
            float w = f.zone[zone] * (phase == DayPhase.Malam ? f.night : phase == DayPhase.Senja ? f.dusk : f.day);
            return f.rarity == Rarity.Umum ? w / Mathf.Sqrt(Baits[bait].rare) : w * Baits[bait].rare;
        }

        /// <summary>Weighted pick. A school near the hook makes its own species far more likely.</summary>
        public static FishSpecies Pick(int zone, int bait, DayPhase phase, FishSpecies school)
        {
            if (zone < 0) zone = 0;
            float total = 0;
            var pool = new List<(FishSpecies f, float w)>();
            foreach (var f in Fish)
            {
                float w = Weight(f, zone, bait, phase) * (f == school ? 6 : 1);
                if (w <= 0) continue;
                pool.Add((f, w));
                total += w;
            }
            if (pool.Count == 0) return Fish[2];
            float r = Random.value * total;
            foreach (var (f, w) in pool) { if (r <= w) return f; r -= w; }
            return pool[pool.Count - 1].f;
        }

        // ------------------------------------------------------------ daily market
        /// <summary>Price multiplier for a species on a day, the same every time it is asked.</summary>
        public static float Demand(int species, int day)
        {
            uint h = (uint)(day * 73856093) ^ (uint)((species + 3) * 19349663);
            h = (h ^ (h >> 13)) * 1274126177u;
            float r = ((h ^ (h >> 16)) & 0xffff) / 65535f;
            return .75f + r * .60f;
        }

        public static float PriceToday(int species, int day) => Mathf.Round(Fish[species].pricePerKg * Demand(species, day) * 10) / 10;
        public static int SaleValue(int species, float kg, int day) => Mathf.Max(1, Mathf.RoundToInt(kg * PriceToday(species, day)));
        public static int IndexOf(FishSpecies f) => System.Array.IndexOf(Fish, f);
    }
}
