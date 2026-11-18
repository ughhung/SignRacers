using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Add Box To Settings Buttons: puts a rounded grey box (#6F6F6F) behind the open button of the race settings popup and the
    /// main menu settings page. The button's own Image becomes the box and the icon moves into a child called "Icon".
    /// It edits the prefabs in place. Safe to run again (it also re-applies the box colour, so you can change BoxColor and re-run).
    /// Run it again after "Build Race Settings Prefab", which makes a plain icon button.
    /// </summary>
    public static class AddSettingsButtonBox
    {
        private static readonly string[] Prefabs =
        {
            "Assets/Prefabs/UI/SettingsMenuRace.prefab",
            "Assets/Prefabs/UI/SettingsMenu.prefab",
        };

        private static readonly Color BoxColor = new Color32(0x6F, 0x6F, 0x6F, 0xFF);
        private const float IconInset = 20f; // space between the box edge and the icon

        [MenuItem("Sign Racers/Add Box To Settings Buttons")]
        public static void Run()
        {
            foreach (string path in Prefabs) AddBox(path);
        }

        private static void AddBox(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogWarning("[SettingsBox] Couldn't find " + path + ". Skipped.");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform open = null;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "OpenButton") { open = t; break; }

                var box = open != null ? open.GetComponent<Image>() : null;
                if (box == null)
                {
                    Debug.LogError("[SettingsBox] No OpenButton with an Image in " + path + ". Nothing changed.");
                    return;
                }

                Sprite rounded = RaceHudBuilder.GetPanelSprite();

                // Move the icon off the button's own Image, so the button can be the box.
                if (open.Find("Icon") == null && box.sprite != null && box.sprite != rounded)
                {
                    var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                    var rect = (RectTransform)iconObject.transform;
                    rect.SetParent(open, false);
                    rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                    rect.offsetMin = new Vector2(IconInset, IconInset);
                    rect.offsetMax = new Vector2(-IconInset, -IconInset);

                    var icon = iconObject.GetComponent<Image>();
                    icon.sprite = box.sprite;
                    icon.preserveAspect = true;
                    icon.raycastTarget = false; // taps go to the button
                }

                box.sprite = rounded;
                box.type = Image.Type.Sliced;
                box.preserveAspect = false;
                box.color = BoxColor;

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[SettingsBox] Box added to the open button in " + path + ".");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
