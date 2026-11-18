using System.Collections.Generic;
using UnityEngine;

namespace SignRacers.Track
{
    /// <summary>
    /// A stretch of road that is missing: no road surface and no solid floor, so karts have to jump it (the walls stay).
    /// Put it on an empty object and set where it starts and how long it is. A red box in the Scene view shows where it is.
    /// Karts that fall in are put back on a safe spot by the WrongWayGuard.
    /// </summary>
    [ExecuteAlways]
    public class TrackGap : MonoBehaviour
    {
        private static readonly List<TrackGap> All = new();

        [SerializeField] private SplineLine track;
        [Tooltip("Where the gap starts, in world units along the track.")]
        [SerializeField] private float distance = 68f;
        [Tooltip("How long the gap is. Keep it under about 25.")]
        [SerializeField] private float length = 20f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        // In play mode the road and floor build themselves before any gap has registered, so ask them to build again.
        private void Start()
        {
            if (!Application.isPlaying) return;
            SplineLine.RebuildAll();
        }

        private SplineLine Line => track != null ? track : track = FindFirstObjectByType<TrackPath>();

        /// <summary>True if this distance along the line is inside one of its gaps.</summary>
        public static bool InGap(SplineLine line, float d)
        {
            foreach (var g in All)
                if (g.length > 0f && g.Line == line && Mathf.Repeat(d - g.distance, line.TotalLength) < g.length) return true;
            return false;
        }

        /// <summary>Changes whenever a gap changes, so the road rebuilds itself.</summary>
        public static int GapHash()
        {
            unchecked
            {
                int hash = 17;
                foreach (var g in All) hash = hash * 31 + g.distance.GetHashCode() + g.length.GetHashCode() * 7;
                return hash;
            }
        }

        private void OnDrawGizmos()
        {
            if (track == null) track = FindFirstObjectByType<TrackPath>();
            if (track == null) return;
            track.EnsureBuilt();
            if (!track.IsValid) return;

            Vector3 middle = track.GetPosition(distance + length * 0.5f, out Vector3 forward);
            Gizmos.matrix = Matrix4x4.TRS(middle, Quaternion.LookRotation(forward, Vector3.up), Vector3.one);
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(track.RoadWidth, 1f, length));
        }
    }
}
