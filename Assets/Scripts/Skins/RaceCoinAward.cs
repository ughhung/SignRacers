using SignRacers.Kart;
using SignRacers.Race;
using SignRacers.Signs;
using UnityEngine;
using SignRacers.Core;

namespace SignRacers.Skins
{
    /// <summary>
    /// Pays out coins at the end of a race: 1 coin for every correct sign (boosts, items, and every step of a Magnet).
    /// Put it on the Kart prefab. It only does anything on the kart this device drives (never bots or other players):
    /// it counts that kart's correct signs (AslPowerupSignSource.CorrectSigns), starts the count again at every countdown,
    /// and saves the coins once, the moment the kart crosses the finish line.
    /// A race you leave before finishing earns nothing, and the coins are written once per race, not once per sign.
    /// The race HUD (CoinHud) and the results screen (ResultsCoinsText) both read CoinsThisRace through Local.
    /// </summary>
    [RequireComponent(typeof(KartPathFollower))]
    [RequireComponent(typeof(AslPowerupSignSource))]
    public class RaceCoinAward : MonoBehaviour
    {
        /// <summary>The award of the kart this device drives, once it exists (null before that, and for bots and other players).</summary>
        public static RaceCoinAward Local { get; private set; }

        private KartPathFollower kart;
        private AslPowerupSignSource signs;
        private bool awarded;
        private int paidOut;

        /// <summary>Coins earned in this race so far. After the finish it is what was paid out, until the next countdown.</summary>
        public int CoinsThisRace => awarded ? paidOut : signs.CorrectSigns;

        private void Awake()
        {
            kart = GetComponent<KartPathFollower>();
            signs = GetComponent<AslPowerupSignSource>();
        }

        private void OnDestroy()
        {
            if (Local == this) Local = null;
        }

        private void Update()
        {
            var race = RaceManager.Instance;
            if (race == null) return;
            if (kart.Object == null || !kart.Object.IsValid) return; // not spawned yet
            if (kart.IsBot || !kart.HasStateAuthority) return;       // only the kart this device drives
            Local = this;

            // A new race is starting: forget the last one.
            if (race.State == RaceState.Countdown)
            {
                signs.ResetCorrectSigns();
                awarded = false;
                paidOut = 0;
                return;
            }

            if (kart.IsFinished && !awarded)
            {
                awarded = true;
                paidOut = signs.CorrectSigns;
                if (paidOut > 0) PlayerSave.AddCoins(paidOut);
                Debug.Log("[Coins] Race finished: +" + paidOut + " coins (total " + PlayerSave.Coins + ").");
            }
        }
    }
}
