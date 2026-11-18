using System.Collections.Generic;
using SignRacers.UI;
using UnityEditor;
using UnityEngine;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Puts a SafeArea object into prefabs that were hand-edited, by editing them in place (nothing else in them changes).
    ///   Sign Racers > Add Safe Area To Settings Menu : the open button goes inside it.
    ///   Sign Racers > Add Safe Area To Loading Screen: the text goes inside it; the background and the scrolling road stay full-screen.
    /// Safe to run twice: a prefab that already has a SafeArea is left alone.
    /// </summary>
    public static class AddSafeAreas
    {
        [MenuItem("Sign Racers/Add Safe Area To Settings Menu")]
        public static void SettingsMenu() => Wrap("Assets/Prefabs/UI/SettingsMenu.prefab", "OpenButton");

        [MenuItem("Sign Racers/Add Safe Area To Loading Screen")]
        public static void LoadingScreen() => Wrap("Assets/Prefabs/UI/LoadingCanvas.prefab", "TitleText", "StatusText", "DetailText");

        /// <summary>Adds a SafeArea under the prefab's root and moves the named children into it (they keep their anchors and sizes).</summary>
        private static void Wrap(string path, params string[] childNames)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                EditorUtility.DisplayDialog("Prefab not found", "Couldn't find " + path + ".", "OK");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.transform.Find("SafeArea") != null)
                {
                    Debug.Log("[SafeArea] " + path + " already has a SafeArea. Nothing changed.");
                    return;
                }

                var moving = new List<Transform>();
                int index = int.MaxValue; // the SafeArea takes the place of the first child that moves, so the draw order stays the same
                foreach (string childName in childNames)
                {
                    var child = root.transform.Find(childName);
                    if (child == null) continue;
                    moving.Add(child);
                    index = Mathf.Min(index, child.GetSiblingIndex());
                }
                if (moving.Count == 0)
                {
                    Debug.LogError("[SafeArea] None of " + string.Join(", ", childNames) + " are directly under the root of " + path + ". Nothing changed.");
                    return;
                }

                var safe = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeArea)).GetComponent<RectTransform>();
                safe.SetParent(root.transform, false);
                safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
                safe.offsetMin = safe.offsetMax = Vector2.zero;
                safe.SetSiblingIndex(index);
                foreach (var child in moving) child.SetParent(safe, false);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[SafeArea] Added a SafeArea to " + path + " and moved " + moving.Count + " object(s) into it.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
