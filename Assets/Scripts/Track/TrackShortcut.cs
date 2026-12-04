using System.Collections.Generic;
using UnityEngine;

namespace SignRacers.Track
{
    /// <summary>
    /// An open road that leaves the main track at StartDistance and rejoins it at EndDistance (both measured along the main track).
    /// It is shorter than the stretch of main track it skips, so it is a shortcut: race position counts the whole skipped stretch.
    /// Build it with Sign Racers > Add Shortcut To Open Scene, then reshape its spline in the Scene view.
    /// Keep both ends on the main track's center line, and keep the shortcut from crossing the start/finish line.
    /// </summary>
    [ExecuteAlways]
    public class TrackShortcut : SplineLine
    {
        private static readonly List<TrackShortcut> All_ = new();
        public static IReadOnlyList<TrackShortcut> All => All_;

        [Tooltip("Work out Start Distance, End Distance and On Right from where the shortcut's first and last points touch the main road. Untick to type them yourself.")]
        [SerializeField] private bool autoFit = true;
        [Tooltip("Distance along the main track where the shortcut leaves it.")]
        [SerializeField] private float startDistance = 75f;
        [Tooltip("Distance along the main track where the shortcut rejoins it.")]
        [SerializeField] private float endDistance = 165f;
        [Tooltip("Which side of the main road the shortcut leaves from (the side the wall opens on).")]
        [SerializeField] private bool onRight = true;
        [Tooltip("Length of the opening in the main track's wall at each end of the shortcut.")]
        [SerializeField] private float openingLength = 24f;

        public float EndDistance => endDistance;

        private int fitHash;

        protected override void Update()
        {
            if (!Application.isPlaying) AutoFit();
            base.Update();
        }

        // Start, end and side come from the line itself: the nearest main-road distance to its first and last points.
        private void AutoFit()
        {
            if (!autoFit) return;
            var main = FindFirstObjectByType<TrackPath>();
            if (main == null) return;
            main.EnsureBuilt();
            EnsureBuilt();
            if (!main.IsValid || !IsValid) return;

            int hash = ComputeShapeHash() * 31 + main.ComputeShapeHash();
            if (hash == fitHash) return;
            fitHash = hash;

            startDistance = main.Nearest(GetPosition(0f, out _), out _);
            endDistance = main.Nearest(GetPosition(TotalLength, out _), out _);
            Vector3 middle = GetPosition(TotalLength * 0.5f, out _);
            Vector3 arc = main.GetPosition((startDistance + endDistance) * 0.5f, out Vector3 forward);
            onRight = Vector3.Dot(middle - arc, Vector3.Cross(Vector3.up, forward)) > 0f;
        }

        public void Configure(float start, float end, bool right)
        {
            startDistance = start;
            endDistance = end;
            onRight = right;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All_.Clear();

        protected override void OnEnable() { All_.Add(this); base.OnEnable(); }
        private void OnDisable() => All_.Remove(this);

        // In play mode the main road and floor build before any shortcut has registered, so ask everything to build again.
        private void Start()
        {
            if (!Application.isPlaying) return;
            AutoFit();
            RebuildAll();
        }

        /// <summary>The main-track distance that matches a point this far along the shortcut.</summary>
        public float MapToMain(float along) => startDistance + Mathf.Clamp01(along / Mathf.Max(0.01f, TotalLength)) * (endDistance - startDistance);

        /// <summary>True if the main track's wall on this side is opened at this distance, so karts can drive onto or off a shortcut.</summary>
        public static bool WallOpen(float d, bool rightSide)
        {
            foreach (var s in All_)
            {
                if (s.onRight != rightSide) continue;
                if (d >= s.startDistance - 2f && d <= s.startDistance - 2f + s.openingLength) return true;
                if (d <= s.endDistance + 2f && d >= s.endDistance + 2f - s.openingLength) return true;
            }
            return false;
        }

        /// <summary>Changes whenever a shortcut changes, so the main road rebuilds its walls.</summary>
        public static int Hash()
        {
            unchecked
            {
                int hash = 17;
                foreach (var s in All_) hash = hash * 31 + s.ComputeShapeHash() + s.startDistance.GetHashCode() + s.endDistance.GetHashCode() * 7 + (s.onRight ? 1 : 0) + s.openingLength.GetHashCode() * 13;
                return hash;
            }
        }
    }
}
