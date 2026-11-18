using SignRacers.Track;
using UnityEngine;

namespace SignRacers.Kart
{
    /// <summary>
    /// Works out where this kart is on the track, every frame. Put it on the same object as SphereKartController.
    /// It finds the closest point on the track's center line and reports:
    ///   Distance       how far along the lap (0 to the track length)
    ///   TotalDistance  distance counting laps (can be negative just behind the start line)
    ///   Lateral        how far from the center line; positive is to the right
    ///   TrackForward   which way the road points here
    ///   LapsCompleted  laps finished, counted from the furthest point ever reached (so driving backward and forward again never counts twice)
    /// It only looks near where the kart was last frame, so a kart can't snap to another part of the track that happens to be close
    /// (the gaps between the hand's fingers, for example). If it ever loses the kart, it searches the whole track once.
    /// Later stages use this for race positions, the steering assist, and bots.
    /// </summary>
    public class KartTrackProgress : MonoBehaviour
    {
        [SerializeField] private TrackPath track;

        [Tooltip("How far either side of last frame's spot to look. Must be more than the farthest the kart moves in one frame.")]
        [SerializeField] private float searchHalfWindow = 40f;
        [Tooltip("If the closest point found is farther than this from the kart, search the whole track.")]
        [SerializeField] private float lostDistance = 30f;
        [SerializeField] private bool showDebugText = true;

        private const float CoarseStep = 2f;
        private const float FineStep = 0.25f;

        private int lapIndex;
        private KartPathFollower owner;
        private TrackShortcut shortcut;   // the shortcut the kart is on right now, or null for the main track
        private float pathDistance;       // how far along that shortcut

        public bool IsTracking { get; private set; }
        /// <summary>Along the lap, 0 to TrackLength.</summary>
        public float Distance { get; private set; }
        /// <summary>Distance counting laps. Goes up by TrackLength each lap.</summary>
        public float TotalDistance { get; private set; }
        /// <summary>The furthest TotalDistance reached so far. Use this for race positions and lap counting.</summary>
        public float BestTotalDistance { get; private set; }
        /// <summary>Sideways from the center line. Positive is to the right.</summary>
        public float Lateral { get; private set; }
        /// <summary>The road's direction here, flat on the ground.</summary>
        public Vector3 TrackForward { get; private set; } = Vector3.forward;

        /// <summary>Half the road width of the loaded track.</summary>
        public float RoadHalfWidth => track != null ? track.RoadWidth * 0.5f : 8f;
        public float TrackLength => track != null && track.IsValid ? track.TotalLength : 0f;
        public int LapsCompleted => TrackLength > 0f ? Mathf.Max(0, Mathf.FloorToInt(BestTotalDistance / TrackLength)) : 0;

        /// <summary>A point on the road ahead of the kart, shifted sideways by lateral (positive = right). Used by the steering assist later.</summary>
        public Vector3 PointAhead(float metersAhead, float lateral)
        {
            if (!IsTracking) return transform.position;
            Vector3 center = PathPoint(metersAhead, out Vector3 forward);
            return center + SideOf(forward) * lateral;
        }

        /// <summary>The road's direction some meters ahead of the kart.</summary>
        public Vector3 DirectionAhead(float metersAhead)
        {
            if (!IsTracking) return TrackForward;
            PathPoint(metersAhead, out Vector3 forward);
            return Flat(forward);
        }

        /// <summary>A point on the center line some meters ahead. On a shortcut it follows the shortcut, then carries on along the main track once the shortcut ends.</summary>
        private Vector3 PathPoint(float metersAhead, out Vector3 forward)
        {
            if (shortcut == null) return track.GetPosition(Distance + metersAhead, out forward);

            float d = pathDistance + metersAhead;
            if (d <= shortcut.TotalLength) return shortcut.GetPosition(d, out forward);
            return track.GetPosition(shortcut.EndDistance + d - shortcut.TotalLength, out forward);
        }

        /// <summary>Angle between a direction and the road (0 = same way, 180 = straight back).</summary>
        public float AngleToTrack(Vector3 direction) => Vector3.Angle(Flat(direction), TrackForward);

