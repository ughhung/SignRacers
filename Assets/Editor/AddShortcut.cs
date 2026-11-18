#if UNITY_EDITOR
using SignRacers.Track;
using SignRacers.Track.Tools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// Put this file in a folder named Editor. Sign Racers > Add Shortcut To Open Scene builds a shortcut across the inside of the track:
/// a road that leaves the main loop, cuts straight across, and rejoins it further on. Then reshape its spline in the Scene view if you like.
/// </summary>
public static class AddShortcut
{
    private const float RoadWidth = 10f;
    private const float Raise = 0.12f;   // a little above the main road so the two don't flicker against each other

    [MenuItem("Sign Racers/Add Shortcut To Open Scene")]
    public static void Add()
    {
        var main = Object.FindFirstObjectByType<TrackPath>();
        if (main == null)
        {
            EditorUtility.DisplayDialog("No track here", "Open a track scene first, then run this again.", "OK");
            return;
        }

        main.Rebuild();
        float lap = main.TotalLength;
        float start = lap * 0.25f;
        float end = start + lap * 0.3f;

        Vector3 a = main.GetPosition(start, out _);
        Vector3 b = main.GetPosition(end, out _);
        Vector3 arcMiddle = main.GetPosition((start + end) * 0.5f, out Vector3 forward);
        bool right = Vector3.Dot((a + b) * 0.5f - arcMiddle, Vector3.Cross(Vector3.up, forward)) > 0f;

        var root = new GameObject("Shortcut");
        Undo.RegisterCreatedObjectUndo(root, "Add Shortcut");
        var shortcut = root.AddComponent<TrackShortcut>();
        shortcut.Configure(start, end, right);

        // Three points in a straight line across the inside, smoothed.
        var spline = root.GetComponent<SplineContainer>().Spline;
        spline.Clear();
        spline.Closed = false;
        spline.Add(new BezierKnot(a), TangentMode.AutoSmooth);
        spline.Add(new BezierKnot((a + b) * 0.5f), TangentMode.AutoSmooth);
        spline.Add(new BezierKnot(b), TangentMode.AutoSmooth);

        Set(shortcut, ("roadWidth", RoadWidth));
        RoadSetup.Enable(shortcut, Raise);

        // The main road rebuilds its walls with openings where the shortcut joins.
        SplineLine.RebuildAll();

        Selection.activeGameObject = root;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
    }

    private static GameObject Child(GameObject parent, string name)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        return child;
    }

    private static void Set(Object target, params (string name, object value)[] values)
    {
        var so = new SerializedObject(target);
        foreach (var (name, value) in values)
        {
            var property = so.FindProperty(name);
            if (value is float f) property.floatValue = f;
            else property.objectReferenceValue = (Object)value;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
