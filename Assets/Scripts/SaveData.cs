using System;
using System.Collections.Generic;
using UnityEngine;

namespace FishingSim
{
    [Serializable]
    public class CaughtFish { public int species; public float kg; }

    [Serializable]
    public class SaveData
    {
        public float money = 40;
        public int day = 1;
        public float hour = 6.6f;
        public float fuel = 12;
        public int[] gear = new int[5];         // indexed by GameData.Rod .. GameData.Boat
        public int[] baits = { 0, 5, 0, 0 };
        public int bait;
        public List<CaughtFish> box = new List<CaughtFish>();
        public int[] caught = new int[8];
        public float[] best = new float[8];
        public float earned;
        public float volume = .8f;
        public bool reflections = true;         // objects mirrored in the water by a short screen-space march

        const string Key = "fishing.save.v2";
        static SaveData current;
        public static SaveData Current => current ??= Load();

        static T[] Fit<T>(T[] a, int n) { a ??= new T[0]; if (a.Length != n) Array.Resize(ref a, n); return a; }

        static SaveData Load()
        {
            SaveData s = null;
            try { if (PlayerPrefs.HasKey(Key)) s = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key)); }
            catch (ArgumentException) { Debug.LogWarning("Save data is damaged. Starting a new game."); }
            s ??= new SaveData();
            s.gear = Fit(s.gear, GameData.All.Length);
            for (int i = 0; i < s.gear.Length; i++) s.gear[i] = Mathf.Clamp(s.gear[i], 0, GameData.All[i].Length - 1);
            s.baits = Fit(s.baits, GameData.Baits.Length);
            s.caught = Fit(s.caught, GameData.Fish.Length);
            s.best = Fit(s.best, GameData.Fish.Length);
            s.box ??= new List<CaughtFish>();
            s.box.RemoveAll(f => f == null || f.species < 0 || f.species >= GameData.Fish.Length || !(f.kg > 0));
            s.bait = Mathf.Clamp(s.bait, 0, GameData.Baits.Length - 1);
            if (!s.HasBait(s.bait)) s.bait = 0;
            s.fuel = Mathf.Clamp(s.fuel, 0, s.TankSize);
            return s;
        }

        public void Store()
        {
            if (DayNight.Instance) hour = DayNight.Instance.hour;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public float Value(int slot) => GameData.All[slot][gear[slot]].value;
        public float TankSize => GameData.Tank[gear[GameData.Boat]];
        public float BoxLimit => Value(GameData.IceBox);
        public float BoxKg { get { float t = 0; foreach (var f in box) t += f.kg; return t; } }
        public bool Fits(float kg) => BoxKg + kg <= BoxLimit + .001f;
        public bool HasBait(int i) => GameData.Baits[i].pack == 0 || baits[i] > 0;

        public void CycleBait()
        {
            do bait = (bait + 1) % GameData.Baits.Length; while (!HasBait(bait));
        }

        public void UseBait()
        {
            if (GameData.Baits[bait].pack == 0) return;
            baits[bait]--;
            if (baits[bait] <= 0) { baits[bait] = 0; bait = 0; }
        }

        public bool BuyGear(int slot, int level)
        {
            if (level != gear[slot] + 1 || level >= GameData.All[slot].Length || money < GameData.All[slot][level].price) return false;
            money -= GameData.All[slot][level].price;
            gear[slot] = level;
            Store();
            return true;
        }

        public bool BuyBait(int i)
        {
            var b = GameData.Baits[i];
            if (b.pack == 0 || money < b.price) return false;
            money -= b.price;
            baits[i] += b.pack;
            bait = i;
            Store();
            return true;
        }

        /// <summary>Fills the tank, or as much of it as the money allows. Returns litres bought.</summary>
        public float Refuel()
        {
            float litres = Mathf.Min(TankSize - fuel, Mathf.Floor(money / GameData.FuelPrice * 10) / 10);
            if (litres < .1f) return 0;
            fuel += litres;
            money = Mathf.Max(0, Mathf.Round((money - litres * GameData.FuelPrice) * 100) / 100);
            Store();
            return litres;
        }

        public int BoxValue() { int t = 0; foreach (var f in box) t += GameData.SaleValue(f.species, f.kg, day); return t; }

        public int SellAll()
        {
            int t = BoxValue();
            box.Clear();
            money += t;
            earned += t;
            Store();
            return t;
        }
    }
}
