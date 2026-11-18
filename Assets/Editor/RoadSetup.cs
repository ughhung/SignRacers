#if UNITY_EDITOR
using UnityEditor;

namespace SignRacers.Track.Tools
{
    /// <summary>Editor helper: turns on the road built into a track path or shortcut.</summary>
    public static class RoadSetup
    {
        public static void Enable(SplineLine line, float? raise = null)
        {
            var so = new SerializedObject(line);
            so.FindProperty("buildRoad").boolValue = true;
            if (raise.HasValue) so.FindProperty("heightAboveTrack").floatValue = raise.Value;
            so.ApplyModifiedPropertiesWithoutUndo();
            line.BuildRoad();
        }
    }
}
#endif
