#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Builds the Cat Cab kart body as a prefab from simple boxes and two prism shapes.
    /// It is visual only: no colliders, no kart logic. Attach your kart scripts to the prefab afterwards.
    /// Menu: Sign Racers > Build Cat Cab Prefab
    /// Output: Assets/Prefabs/Karts/CatCab.prefab (materials in Assets/Prefabs/Karts/Materials).
    /// Forward is +Z, so the face with the cat mouth points toward +Z.
    /// Running it again replaces the prefab, so hand edits to the prefab would be lost.
    /// </summary>
    public static class CatCabPrefabBuilder
    {
        private const string KartsFolder = "Assets/Prefabs/Karts";
        private const string MaterialsFolder = KartsFolder + "/Materials";
        private const string MeshesFolder = KartsFolder + "/Meshes";
        private const string PrefabPath = KartsFolder + "/CatCab.prefab";

        private static readonly Dictionary<string, Color> Palette = new Dictionary<string, Color>
        {
            { "Pink", new Color(0.91f, 0.38f, 0.60f) },
            { "PinkLight", new Color(1f, 0.78f, 0.86f) },
            { "Blue", new Color(0.36f, 0.72f, 0.94f) },
            { "Yellow", new Color(1f, 0.82f, 0.12f) },
            { "Black", new Color(0.13f, 0.13f, 0.15f) },
            { "White", new Color(0.96f, 0.96f, 0.96f) },
        };

        [MenuItem("Sign Racers/Build Cat Cab Prefab")]
        public static void Build()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(MeshesFolder);

            var root = new GameObject("CatCab");
            var t = root.transform;

            // Body and cabin
            Box(t, "Body", new Vector3(0f, 0.45f, 0f), new Vector3(1.7f, 0.7f, 2.0f), M("Pink"));
            Box(t, "Cabin", new Vector3(0f, 1.1f, -0.25f), new Vector3(1.5f, 0.7f, 1.1f), M("Pink"));

            // Windows
            Box(t, "Windshield", new Vector3(0f, 1.15f, 0.305f), new Vector3(1.15f, 0.45f, 0.03f), M("Blue"));
            Box(t, "WindowLeft", new Vector3(-0.76f, 1.15f, -0.25f), new Vector3(0.03f, 0.45f, 0.7f), M("Blue"));
            Box(t, "WindowRight", new Vector3(0.76f, 1.15f, -0.25f), new Vector3(0.03f, 0.45f, 0.7f), M("Blue"));

            // Cat ears: big pink wedges on the front corners of the roof, tilted outward,
            // each with a pale triangle covering most of its front face
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "Left" : "Right";
                float x = side * 0.45f;
                Vector3 tilt = new Vector3(0f, 0f, -side * 10f);
                Prism(t, "Ear" + s, new Vector3(x, 1.45f, -0.15f),
                    new Vector3(0.5f, 0.45f, 0.32f), M("Pink"), tilt);
                Prism(t, "EarInner" + s, new Vector3(x, 1.53f, 0.02f),
                    new Vector3(0.32f, 0.3f, 0.04f), M("PinkLight"), tilt);
            }

            // Face: headlights, nose plate, smile
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "Left" : "Right";
                Box(t, "Headlight" + s, new Vector3(side * 0.6f, 0.6f, 1.02f), new Vector3(0.2f, 0.2f, 0.05f), M("Yellow"));
                Box(t, "Smile" + s, new Vector3(side * 0.07f, 0.36f, 1.05f), new Vector3(0.12f, 0.04f, 0.03f),
                    M("Black"), new Vector3(0f, 0f, side * 25f));
            }
            Box(t, "NosePlate", new Vector3(0f, 0.45f, 1.02f), new Vector3(0.5f, 0.45f, 0.05f), M("White"));

            // Whiskers: three per side, angled outward
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "Left" : "Right";
                for (int i = 0; i < 3; i++)
                {
                    Box(t, "Whisker" + s + i, new Vector3(side * 0.95f, 0.62f - i * 0.1f, 1.0f),
                        new Vector3(0.6f, 0.04f, 0.04f), M("White"), new Vector3(0f, 0f, side * -8f));
                }
            }

            // Wheels: black blocks with a white hub on the outside
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float end in new[] { -1f, 1f })
                {
                    string name = (side < 0 ? "Left" : "Right") + (end < 0 ? "Rear" : "Front");
                    float z = end * 0.6f;
                    Box(t, "Wheel" + name, new Vector3(side * 0.95f, 0.25f, z), new Vector3(0.4f, 0.5f, 0.6f), M("Black"));
                    Box(t, "Hub" + name, new Vector3(side * 1.16f, 0.25f, z), new Vector3(0.02f, 0.14f, 0.14f), M("White"));
                }
            }

            string prefabFolder = KartsFolder;
            EnsureFolder(prefabFolder);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log("[CatCab] Built " + PrefabPath + ". Drag it into the scene or attach your kart scripts to it.");
        }

        // ------------------------------------------------------------ helpers

        private static Transform Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 eulerDeg = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(eulerDeg);
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            return go.transform;
        }

        private static Transform Prism(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            Vector3 eulerDeg = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(eulerDeg);

            // Save the mesh as an asset first. A mesh that exists only in memory is dropped when the prefab is saved,
            // which leaves the MeshFilter empty and the ear invisible.
            string meshPath = MeshesFolder + "/CatCab_Prism_" + size.x.ToString("0.00") + "x" + size.y.ToString("0.00") +
                              "x" + size.z.ToString("0.00") + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);
            var mesh = BuildPrismMesh(size.x, size.y, size.z);
            AssetDatabase.CreateAsset(mesh, meshPath);

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        /// <summary>A triangle in the XY plane (base on y = 0, apex up) pushed out along Z.</summary>
        private static Mesh BuildPrismMesh(float w, float h, float d)
        {
            var v = new[]
            {
                new Vector3(-w / 2f, 0f, -d / 2f), new Vector3(w / 2f, 0f, -d / 2f), new Vector3(0f, h, -d / 2f),
                new Vector3(-w / 2f, 0f, d / 2f), new Vector3(w / 2f, 0f, d / 2f), new Vector3(0f, h, d / 2f),
            };
            var faces = new[]
            {
                new[] { 0, 2, 1 },          // back triangle
                new[] { 3, 4, 5 },          // front triangle
                new[] { 0, 1, 4, 3 },       // base
                new[] { 1, 2, 5, 4 },       // right side
                new[] { 2, 0, 3, 5 },       // left side
            };

            Vector3 center = new Vector3(0f, h / 3f, 0f);
            var verts = new List<Vector3>();
            var tris = new List<int>();

            foreach (var f in faces)
            {
                for (int i = 1; i < f.Length - 1; i++)
                {
                    Vector3 a = v[f[0]], b = v[f[i]], c = v[f[i + 1]];
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    Vector3 mid = (a + b + c) / 3f;
                    if (Vector3.Dot(n, mid - center) < 0f)
                    {
                        Vector3 tmp = b; b = c; c = tmp; // make every face point outward
                    }

                    int start = verts.Count;
                    verts.Add(a); verts.Add(b); verts.Add(c);
                    tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                }
            }

            var mesh = new Mesh { name = "CatCabPrism" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Gets or creates a saved material for a palette colour.</summary>
        private static Material M(string colourName)
        {
            string path = MaterialsFolder + "/CatCab_" + colourName + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = "CatCab_" + colourName };
            Color c = Palette[colourName];
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            mat.color = c;

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
