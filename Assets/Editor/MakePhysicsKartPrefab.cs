#if UNITY_EDITOR
using SignRacers.Kart;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Physics kart setup tools. Put this file in a folder named Editor.
///   Sign Racers > Add Physics To Kart Prefab            (your player kart, Assets/Prefabs/Kart.prefab)
///   Sign Racers > Add Physics To Selected Bot Prefab    (select the bot prefab in the Project window first)
/// These tools do not make a backup. Make your own first.
/// </summary>
public static class MakePhysicsKartPrefab
{
    private const string PrefabPath = "Assets/Prefabs/Kart.prefab";

    [MenuItem("Sign Racers/Add Physics To Kart Prefab")]
    public static void AddPhysicsToKart()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            EditorUtility.DisplayDialog("Kart prefab not found", "Could not find " + PrefabPath + ". Move or rename it there, or tell me where it is.", "OK");
            return;
        }
        AddPhysics(PrefabPath);
    }

    [MenuItem("Sign Racers/Add Physics To Selected Bot Prefab")]
    public static void AddPhysicsToSelectedBot()
    {
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        var prefab = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null || prefab.GetComponent<KartPathFollower>() == null)
        {
            EditorUtility.DisplayDialog("Select the bot prefab",
                "In the Project window, click the bot prefab once (the Dummy kart in Assets/Prefabs), then run this again.", "OK");
            return;
        }
        AddPhysics(path);
    }

    private static void AddPhysics(string path)
    {
        if (!EditorUtility.DisplayDialog("Add physics to " + System.IO.Path.GetFileName(path) + "?",
                "This changes " + path + ": it replaces its colliders with a sphere and adds the physics kart parts.\n\n" +
                "Make your own backup first (copy the project folder, or use a git branch). This tool does not make one.\n\n" +
                "Other players' karts are still drawn from their networked distance, so online keeps working.", "Continue", "Cancel"))
            return;

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            // Only the sphere collides. Remove the old box (and any collider on the model).
            foreach (var collider in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);

            var sphere = root.AddComponent<SphereCollider>();
            sphere.radius = 0.5f;
            sphere.center = Vector3.zero;

            var controller = GetOrAdd<SphereKartController>(root);   // also adds the Rigidbody
            GetOrAdd<KartTrackProgress>(root);
            GetOrAdd<SteeringAssist>(root);
            GetOrAdd<WrongWayGuard>(root);

            // The visible kart: the model, which follows the sphere.
            Transform model = root.transform.Find("SM_Veh_QuadBike_01");
            if (model == null && root.transform.childCount > 0) model = root.transform.GetChild(0);

            var controllerObject = new SerializedObject(controller);
            controllerObject.FindProperty("model").objectReferenceValue = model;
            controllerObject.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[PhysicsKart] " + path + " updated.");
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        var existing = target.GetComponent<T>();
        return existing != null ? existing : target.AddComponent<T>();
    }
}
#endif
