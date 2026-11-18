using SignRacers.Kart;
using TMPro;
using UnityEngine;

namespace SignRacers.UI
{
    /// <summary>
    /// Pills above the power-up buttons that show what is affecting your kart right now: BOOST, SUPER BOOST, PENALTY, SLOWED, SHIELD, SLOW OTHERS, MAGNET, and a short SHOT HIT / SHOT BLOCKED / SHOT MISSED message after you fire a Shot.
    /// A pill is only visible while its effect is active, and shows the seconds left plus a shrinking bar.
    /// Each pill finds its own parts by name: "Seconds" (text) and "Timer/Fill" (bar). Lives on the Race HUD prefab.
    /// Build the parts with Sign Racers > Upgrade Effect Chips.
    /// </summary>
    public class EffectsHud : MonoBehaviour
    {
        [SerializeField] private GameObject boostChip;
        [SerializeField] private GameObject superBoostChip;
        [SerializeField] private GameObject penaltyChip;
        [SerializeField] private GameObject slowedChip;
        [SerializeField] private GameObject shieldChip;
        [SerializeField] private GameObject slowOthersChip;
        [SerializeField] private GameObject magnetChip;
        [SerializeField] private GameObject shotChip;

        private static readonly Color ShotHitColor = new Color(0.85f, 0.25f, 0.22f, 0.92f);
        private static readonly Color ShotBlockedColor = new Color(0.24f, 0.56f, 0.82f, 0.92f);
        private static readonly Color ShotMissedColor = new Color(0.45f, 0.45f, 0.48f, 0.92f);

        private sealed class Pill
        {
            public GameObject root;
            public TMP_Text seconds;
            public RectTransform fill;
            public int shown = -1;
            public TMP_Text label;
            public UnityEngine.UI.Image background;

            public Pill(GameObject chip)
            {
                root = chip;
                if (chip == null) return;
                background = chip.GetComponent<UnityEngine.UI.Image>();
                var l = chip.transform.Find("Label");
                if (l != null) label = l.GetComponent<TMP_Text>();
                var s = chip.transform.Find("Seconds");
                if (s != null) seconds = s.GetComponent<TMP_Text>();
                var f = chip.transform.Find("Timer/Fill");
                if (f != null) fill = (RectTransform)f;
            }

            public void Set(float left, float total)
            {
                if (root == null) return;
                bool on = left > 0f;
                if (root.activeSelf != on) root.SetActive(on);
                if (!on) { shown = -1; return; }

                if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(left / Mathf.Max(0.01f, total)), 1f);
                int sec = Mathf.CeilToInt(left);
                if (seconds != null && sec != shown) { shown = sec; seconds.text = sec + "s"; }
            }
        }

        private Pill boost, superBoost, penalty, slowed, shield, slowOthers, magnet, shot;
        private KartPathFollower kart;

        private void Awake()
        {
            boost = new Pill(boostChip);
            superBoost = new Pill(superBoostChip);
            penalty = new Pill(penaltyChip);
            slowed = new Pill(slowedChip);
            shield = new Pill(shieldChip);
            slowOthers = new Pill(slowOthersChip);
            magnet = new Pill(magnetChip);
            shot = new Pill(shotChip);
        }

        private void Update()
        {
            if (kart == null)
            {
                foreach (var k in KartPathFollower.All)
                {
                    if (k.IsBot || !k.HasStateAuthority) continue;
                    kart = k;
                    break;
                }
            }

            if (kart == null)
            {
                boost.Set(0, 1); superBoost.Set(0, 1); penalty.Set(0, 1); slowed.Set(0, 1); shield.Set(0, 1); slowOthers.Set(0, 1); magnet.Set(0, 1); shot.Set(0, 1);
                return;
            }
            boost.Set(kart.BoostLeft, kart.BoostTotal);
            superBoost.Set(kart.SuperBoostLeft, kart.SuperBoostTotal);
            penalty.Set(kart.PenaltyLeft, kart.PenaltyTotal);
            slowed.Set(kart.SlowedLeft, kart.SlowedTotal);
            shield.Set(kart.ShieldLeft, kart.ShieldTotal);
            slowOthers.Set(kart.SlowOthersLeft, kart.SlowOthersTotal);
            magnet.Set(kart.MagnetLeft, kart.MagnetTotal);
            ShowShotMessage();
        }

        private void ShowShotMessage()
        {
            float left = kart.ShotMessageLeft;
            if (left > 0f && shot.root != null)
            {
                var outcome = kart.LastShot;
                if (shot.label != null) shot.label.text = outcome == KartPathFollower.ShotOutcome.Hit ? "SHOT HIT" : outcome == KartPathFollower.ShotOutcome.Blocked ? "SHOT BLOCKED" : "SHOT MISSED";
                if (shot.background != null) shot.background.color = outcome == KartPathFollower.ShotOutcome.Hit ? ShotHitColor : outcome == KartPathFollower.ShotOutcome.Blocked ? ShotBlockedColor : ShotMissedColor;
            }
            shot.Set(left, kart.ShotMessageTotal);
            if (left > 0f && shot.seconds != null) shot.seconds.text = ""; // a message, not a countdown
        }
    }
}
