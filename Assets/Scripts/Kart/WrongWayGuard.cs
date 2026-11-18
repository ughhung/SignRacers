using UnityEngine;

namespace SignRacers.Kart
{
    /// <summary>
    /// Puts a kart back on the road when it falls off, points the wrong way for too long, or is stuck.
    /// Put it on the same object as SphereKartController.
    /// The kart is placed on the road's center line, a set distance behind where it failed, facing forward.
    /// Without a track (the flat test scene) it goes back along the fixed Track Direction instead.
    /// </summary>
    [RequireComponent(typeof(SphereKartController))]
    public class WrongWayGuard : MonoBehaviour
    {
        private const float DropHeight = 1.2f;   // how far above the road the kart is put down

        [Tooltip("Used only when there is no KartTrackProgress (or no track). The flat test road runs along +Z.")]
        [SerializeField] private Vector3 trackDirection = Vector3.forward;

        [Header("Wrong way")]
        [Tooltip("Pointing more than this many degrees away from the track counts as the wrong way.")]
        [SerializeField] private float wrongWayAngle = 100f;
        [SerializeField] private float showMessageAfter = 0.8f;
        [Tooltip("Seconds of wrong way before the kart is put back on the road. 0 = never.")]
        [SerializeField] private float respawnAfter = 3f;

        [Header("Stuck")]
        [Tooltip("Slower than this counts as stuck.")]
        [SerializeField] private float stuckSpeed = 2f;
        [Tooltip("Seconds stuck before the kart is put back on the road. 0 = never.")]
        [SerializeField] private float stuckSeconds = 2.5f;

        [Header("Falling")]
        [Tooltip("Lower than the road by this much counts as fallen (for example after missing a jump).")]
        [SerializeField] private float fallDepth = 4f;

        [Header("Put back")]
        [Tooltip("After a fall, the kart goes this far back along the road. Make it longer than the ramp plus the run-up it needs.")]
        [SerializeField] private float backAfterFall = 70f;
        [Tooltip("After the wrong way or getting stuck, the kart goes this far back along the road.")]
        [SerializeField] private float backAfterStuck = 20f;

        private SphereKartController kart;
        private KartTrackProgress progress;
        private KartPathFollower owner;
        private float wrongTime;
        private float stuckTime;
        private float fallTime;

        private bool Tracking => progress != null && progress.IsTracking;

        private void Awake()
        {
            kart = GetComponent<SphereKartController>();
            progress = GetComponent<KartTrackProgress>();
        }

        private void Update()
        {
            // Not driving (waiting for the start, or finished): nothing to check.
            if (!kart.DrivingEnabled)
            {
                ResetTimers();
                return;
            }

            // Fell below the road, for example after missing a jump.
            bool fallen = Tracking && transform.position.y < progress.PointAhead(0f, 0f).y - fallDepth;
            fallTime = fallen ? fallTime + Time.deltaTime : 0f;
            if (fallTime > 0.4f)
            {
                PutBack(backAfterFall, "fell below the road");
                return;
            }

            Vector3 track = TrackForward();
            bool wrongWay = Vector3.Angle(kart.Forward, track) > wrongWayAngle;
            bool stuck = kart.IsGrounded && kart.Speed < stuckSpeed;

            wrongTime = wrongWay ? wrongTime + Time.deltaTime : 0f;
            stuckTime = stuck ? stuckTime + Time.deltaTime : 0f;

            if (respawnAfter > 0f && wrongTime >= respawnAfter) PutBack(backAfterStuck, "wrong way");
            else if (stuckSeconds > 0f && stuckTime >= stuckSeconds) PutBack(backAfterStuck, "stuck");
        }

        /// <summary>Clears the timers, for example when the kart is put on the start grid.</summary>
        public void ResetSafeSpots(Vector3 position) => ResetTimers();

        private void ResetTimers()
        {
            wrongTime = 0f;
            stuckTime = 0f;
            fallTime = 0f;
        }

        private Vector3 TrackForward() =>
            Tracking ? progress.TrackForward : Vector3.ProjectOnPlane(trackDirection, Vector3.up).normalized;

        /// <summary>Puts the kart on the road's center line this far behind where it is, facing forward, stopped.</summary>
        private void PutBack(float back, string reason)
        {
            Debug.Log($"[Guard] Put back on the road: {reason}, at {transform.position}.");
            Vector3 spot, forward;
            if (Tracking)
            {
                spot = progress.PointAhead(-back, 0f);
                forward = progress.DirectionAhead(-back);
            }
            else
            {
                forward = TrackForward();
                spot = transform.position - forward * back;
            }
            kart.PlaceAt(spot + Vector3.up * DropHeight, Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg);
            ResetTimers();
        }

        private void OnGUI()
        {
            if (owner == null) owner = GetComponent<KartPathFollower>();
            if (owner != null && owner.IsBot) return; // bots show no debug text
            if (wrongTime < showMessageAfter) return;
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.08f),
            };
            style.normal.textColor = new Color(1f, 0.25f, 0.2f);
            GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, Screen.height * 0.15f), "WRONG WAY", style);
        }
    }
}
