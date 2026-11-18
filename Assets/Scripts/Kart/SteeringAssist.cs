using UnityEngine;

namespace SignRacers.Kart
{
    /// <summary>
    /// Steering assist. Put it on the same object as SphereKartController (it needs KartTrackProgress too).
    /// With the assist on, the player's thumb no longer turns the kart. It slides a "line" across the road instead:
    /// hold right and the line moves right, hold left and it moves left. The assist then steers the kart along that line,
    /// through every curve, so the player can keep their attention on signing.
    /// Tick this component off in the Inspector (while playing too) to get plain manual steering back.
    /// </summary>
    [RequireComponent(typeof(SphereKartController))]
    public class SteeringAssist : MonoBehaviour
    {
        [Tooltip("0 = plain manual steering. 1 = the game follows the road completely. In between, both are mixed.")]
        [SerializeField, Range(0f, 1f)] private float strength = 1f;

        [Header("The line")]
        [Tooltip("How close to a wall the line may go. The line's limit is half the road width minus this, so it follows the road's width setting.")]
        [SerializeField] private float edgeMargin = 2.5f;
        [Tooltip("How fast the line slides across the road while the thumb is held, in units per second.")]
        [SerializeField] private float lateralSpeed = 8f;
        [Tooltip("When the thumb is let go, how fast the line eases back to the middle. 0 = it stays where it is.")]
        [SerializeField] private float returnToCenterSpeed = 1.5f;

        [Header("Steering")]
        [Tooltip("How far ahead the kart aims when slow. A short look-ahead hugs the line tightly.")]
        [SerializeField] private float lookAheadSlow = 8f;
        [Tooltip("How far ahead it aims at top speed. A longer look-ahead is smoother but cuts corners.")]
        [SerializeField] private float lookAheadFast = 20f;
        [Tooltip("The kart steers fully when it points this many degrees away from where it wants to go.")]
        [SerializeField] private float fullSteerAngle = 25f;

        [Header("Debug")]
        [SerializeField] private bool showDebugText = true;

        private KartTrackProgress progress;
        private KartPathFollower owner;
        private float line; // where the line is across the road: positive = right of the middle

        public float Line => line;

        /// <summary>How far from the middle of the road the line can go.</summary>
        private float maxLateral => Mathf.Max(1f, (progress != null ? progress.RoadHalfWidth : 8f) - edgeMargin);

        /// <summary>A bot sets this to true: it picks its line itself (BotLine) instead of using a thumb.</summary>
        public bool BotControlled { get; set; }
        /// <summary>The line a bot wants to drive on, measured from the middle of the road (positive = right).</summary>
        public float BotLine { get; set; }

        /// <summary>Put the line somewhere (for example the start-grid lane, so the kart doesn't swerve to the middle at the start).</summary>
        public void SetLine(float value) => line = Mathf.Clamp(value, -maxLateral, maxLateral);

        private void Awake() => progress = GetComponent<KartTrackProgress>();

        private void OnEnable() => line = 0f;

        /// <summary>Takes the player's thumb (-1 to 1) and returns the steer command the kart should use.</summary>
        public float Compute(float thumb, Vector3 kartForward, float speed, float deltaTime)
        {
            if (progress == null) progress = GetComponent<KartTrackProgress>();
            if (progress == null || !progress.IsTracking) return thumb; // no track here: manual steering

            if (BotControlled)
            {
                // A bot slides its line toward the lane it chose, a little more gently than a thumb would.
                line = Mathf.MoveTowards(line, Mathf.Clamp(BotLine, -maxLateral, maxLateral), lateralSpeed * 0.6f * deltaTime);
            }
            else
            {
                // Move the line with the thumb. Let go and it eases back toward the middle (if that is switched on).
                if (Mathf.Abs(thumb) > 0.1f)
                    line += thumb * lateralSpeed * deltaTime;
                else
                    line = Mathf.MoveTowards(line, 0f, returnToCenterSpeed * deltaTime);
                line = Mathf.Clamp(line, -maxLateral, maxLateral);
            }

            // Aim at a point on the line, ahead of the kart, and steer toward it.
            float look = Mathf.Lerp(lookAheadSlow, lookAheadFast, Mathf.Clamp01(speed / 35f));
            Vector3 aim = progress.PointAhead(look, line);
            Vector3 toAim = aim - transform.position;
            toAim.y = 0f;
            if (toAim.sqrMagnitude < 0.01f) return thumb;

            Vector3 flatForward = kartForward;
            flatForward.y = 0f;
            float angle = Vector3.SignedAngle(flatForward, toAim, Vector3.up); // positive = aim is to the right
            float command = Mathf.Clamp(angle / Mathf.Max(1f, fullSteerAngle), -1f, 1f);

            return BotControlled ? command : Mathf.Lerp(thumb, command, strength);
        }

        private void OnGUI()
        {
            if (owner == null) owner = GetComponent<KartPathFollower>();
            if (owner != null && owner.IsBot) return; // bots show no debug text
            if (!showDebugText || progress == null || !progress.IsTracking) return;
            int size = Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.035f);
            var style = new GUIStyle(GUI.skin.label) { fontSize = size };
            style.normal.textColor = new Color(1f, 0.95f, 0.5f);
            GUI.Label(new Rect(16, 16 + size * 3.2f, Screen.width - 32, 80), $"assist {strength:F1}   line {line:F1}", style);
        }
    }
}
