using SignRacers.Skins;
using TMPro;
using UnityEngine;
using SignRacers.Core;

namespace SignRacers.UI
{
    /// <summary>
    /// The one coin box script (on the CoinBox prefab, which the race HUD, the home screen and the Locker all use).
    /// SavedTotal: the coins you own (home screen, Locker). It updates when PlayerSave announces a change.
    /// ThisRace: the coins earned in this race so far (race HUD). It checks every frame, because the count comes from the kart.
    /// The coin icon pops a little each time the number goes up.
    /// </summary>
    public class CoinDisplay : MonoBehaviour
    {
        public enum Source { SavedTotal, ThisRace }

        private const float PopSeconds = 0.3f;

        [SerializeField] private Source source = Source.SavedTotal;
        [SerializeField] private TMP_Text countText;
        [Tooltip("The coin icon. It pops when the number goes up.")]
        [SerializeField] private RectTransform icon;

        private int shown = -1;
        private float poppedAt = -10f;

        private void OnEnable()
        {
            shown = -1; // the first number after switching on never pops
            if (source != Source.SavedTotal) return;
            PlayerSave.CoinsChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => PlayerSave.CoinsChanged -= Refresh;

        private void Update()
        {
            if (source == Source.ThisRace) Refresh();

            if (icon != null)
            {
                float k = 1f - Mathf.Clamp01((Time.unscaledTime - poppedAt) / PopSeconds);
                float scale = 1f + 0.35f * k * k;
                icon.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void Refresh()
        {
            int count = Read();
            if (count == shown) return;
            if (shown >= 0 && count > shown) poppedAt = Time.unscaledTime;
            shown = count;
            if (countText != null) countText.text = count.ToString();
        }

        private int Read()
        {
            if (source == Source.SavedTotal) return PlayerSave.Coins;
            var award = RaceCoinAward.Local;
            return award != null ? award.CoinsThisRace : 0;
        }
    }
}
