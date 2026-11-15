using SignRacers.Race;
using UnityEngine;

namespace SignRacers.Kart
{
    /// <summary>
    /// Makes a bot kart race: it drives a little slower or faster than the base speed (its skill), takes
    /// a boost every so often, uses the items it picks up, and speeds up or eases off to stay close to the player
    /// (so the race stays tight). Added to bot karts by GameBootstrap when Solo starts, so the bot prefab
    /// needs nothing extra. Bots only exist offline, where this device owns every kart.
    /// </summary>
    [RequireComponent(typeof(KartPathFollower))]
    public class BotDriver : MonoBehaviour
    {
        [Tooltip("Speed multiplier before catching up or easing off. 1 = same as an unboosted player.")]
        [SerializeField] private float skill = 1f;
        [Tooltip("How much the speed may change to stay near the player. 0.12 = up to 12% faster or slower.")]
        [SerializeField] private float rubberBand = 0.12f;
        [Tooltip("Distance from the player (in units) at which the catch-up effect is at full strength.")]
        [SerializeField] private float rubberBandDistance = 150f;
        [SerializeField] private Vector2 secondsBetweenBoosts = new Vector2(7f, 14f);
        [SerializeField] private Vector2 secondsBeforeUsingItem = new Vector2(2f, 6f);

        [Header("Lanes")]
        [Tooltip("The bot picks a new lane to drive in, somewhere between minus this and plus this, measured from the centre line.")]
        [SerializeField] private float laneRange = 5f;
        [Tooltip("How long a bot stays on one line before choosing another.")]
        [SerializeField] private Vector2 secondsBetweenLaneChanges = new Vector2(2.5f, 6f);
        [Tooltip("1 steers as hard as a player at full lock. Lower is lazier, and looks less twitchy.")]
        [SerializeField, Range(0.1f, 1f)] private float steerStrength = 0.6f;
        [Tooltip("When choosing a lane, the bot avoids lanes this close to a kart just ahead of it.")]
        [SerializeField] private float avoidWidth = 2.6f;
        [Tooltip("A kart this far ahead (along the road) counts as being in the way.")]
        [SerializeField] private float avoidLookAhead = 25f;

        private KartPathFollower kart;
        private KartPathFollower player;
        private float nextBoostAt = -1f;
        private float nextItemAt = -1f;
        private float targetLane;
        private float nextLaneChangeAt = -1f;

        private void Awake() => kart = GetComponent<KartPathFollower>();

        /// <summary>Called when the bot is created: skill about 1 is even with the player, lower is easier.</summary>
        public void Setup(float botSkill, string botName)
        {
            skill = botSkill;
            if (kart == null) kart = GetComponent<KartPathFollower>();
            kart.BotName = botName;
        }

        private void Update()
        {
            if (kart == null || kart.Object == null || !kart.Object.IsValid || !kart.HasStateAuthority) return;

            var race = RaceManager.Instance;
            if (race == null || race.State != RaceState.Racing)
            {
                // Not racing (waiting, countdown, results): reset, so each race schedules fresh.
                nextBoostAt = nextItemAt = nextLaneChangeAt = -1f;
                kart.SpeedScale = skill;
                kart.SetBotSteer(0f);
                return;
            }

            float now = Time.time;

            // Keep the race close.
            if (player == null) player = FindPlayer();
            float band = 0f;
            if (player != null)
            {
                float gap = player.Distance - kart.Distance; // positive = the player is ahead
                band = Mathf.Clamp(gap / rubberBandDistance, -1f, 1f) * rubberBand;
            }
            kart.SpeedScale = skill * (1f + band);

            DriveLanes(now);

            // An occasional boost, like a player getting a sign right.
            if (nextBoostAt < 0f) nextBoostAt = now + Random.Range(secondsBetweenBoosts.x, secondsBetweenBoosts.y);
            else if (now >= nextBoostAt)
            {
                kart.BotBoost();
                nextBoostAt = now + Random.Range(secondsBetweenBoosts.x, secondsBetweenBoosts.y);
            }

            // Use items a few seconds after picking them up.
            if (kart.ItemCount > 0)
            {
                if (nextItemAt < 0f) nextItemAt = now + Random.Range(secondsBeforeUsingItem.x, secondsBeforeUsingItem.y);
                else if (now >= nextItemAt)
                {
                    kart.BotUseItem();
                    nextItemAt = -1f;
                }
            }
            else nextItemAt = -1f;
        }

        /// <summary>Every few seconds pick a new line to follow (steering around karts just ahead), and steer toward it.</summary>
        private void DriveLanes(float now)
        {
            if (nextLaneChangeAt < 0f || now >= nextLaneChangeAt)
            {
                targetLane = PickLane();
                nextLaneChangeAt = now + Random.Range(secondsBetweenLaneChanges.x, secondsBetweenLaneChanges.y);
            }

            float error = targetLane - kart.LaneOffset;
            float steer = Mathf.Abs(error) < 0.25f ? 0f : Mathf.Clamp(error / 1.5f, -1f, 1f) * steerStrength;
            kart.SetBotSteer(steer);
        }

        /// <summary>A few random lanes are tried; the first one that isn't right behind another kart wins. If they are all blocked, the last one tried is used.</summary>
        private float PickLane()
        {
            float lane = kart.LaneOffset;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                lane = Random.Range(-laneRange, laneRange);
                bool blocked = false;
                foreach (var other in KartPathFollower.All)
                {
                    if (other == kart || other.Object == null || !other.Object.IsValid) continue;
                    float ahead = other.Distance - kart.Distance;
                    if (ahead > 0f && ahead < avoidLookAhead && Mathf.Abs(other.LaneOffset - lane) < avoidWidth)
                    {
                        blocked = true;
                        break;
                    }
                }
                if (!blocked) return lane;
            }
            return lane;
        }

        private static KartPathFollower FindPlayer()
        {
            foreach (var k in KartPathFollower.All)
                if (!k.IsBot && k.HasStateAuthority) return k;
            return null;
        }
    }
}
