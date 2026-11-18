#if UNITY_EDITOR
using SignRacers.Track;
using UnityEditor;
using UnityEngine;

/// <summary>Put this file in a folder named Editor. Sign Racers > Add Jump Ramp To Open Scene adds a ramp (and a gap after it) to the open track scene.</summary>
public static class AddJumpRamp
{
    [MenuItem("Sign Racers/Add Jump Ramp To Open Scene")]
    public static void Add()
    {
        if (Object.FindFirstObjectByType<TrackPath>() == null)
        {
            EditorUtility.DisplayDialog("No track here", "Open a track scene first, then run this again.", "OK");
            return;
        }

        var ramp = new GameObject("JumpRamp").AddComponent<JumpRamp>();
        Undo.RegisterCreatedObjectUndo(ramp.gameObject, "Add Jump Ramp");
        Selection.activeGameObject = ramp.gameObject;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ramp.gameObject.scene);
    }
}
#endif