        /// <summary>Forget where the kart was, so the next frame searches the whole track. Call after a long teleport.</summary>
        public void ResetTracking()
        {
            IsTracking = false;
            BestTotalDistance = 0f;
        }

        private void Update()
        {
            if (track == null) track = FindFirstObjectByType<TrackPath>();
            if (track == null) { IsTracking = false; return; }

            track.EnsureBuilt();
            if (!track.IsValid) { IsTracking = false; return; }

            float length = track.TotalLength;
            Vector3 position = transform.position;
            float found, distanceSq;
            bool first = !IsTracking;

            if (first)
            {
                found = SearchAll(position, length, out distanceSq);
            }
            else
            {
                found = Refine(position, Search(position, Distance, searchHalfWindow, CoarseStep, out _), out distanceSq);
                if (Mathf.Sqrt(distanceSq) > lostDistance)
                    found = SearchAll(position, length, out distanceSq);
            }

            // On a shortcut? Then use the shortcut's line, and count the main-track distance it skips.
            shortcut = null;
            foreach (var candidate in TrackShortcut.All)
            {
                float along = candidate.Nearest(position, out float shortcutSq);
                if (shortcutSq >= distanceSq - 1f || shortcutSq > 144f) continue;
                shortcut = candidate;
                pathDistance = along;
                distanceSq = shortcutSq;
                found = candidate.MapToMain(along);
            }

            float wrapped = Mathf.Repeat(found, length);

            if (first)
            {
                // Just behind the start line counts as the lap before, so the first crossing isn't a lap.
                lapIndex = wrapped > length * 0.5f ? -1 : 0;
            }
            else
            {
                float delta = wrapped - Distance;
                if (delta < -length * 0.5f) lapIndex++;        // crossed the start line going forward
                else if (delta > length * 0.5f) lapIndex--;    // crossed it going backward
            }

            Distance = wrapped;
            TotalDistance = lapIndex * length + wrapped;
            if (first) BestTotalDistance = TotalDistance;
            else BestTotalDistance = Mathf.Max(BestTotalDistance, TotalDistance);

            Vector3 forward;
            Vector3 center = shortcut != null ? shortcut.GetPosition(pathDistance, out forward) : track.GetPosition(wrapped, out forward);
            TrackForward = Flat(forward);
            Lateral = Vector3.Dot(position - center, SideOf(forward));
            IsTracking = true;
        }

        private float SearchAll(Vector3 position, float length, out float bestSq)
        {
            float coarse = Search(position, length * 0.5f, length * 0.5f, CoarseStep * 2f, out _);
            return Refine(position, coarse, out bestSq);
        }

        private float Refine(Vector3 position, float around, out float bestSq)
        {
            return Search(position, around, CoarseStep * 2f, FineStep, out bestSq);
        }

        private float Search(Vector3 position, float center, float half, float step, out float bestSq)
        {
            float best = center;
            bestSq = float.MaxValue;
            for (float d = center - half; d <= center + half; d += step)
            {
                Vector3 p = track.GetPosition(d, out _);
                float dx = p.x - position.x, dz = p.z - position.z;
                float sq = dx * dx + dz * dz;
                if (sq < bestSq) { bestSq = sq; best = d; }
            }
            return best;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        private static Vector3 SideOf(Vector3 forward)
        {
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            return side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
        }

        private void OnGUI()
        {
            if (owner == null) owner = GetComponent<KartPathFollower>();
            if (owner != null && owner.IsBot) return; // bots show no debug text
            if (!showDebugText || !IsTracking) return;
            int size = Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) * 0.035f);
            var style = new GUIStyle(GUI.skin.label) { fontSize = size };
            style.normal.textColor = Color.white;
            string text = $"lap {LapsCompleted + 1}   {Distance:F0} / {TrackLength:F0}   side {Lateral:F1}";
            GUI.Label(new Rect(16, 16 + size * 1.6f, Screen.width - 32, 80), text, style);
        }
    }
}
