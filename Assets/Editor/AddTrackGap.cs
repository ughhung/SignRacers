#if UNITY_EDITOR
using SignRacers.Track;
using UnityEditor;
using UnityEngine;

/// <summary>Put this file in a folder named Editor. Sign Racers > Add Track Gap To Open Scene adds a gap to the open track scene.</summary>
public static class AddTrackGap
{
    [MenuItem("Sign Racers/Add Track Gap To Open Scene")]
    public static void Add()
    {
        if (Object.FindFirstObjectByType<TrackPath>() == null)
        {
            EditorUtility.DisplayDialog("No track here", "Open a track scene first, then run this again.", "OK");
            return;
        }

        var gap = new GameObject("TrackGap").AddComponent<TrackGap>();
        Undo.RegisterCreatedObjectUndo(gap.gameObject, "Add Track Gap");
        Selection.activeGameObject = gap.gameObject;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gap.gameObject.scene);
    }
}
#endif
