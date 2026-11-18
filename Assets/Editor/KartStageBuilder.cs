using SignRacers.Skins;
using UnityEditor;
using UnityEngine;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Build Kart Stage Prefab: makes Assets/Prefabs/KartStage.prefab, the photo studio the home screen uses for the kart picture.
    /// It is only made once: if the prefab exists it is left alone, so your edits to it are never overwritten
    /// (delete the prefab first if you want a fresh one).
    /// Skin prefabs have their origin at floor level, so the turntable's (0,0,0) is the floor and the plinth sits just under it.
    /// </summary>
    public static class KartStageBuilder
    {
        internal const string Path = "Assets/Prefabs/KartStage.prefab";

        internal static KartStage Load() => AssetDatabase.LoadAssetAtPath<KartStage>(Path);

        /// <summary>True if the prefab exists. Shows a message if not.</summary>
        internal static bool EnsureExists()
        {
            if (Load() != null) return true;
            EditorUtility.DisplayDialog("No Kart Stage prefab", "Run Sign Racers > Build Kart Stage Prefab first. Nothing was changed.", "OK");
            return false;
        }

        [MenuItem("Sign Racers/Build Kart Stage Prefab")]
        public static void Build()
        {
            if (Load() != null)
            {
                Debug.Log("[Stage] " + Path + " already exists. Left alone, so your edits stay.");
                return;
            }

            RaceHudBuilder.EnsureFolder("Assets/Prefabs");

            var root = new GameObject("KartStage");
            try
            {
                var turntable = new GameObject("Turntable").transform;
                turntable.SetParent(root.transform, false);

                var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                plinth.name = "Plinth";
                plinth.transform.SetParent(turntable, false);
                plinth.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                plinth.transform.localScale = new Vector3(1.7f, 0.05f, 1.7f);
                Object.DestroyImmediate(plinth.GetComponent<Collider>());

                var lightObject = new GameObject("Light", typeof(Light));
                lightObject.transform.SetParent(root.transform, false);
                lightObject.GetComponent<Light>().type = LightType.Directional;
                lightObject.transform.localRotation = Quaternion.Euler(50f, -30f, 0f);

                // Portrait pictures are narrow, so the camera sits far enough back for a kart about 1.5 units wide to fit with margin.
                var cameraObject = new GameObject("Camera", typeof(Camera));
                cameraObject.transform.SetParent(root.transform, false);
                cameraObject.transform.localPosition = new Vector3(0f, 2.4f, -6.5f);
                cameraObject.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                var camera = cameraObject.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f); // transparent, so the menu background shows around the kart
                camera.fieldOfView = 45f;
                camera.enabled = false; // the user of the stage points it at a Render Texture, then switches it on

                var stage = root.AddComponent<KartStage>();
                var so = new SerializedObject(stage);
                so.FindProperty("turntable").objectReferenceValue = turntable;
                so.FindProperty("studioCamera").objectReferenceValue = camera;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, Path);
            }
            finally { Object.DestroyImmediate(root); }

            Debug.Log("[Stage] Built " + Path + ". Open it to move the camera or change the light.");
        }
    }
}
