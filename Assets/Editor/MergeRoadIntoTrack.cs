#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SignRacers.Track.Tools
{
    /// <summary>
    /// Sign Racers > Merge Road Into Track: moves each old separate Road + RoadColliders onto the Track Path / Shortcut it belongs
    /// to (settings copied), then deletes the old objects. Safe to run twice. Delete this file together with
    /// TrackRoadGenerator.cs and TrackColliders.cs once every track scene has been merged.
    /// </summary>
    public static class MergeRoadIntoTrack
    {
        private static readonly string[] Shared = { "roadMaterial", "textureTileLength", "heightAboveTrack", "stepLength", "floorThickness", "wallHeight", "wallThickness", "wallGap", "wallTrim", "showWalls", "wallMaterial" };

        [MenuItem("Sign Racers/Merge Road Into Track")]
        public static void Run()
        {
            var lines = Object.FindObjectsByType<SplineLine>(FindObjectsSortMode.None);
            if (lines.Length == 0)
            {
                EditorUtility.DisplayDialog("No track here", "Open a track scene first (the one with the Track object), then run this again.", "OK");
                return;
            }

            var main = Object.FindFirstObjectByType<TrackPath>();
            int moved = 0;
            var old = new System.Collections.Generic.List<GameObject>();

            foreach (var road in Object.FindObjectsByType<TrackRoadGenerator>(FindObjectsSortMode.None))
                if (Take(road, road.gameObject, main, lines)) { old.Add(road.gameObject); moved++; }
            foreach (var colliders in Object.FindObjectsByType<TrackColliders>(FindObjectsSortMode.None))
                if (Take(colliders, colliders.gameObject, main, lines)) { old.Add(colliders.gameObject); moved++; }

            foreach (var line in lines) RoadSetup.Enable(line);
            foreach (var go in old) if (go != null) Object.DestroyImmediate(go);

            SplineLine.RebuildAll();
            EditorSceneManager.MarkSceneDirty(lines[0].gameObject.scene);
            Debug.Log("[MergeRoad] Moved " + moved + " old road/collider objects onto " + lines.Length + " line(s). Now save the scene.");
        }

        private static bool Take(Component old, GameObject holder, TrackPath main, SplineLine[] lines)
        {
            var source = new SerializedObject(old);
            var trackProp = source.FindProperty("track");
            SplineLine line = trackProp != null ? trackProp.objectReferenceValue as SplineLine : null;
            if (line == null) line = holder.GetComponentInParent<SplineLine>();
            if (line == null) line = main;
            if (line == null) return false;

            var target = new SerializedObject(line);
            foreach (var name in Shared)
            {
                var from = source.FindProperty(name);
                var to = target.FindProperty(name);
                if (from == null || to == null) continue;
                switch (from.propertyType)
                {
                    case SerializedPropertyType.Float: to.floatValue = from.floatValue; break;
                    case SerializedPropertyType.Boolean: to.boolValue = from.boolValue; break;
                    case SerializedPropertyType.ObjectReference: to.objectReferenceValue = from.objectReferenceValue; break;
                }
            }
            target.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
#endif
