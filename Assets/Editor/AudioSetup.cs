#if UNITY_EDITOR
using System.IO;
using SignRacers.Audio;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Create Sound Bank: makes Assets/Resources/SoundBank.asset (drag your clips into it).
    /// Sign Racers > Add Volume Sliders To Settings: adds a Music and a Sounds slider to the bottom of the Settings home page.
    /// Both are safe to run twice. Delete this file when you are done.
    /// </summary>
    public static class AudioSetup
    {
        private const string BankPath = "Assets/Resources/SoundBank.asset";
        private const string SettingsPath = "Assets/Prefabs/UI/SettingsMenu.prefab";
        private const string GroupName = "VolumeGroup";

        // Slider sizes in canvas units. Change these if the bar looks too thick or the handle too big.
        private const float BarHeight = 36f, HandleSize = 64f;


        [MenuItem("Sign Racers/Create Sound Bank")]
        public static void CreateBank()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null)
            {
                Directory.CreateDirectory("Assets/Resources");
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = bank;
            EditorGUIUtility.PingObject(bank);
        }

        [MenuItem("Sign Racers/Add Volume Sliders To Settings")]
        public static void AddSliders()
        {
            var root = PrefabUtility.LoadPrefabContents(SettingsPath);
            try
            {
                Transform home = null;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "HomePage") { home = t; break; }
                if (home == null) { Debug.LogError("[Audio] No HomePage in " + SettingsPath + ". Nothing changed."); return; }
                var old = home.Find(GroupName);
                if (old != null) Object.DestroyImmediate(old.gameObject); // rebuild, so running it again fixes a bad layout

                var skin = UiSkin.Resolve();
                var group = Rect(GroupName, home);
                var column = group.gameObject.AddComponent<VerticalLayoutGroup>();
                column.spacing = 12;
                column.childControlWidth = column.childControlHeight = true;
                column.childForceExpandWidth = true; column.childForceExpandHeight = false;
                var groupSize = group.gameObject.AddComponent<LayoutElement>();
                groupSize.preferredHeight = 200; groupSize.flexibleHeight = 0;

                AddRow(group, "Music", true, skin);
                AddRow(group, "Sounds", false, skin);

                PrefabUtility.SaveAsPrefabAsset(root, SettingsPath);
                Debug.Log("[Audio] Added the Music and Sounds sliders to the Settings home page.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void AddRow(Transform parent, string label, bool music, UiSkin skin)
        {
            var row = Rect(label + "Row", parent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = true;
            var rowSize = row.gameObject.AddComponent<LayoutElement>();
            rowSize.preferredHeight = 90; rowSize.flexibleHeight = 0;

            var text = Rect("Label", row).gameObject.AddComponent<TextMeshProUGUI>();
            if (skin.font != null) text.font = skin.font;
            text.text = label;
            text.fontSize = 48;
            text.fontStyle = FontStyles.Bold;
            text.color = skin.textColor;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.gameObject.AddComponent<LayoutElement>().preferredWidth = 260;

            var sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderObject.name = label + "Slider";
            sliderObject.transform.SetParent(row, false);
            var element = sliderObject.AddComponent<LayoutElement>();
            element.flexibleWidth = 1; element.preferredHeight = 60; element.flexibleHeight = 0;

            var slider = sliderObject.GetComponent<Slider>();
            slider.minValue = 0f; slider.maxValue = 1f;
            sliderObject.transform.Find("Background").GetComponent<Image>().color = skin.RowColor;
            sliderObject.transform.Find("Fill Area/Fill").GetComponent<Image>().color = skin.RowChosenColor;

            // Fixed sizes, centred in the row: a bar of BarHeight, a square handle.
            var background = (RectTransform)sliderObject.transform.Find("Background");
            background.anchorMin = new Vector2(0f, 0.5f); background.anchorMax = new Vector2(1f, 0.5f);
            background.offsetMin = new Vector2(0f, -BarHeight / 2f); background.offsetMax = new Vector2(0f, BarHeight / 2f);

            var fillArea = (RectTransform)sliderObject.transform.Find("Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.5f); fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(HandleSize / 2f, -BarHeight / 2f); fillArea.offsetMax = new Vector2(-HandleSize / 2f, BarHeight / 2f);

            var handleArea = (RectTransform)sliderObject.transform.Find("Handle Slide Area");
            handleArea.offsetMin = new Vector2(HandleSize / 2f, 0f); handleArea.offsetMax = new Vector2(-HandleSize / 2f, 0f);
            var handle = (RectTransform)handleArea.Find("Handle");
            handle.anchorMin = new Vector2(0f, 0.5f); handle.anchorMax = new Vector2(0f, 0.5f);
            handle.sizeDelta = new Vector2(HandleSize, HandleSize);
            handle.GetComponent<Image>().color = skin.RowChosenColor;

            var volume = sliderObject.AddComponent<VolumeSlider>();
            var so = new SerializedObject(volume);
            so.FindProperty("music").boolValue = music;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
    }
}
#endif
