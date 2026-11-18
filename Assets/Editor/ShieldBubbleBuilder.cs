using SignRacers.Kart;
using SignRacers.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Add Shield Bubble To Kart Prefab: select the kart prefab (and the bot prefab if you want bots to show it)
    /// in the Project window, then run this. It adds a ShieldBubble child (a sphere with a see-through blue material).
    /// Safe to run twice: a prefab that already has one is skipped.
    /// </summary>
    public static class ShieldBubbleBuilder
    {
        private const string MaterialPath = "Assets/Art/Materials/ShieldBubble.mat";
        private const string ChildName = "ShieldBubble";

        [MenuItem("Sign Racers/Add Shield Bubble To Kart Prefab")]
        public static void Run()
        {
            int done = 0, skipped = 0;
            Material material = null;

            foreach (var obj in Selection.objects)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                var prefab = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponent<KartPathFollower>() == null) continue;

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.transform.Find(ChildName) != null) { skipped++; continue; }
                    if (material == null) material = GetMaterial();

                    var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sphere.name = ChildName;
                    Object.DestroyImmediate(sphere.GetComponent<Collider>()); // it must never touch the physics
                    sphere.transform.SetParent(root.transform, false);
                    sphere.transform.localPosition = new Vector3(0f, -0.2f, 0f);
                    sphere.transform.localScale = Vector3.one * 3.2f;

                    var renderer = sphere.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;

                    var bubble = sphere.AddComponent<ShieldBubble>();
                    var so = new SerializedObject(bubble);
                    so.FindProperty("kart").objectReferenceValue = root.GetComponent<KartPathFollower>();
                    so.FindProperty("bubble").objectReferenceValue = renderer;
                    so.ApplyModifiedPropertiesWithoutUndo();

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    done++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            if (done + skipped == 0)
                EditorUtility.DisplayDialog("Select the kart prefab", "Click the kart prefab once in the Project window (the bot prefab too, if you want), then run this again.", "OK");
            else
                Debug.Log("[ShieldBubble] Added to " + done + " prefab(s), " + skipped + " already had it.");
        }

        private static Material GetMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var material = new Material(shader) { name = "ShieldBubble" };
            var color = new Color(0.35f, 0.65f, 1f, 0.28f);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            material.color = color;

            // Transparent, no depth writes, normal alpha blending.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);

            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
                AssetDatabase.CreateFolder("Assets/Art", "Materials");
            }
            AssetDatabase.CreateAsset(material, MaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }
    }
}
