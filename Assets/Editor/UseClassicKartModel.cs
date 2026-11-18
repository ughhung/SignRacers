#if UNITY_EDITOR
using SignRacers.Kart;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Put this file in a folder named Editor.
///   Sign Racers > Use Classic Kart Model         puts the blue and white classic kart on Assets/Prefabs/Kart.prefab
///   Sign Racers > Use Original Kart Model        switches back to your quad bike
/// The quad bike is switched off, not deleted, so you can always switch back.
/// Run "Add Physics To Kart Prefab" first. This tool does not make a backup.
/// </summary>
public static class UseClassicKartModel
{
    private const string PrefabPath = "Assets/Prefabs/Kart.prefab";
    private const string ClassicName = "ClassicKartModel";
    private const string OriginalName = "SM_Veh_QuadBike_01";

    [MenuItem("Sign Racers/Use Classic Kart Model")]
    public static void UseClassic() => Apply(true);

    [MenuItem("Sign Racers/Use Original Kart Model")]
    public static void UseOriginal() => Apply(false);

    private static void Apply(bool classic)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var controller = root.GetComponent<SphereKartController>();
            if (controller == null)
            {
                EditorUtility.DisplayDialog("Physics not added yet", "Run Sign Racers > Add Physics To Kart Prefab first, then run this again.", "OK");
                return;
            }

            // Remove any old classic model so running this twice doesn't stack copies.
            Transform old = root.transform.Find(ClassicName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Transform original = root.transform.Find(OriginalName);
            Transform model;

            if (classic)
            {
                if (original != null) original.gameObject.SetActive(false);
                model = BuildClassic(root.transform);
            }
            else
            {
                if (original == null)
                {
                    EditorUtility.DisplayDialog("Original not found", "Could not find " + OriginalName + " on the Kart prefab.", "OK");
                    return;
                }
                original.gameObject.SetActive(true);
                model = original;
            }

            var so = new SerializedObject(controller);
            so.FindProperty("model").objectReferenceValue = model;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[PhysicsKart] Kart prefab now uses the " + (classic ? "classic" : "original") + " model.");
    }

    private static Transform BuildClassic(Transform root)
    {
        Material body = MakeMaterial("KartBody", new Color(0.2f, 0.45f, 0.9f));
        Material cab = MakeMaterial("KartCab", new Color(0.95f, 0.95f, 0.95f));
        Material tyre = MakeMaterial("KartTyre", new Color(0.08f, 0.08f, 0.08f));

        var model = new GameObject(ClassicName).transform;
        model.SetParent(root, false);
        model.localPosition = new Vector3(0f, -0.5f, 0f);   // the kart's sphere is 0.5 above the ground
        model.localRotation = Quaternion.identity;

        Part(model, PrimitiveType.Cube, "Body", new Vector3(0f, 0.35f, 0f), new Vector3(1.2f, 0.45f, 2.2f), Quaternion.identity, body);
        Part(model, PrimitiveType.Cube, "Cab", new Vector3(0f, 0.75f, -0.2f), new Vector3(0.8f, 0.4f, 0.9f), Quaternion.identity, cab);
        Quaternion side = Quaternion.Euler(0f, 0f, 90f);
        Part(model, PrimitiveType.Cylinder, "WheelFL", new Vector3(-0.7f, 0.25f, 0.75f), new Vector3(0.5f, 0.12f, 0.5f), side, tyre);
        Part(model, PrimitiveType.Cylinder, "WheelFR", new Vector3(0.7f, 0.25f, 0.75f), new Vector3(0.5f, 0.12f, 0.5f), side, tyre);
        Part(model, PrimitiveType.Cylinder, "WheelBL", new Vector3(-0.7f, 0.25f, -0.75f), new Vector3(0.5f, 0.12f, 0.5f), side, tyre);
        Part(model, PrimitiveType.Cylinder, "WheelBR", new Vector3(0.7f, 0.25f, -0.75f), new Vector3(0.5f, 0.12f, 0.5f), side, tyre);
        return model;
    }

    private static void Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());   // only the sphere collides
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localRotation = rot;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Material MakeMaterial(string name, Color color)
    {
        const string folder = "Assets/Materials/PhysicsKartTest";
        string path = folder + "/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Materials", "PhysicsKartTest");
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name, color = color };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}

#endif
