using System.IO;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Add Coins To HUD And Results: edits the saved prefabs in place (your hand edits to everything else are kept).
    ///   CoinBox prefab (Assets/Prefabs/UI/CoinBox.prefab): the one coin box every screen uses, built like the LapBox (same sprite and
    ///                                           colour, padding, Horizontal Layout Group + Content Size Fitter, and the lap text's font and size).
    ///   Race HUD (RaceHudCanvas.prefab)       : an instance of it right next to the LapBox, set to show this race's coins.
    ///   Results (RaceResultsCanvas.prefab)    : a "+N coins" line near the bottom of the panel.
    /// No art is made for you. The coin icon uses your own sprite at Assets/Art/UI/Coin.png if that file exists. If it doesn't,
    /// the Icon image is left empty and switched off: open CoinBox.prefab, drag your sprite into Icon > Source Image and tick it on.
    /// Running it again REPLACES the prefab (the coin sprite you gave it is kept), so you can re-run it after changing the LapBox.
    /// A results line that already exists is left alone.
    /// </summary>
    public static class AddCoinsToHud
    {
        private const string HudPath = "Assets/Prefabs/UI/RaceHudCanvas.prefab";
        private const string ResultsPath = "Assets/Prefabs/UI/RaceResultsCanvas.prefab";
        private const string CoinPath = "Assets/Art/UI/Coin.png";
        private const float Gap = 16f; // between the lap box and the coin box

        [MenuItem("Sign Racers/Add Coins To HUD And Results")]
        public static void Run()
        {
            Sprite coin = AssetDatabase.LoadAssetAtPath<Sprite>(CoinPath); // your art, or null
            if (coin == null) coin = ExistingCoinSprite();
            string report = AddToHud(coin) + "\n\n" + AddToResults();
            AssetDatabase.SaveAssets();
            Debug.Log("[Coins] " + report);
            EditorUtility.DisplayDialog("Coins added", report + "\n\nThe copies in your scenes pick the changes up automatically. Save the scenes.", "OK");
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        /// <summary>The sprite already on the CoinBox prefab, so re-running the tool keeps a coin you assigned by hand.</summary>
        private static Sprite ExistingCoinSprite()
        {
            var existing = CoinBoxPrefab.Load();
            if (existing == null) return null;
            var icon = FindDeep(existing.transform, "Icon");
            return icon != null && icon.TryGetComponent(out Image image) ? image.sprite : null;
        }

        // ---------------------------------------------------------------- coin box prefab + race HUD

        private static string AddToHud(Sprite coin)
        {
            if (!File.Exists(HudPath)) return "Race HUD: " + HudPath + " not found. Skipped.";

            var root = PrefabUtility.LoadPrefabContents(HudPath);
            try
            {
                var lap = FindDeep(root.transform, "LapBox") as RectTransform;
                if (lap == null) return "Race HUD: no object called LapBox in the prefab. Nothing changed.";
                var lapImage = lap.GetComponent<Image>();
                var lapLayout = lap.GetComponent<HorizontalLayoutGroup>();
                var lapText = lap.GetComponentInChildren<TMP_Text>(true);

                // Replace an older coin box on the HUD.
                var old = FindDeep(root.transform, "CoinBox");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                LayoutRebuilder.ForceRebuildLayoutImmediate(lap);
                float lapWidth = lap.rect.width > 1f ? lap.rect.width : 200f;
                float lapHeight = lap.rect.height > 1f ? lap.rect.height : 66f;

                // The box, built like the lap box. It is saved as the CoinBox prefab, which starts out in the top left corner of a screen.
                RaceHudBuilder.EnsureFolder("Assets/Prefabs/UI");
                var box = new GameObject("CoinBox", typeof(RectTransform)).GetComponent<RectTransform>();
                box.anchorMin = box.anchorMax = box.pivot = new Vector2(0f, 1f);
                box.anchoredPosition = new Vector2(24f, -24f);

                var background = box.gameObject.AddComponent<Image>();
                if (lapImage != null)
                {
                    background.sprite = lapImage.sprite;
                    background.type = lapImage.type;
                    background.color = lapImage.color;
                }
                else
                {
                    background.sprite = RaceHudBuilder.GetPanelSprite();
                    background.type = Image.Type.Sliced;
                    background.color = new Color(0f, 0f, 0f, 0.45f);
                }
                background.raycastTarget = false;

                var layout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
                if (lapLayout != null)
                {
                    layout.padding = new RectOffset(lapLayout.padding.left, lapLayout.padding.right, lapLayout.padding.top, lapLayout.padding.bottom);
                    layout.spacing = lapLayout.spacing;
                    layout.childAlignment = lapLayout.childAlignment;
                    layout.childControlWidth = lapLayout.childControlWidth;
                    layout.childControlHeight = lapLayout.childControlHeight;
                    layout.childForceExpandWidth = lapLayout.childForceExpandWidth;
                    layout.childForceExpandHeight = lapLayout.childForceExpandHeight;
                }
                else
                {
                    layout.padding = new RectOffset(14, 14, 8, 8);
                    layout.spacing = 10f;
                    layout.childAlignment = TextAnchor.MiddleCenter;
                    layout.childControlWidth = layout.childControlHeight = true;
                    layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                }

                var fitter = box.gameObject.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                // The icon: as tall as the lap text, so both boxes end up the same height.
                float iconSize = Mathf.Max(16f, lapHeight - layout.padding.top - layout.padding.bottom);
                var icon = RaceHudBuilder.MakeRect("Icon", box);
                var iconImage = icon.gameObject.AddComponent<Image>();
                iconImage.sprite = coin;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                iconImage.enabled = coin != null; // no sprite yet: stay invisible instead of showing a white square
                var iconSlot = icon.gameObject.AddComponent<LayoutElement>();
                iconSlot.preferredWidth = iconSlot.preferredHeight = iconSize;

                // The number: the lap text's font, size, style and colour.
                float fontSize = lapText != null ? lapText.fontSize : 40f;
                var count = RaceHudBuilder.MakeText("CountText", box, "0", fontSize, TextAlignmentOptions.Center,
                    lapText != null ? lapText.color : Color.white);
                if (lapText != null)
                {
                    count.font = lapText.font;
                    count.fontStyle = lapText.fontStyle;
                }
                count.textWrappingMode = TextWrappingModes.NoWrap;
                count.raycastTarget = false;
                // Room for two digits, so the box doesn't change width when the count goes from 9 to 10.
                count.gameObject.AddComponent<LayoutElement>().minWidth = Mathf.Round(fontSize * 1.2f);

                var display = box.gameObject.AddComponent<CoinDisplay>();
                var so = new SerializedObject(display);
                so.FindProperty("countText").objectReferenceValue = count;
                so.FindProperty("icon").objectReferenceValue = icon;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(box.gameObject, CoinBoxPrefab.Path);
                Object.DestroyImmediate(box.gameObject);

                // On the HUD: an instance right next to the lap box (same anchors, left edge as the pivot so it grows to the right), counting this race.
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(CoinBoxPrefab.Load(), lap.parent);
                var instanceRect = (RectTransform)instance.transform;
                instanceRect.SetSiblingIndex(lap.GetSiblingIndex() + 1);
                instanceRect.anchorMin = lap.anchorMin;
                instanceRect.anchorMax = lap.anchorMax;
                instanceRect.pivot = new Vector2(0f, lap.pivot.y);
                float lapRightEdge = lap.anchoredPosition.x + lapWidth * (1f - lap.pivot.x);
                instanceRect.anchoredPosition = new Vector2(lapRightEdge + Gap, lap.anchoredPosition.y);
                var instanceDisplay = new SerializedObject(instance.GetComponent<CoinDisplay>());
                instanceDisplay.FindProperty("source").enumValueIndex = (int)CoinDisplay.Source.ThisRace;
                instanceDisplay.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, HudPath);
                return coin != null
                    ? "CoinBox prefab built and placed on the race HUD next to the lap box, with your coin sprite."
                    : "CoinBox prefab built and placed on the race HUD next to the lap box. No sprite found at " + CoinPath +
                      ", so open CoinBox.prefab, select Icon, drag your coin into Source Image and tick the Image on.";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ---------------------------------------------------------------- results screen

        private static string AddToResults()
        {
            if (!File.Exists(ResultsPath)) return "Results: " + ResultsPath + " not found. Skipped.";

            var root = PrefabUtility.LoadPrefabContents(ResultsPath);
            try
            {
                var panel = FindDeep(root.transform, "Panel");
                if (panel == null) return "Results: no object called Panel in the prefab. Nothing changed.";
                if (panel.Find("CoinsText") != null) return "Results: already has a coins line. Nothing changed.";

                var skin = UiSkin.Resolve();
                var text = RaceHudBuilder.MakeText("CoinsText", panel, "", 64, TextAlignmentOptions.Center, skin.textColor);
                if (skin.font != null) text.font = skin.font;
                text.fontStyle = FontStyles.Bold;
                text.raycastTarget = false;

                // Bottom-anchored, above the status line and the buttons, below the result rows.
                var rect = text.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 300f);
                rect.sizeDelta = new Vector2(860f, 90f);

                text.gameObject.AddComponent<ResultsCoinsText>();

                PrefabUtility.SaveAsPrefabAsset(root, ResultsPath);
                return "Results: added the \"+N coins\" line above the buttons.";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
