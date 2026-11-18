using SignRacers.Skins;
using TMPro;
using UnityEngine;

namespace SignRacers.UI
{
    /// <summary>
    /// Put it on a text inside the results screen (CoinsText, made by Sign Racers > Add Coins To HUD And Results).
    /// Shows "+N coins" for the race you just finished, and nothing if you earned none.
    /// The results panel fades in and out as a whole, so this only has to keep its own text right.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class ResultsCoinsText : MonoBehaviour
    {
        private TMP_Text text;
        private int shown = -1;

        private void Awake() => text = GetComponent<TMP_Text>();

        private void Update()
        {
            var local = RaceCoinAward.Local;
            int award = local != null ? local.CoinsThisRace : 0;
            if (award == shown) return;
            shown = award;
            text.text = award <= 0 ? "" : "+" + award + (award == 1 ? " coin" : " coins");
        }
    }
}
