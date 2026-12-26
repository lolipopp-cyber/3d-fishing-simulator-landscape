using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using static FishingSim.UiKit;

namespace FishingSim
{
    /// <summary>Chalk price list on the market wall. Rewritten once per game day.</summary>
    public class PriceBoard : MonoBehaviour
    {
        void Start() { Write(); DayNight.Instance.DayChanged += Write; }

        public void Write()
        {
            Clear(transform);
            var s = SaveData.Current;
            var chalk = new Color(.90f, .91f, .86f);
            Label(transform, "Harga ikan hari ini", 88, chalk, TL, 60, -34, 1000, 110);
            Label(transform, "per kg", 56, chalk, TR, -60, -40, 300, 100, TextAnchor.MiddleRight, false);
            for (int i = 0; i < GameData.Fish.Length; i++)
            {
                float x = i % 2 * 690 + 60, y = -190 - i / 2 * 155, now = GameData.PriceToday(i, s.day), was = GameData.PriceToday(i, s.day - 1);
                Label(transform, GameData.Fish[i].name, 60, chalk, TL, x, y, 430, 120, TextAnchor.MiddleLeft, false);
                Label(transform, "$" + now.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ','), 66, now >= was ? new Color(.62f, .92f, .66f) : new Color(1f, .68f, .58f), TL, x + 400, y, 220, 120, TextAnchor.MiddleRight);
            }
        }
    }
}
