using System.Collections.Generic;
using System.IO;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Build Sign List Prefab       : makes Assets/Prefabs/UI/SignList.prefab, the search box + chips + word list used by every
    ///                                              screen that lists signs. Sizes and looks copy the "Pick 5 Signs" screen and read UiSkin.
    /// Sign Racers > Use Sign List In Settings    : swaps the Dictionary page of the existing SettingsMenu prefab over to SignList (keeps your other edits).
    /// Sign Racers > Use Sign List In Main Menu   : swaps the Pick 5 Signs screen of the open MainMenu scene over to SignList.
    /// Sign Racers > Use Sign List In Voting Screen: swaps the word list of the VoteScreen prefab over to SignList.
    /// </summary>
    public static class SignListBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/UI/SignList.prefab";

        // ---- sizes (the same numbers as the Pick 5 Signs screen) ----
        private const float SearchHeight = 110f, ChipHeight = 84f, RowHeight = 110f, Spacing = 18f, RowSpacing = 14f;

        [MenuItem("Sign Racers/Build Sign List Prefab")]
        public static void Run()
        {
            if (File.Exists(PrefabPath) && !EditorUtility.DisplayDialog("Sign List prefab",
                    "SignList.prefab already exists. Rebuilding replaces it and loses any edits you made. Continue?", "Rebuild", "Cancel"))
                return;
            Build();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        /// <summary>The prefab, built first if it doesn't exist yet.</summary>
        public static GameObject GetOrBuild() => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) ?? Build();

        private static GameObject Build()
        {
            var skin = UiSkin.Resolve();
            var root = NewRect("SignList", null);
            var stack = root.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = Spacing;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = true; stack.childForceExpandHeight = false;
            Size(root.gameObject, 400, -1, 1);

            var search = MakeSearch(root, skin, out var clear);

            var chipScroll = MakeScroll(root, "FilterChips", false, out var chipContent);
            Size(chipScroll.gameObject, ChipHeight, ChipHeight);
            var chipRow = chipContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            chipRow.spacing = 12; chipRow.padding = new RectOffset(4, 4, 4, 4);
            chipRow.childControlWidth = chipRow.childControlHeight = true;
            chipRow.childForceExpandWidth = false; chipRow.childForceExpandHeight = true;
            chipContent.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            chipScroll.movementType = ScrollRect.MovementType.Elastic;
            var chips = MakeChips(chipContent, skin);

            // right-edge fade + arrow: tells you the chips scroll sideways
            var fade = NewRect("ChipFade", (RectTransform)chipScroll.transform);
            fade.anchorMin = new Vector2(1, 0); fade.anchorMax = Vector2.one;
            fade.pivot = new Vector2(1, 0.5f);
            fade.sizeDelta = new Vector2(120, 0); fade.anchoredPosition = Vector2.zero;
            var fadeImage = fade.gameObject.AddComponent<Image>();
            fadeImage.raycastTarget = false;
            var arrow = MakeText(fade, "Arrow", ">", 52, skin.textColor, skin.font);
            var arrowRect = arrow.rectTransform;
            arrowRect.anchorMin = new Vector2(1, 0); arrowRect.anchorMax = Vector2.one;
            arrowRect.pivot = new Vector2(1, 0.5f);
            arrowRect.sizeDelta = new Vector2(50, 0); arrowRect.anchoredPosition = new Vector2(-6, 0);

            // "12 signs"   ...   "Tap a word"
            var info = NewRect("InfoRow", root);
            Size(info.gameObject, 44, 44, 0);
            var infoRow = info.gameObject.AddComponent<HorizontalLayoutGroup>();
            infoRow.padding = new RectOffset(8, 8, 0, 0);
            infoRow.childControlWidth = infoRow.childControlHeight = true;
            infoRow.childForceExpandWidth = true; infoRow.childForceExpandHeight = false;
            infoRow.childAlignment = TextAnchor.MiddleLeft;
            var infoColor = new Color(skin.textColor.r, skin.textColor.g, skin.textColor.b, 0.75f);
            var count = MakeText(info, "Count", "0 signs", 36, infoColor, Body(skin));
            count.alignment = TextAlignmentOptions.Left;
            var hint = MakeText(info, "Hint", "Tap a word", 32, infoColor, Body(skin));
            hint.alignment = TextAlignmentOptions.Right;

            var listScroll = MakeScroll(root, "WordList", true, out var listContent);
            Size(listScroll.gameObject, 300, -1, 1);
            // words in a grid, three across
            var grid = listContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(300, RowHeight);
            grid.spacing = new Vector2(RowSpacing, RowSpacing);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            listContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // A-Z strip on the right edge; the rows stop short of it
            var viewport = (RectTransform)listScroll.viewport;
            viewport.offsetMax = new Vector2(-70, 0);
            var strip = NewRect("LetterStrip", (RectTransform)listScroll.transform);
            strip.anchorMin = new Vector2(1, 0); strip.anchorMax = Vector2.one;
            strip.pivot = new Vector2(1, 0.5f);
            strip.sizeDelta = new Vector2(60, 0); strip.anchoredPosition = Vector2.zero;

            var template = MakeButton(listContent, "RowTemplate", "Word", 52, skin, RowHeight);
            var rowLabel = template.GetComponentInChildren<TMP_Text>();
            rowLabel.alignment = TextAlignmentOptions.Center;
            rowLabel.rectTransform.offsetMin = new Vector2(10, 8); rowLabel.rectTransform.offsetMax = new Vector2(-10, -8);
            rowLabel.fontSizeMax = 40;

            var noResults = MakeText((RectTransform)listScroll.transform, "NoResults", "No sign matches", 44, skin.textColor, Body(skin));
            Stretch(noResults.rectTransform);
            noResults.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<SignListView>();
            var so = new SerializedObject(view);
            so.FindProperty("searchField").objectReferenceValue = search;
            so.FindProperty("listScroll").objectReferenceValue = listScroll;
            so.FindProperty("listContent").objectReferenceValue = listContent;
            so.FindProperty("rowTemplate").objectReferenceValue = template;
            so.FindProperty("noResults").objectReferenceValue = noResults;
            so.FindProperty("clearButton").objectReferenceValue = clear;
            so.FindProperty("countText").objectReferenceValue = count;
            so.FindProperty("hintText").objectReferenceValue = hint;
            so.FindProperty("chipScroll").objectReferenceValue = chipScroll;
            so.FindProperty("chipFade").objectReferenceValue = fadeImage;
            so.FindProperty("letterStrip").objectReferenceValue = strip;
            var chipProperty = so.FindProperty("filterChips");
            chipProperty.arraySize = chips.Length;
            for (int i = 0; i < chips.Length; i++) chipProperty.GetArrayElementAtIndex(i).objectReferenceValue = chips[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            template.gameObject.SetActive(false);

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var saved = PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
            Object.DestroyImmediate(root.gameObject);
            AssetDatabase.Refresh();
            Debug.Log("[SignList] Built " + PrefabPath + ". Drag it into any screen that lists signs.");
            return saved;
        }

        // =============================================================== use it in the settings prefab

        [MenuItem("Sign Racers/Use Sign List In Settings")]
        public static void UseInSettings()
        {
            string path = "Assets/Prefabs/UI/SettingsMenu.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                EditorUtility.DisplayDialog("Settings prefab not found", "Couldn't find " + path + ". Build it first (Sign Racers > Build Settings Prefab).", "OK");
                return;
            }

            var signList = GetOrBuild();
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform page = null;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "DictionaryPage") { page = t; break; }
                var settings = root.GetComponent<SettingsView>();
                if (page == null || settings == null)
                {
                    Debug.LogError("[SignList] The settings prefab has no DictionaryPage or SettingsView. Nothing changed.");
                    return;
                }

                // The old search box, chips and list go; everything else on the page stays. The page stacks its children, so the list fills it.
                foreach (string old in new[] { "SearchField", "FilterChips", "WordList" })
                {
                    var child = page.Find(old);
                    if (child != null) Object.DestroyImmediate(child.gameObject);
                }
                if (page.GetComponentInChildren<SignListView>(true) == null)
                    ((GameObject)PrefabUtility.InstantiatePrefab(signList, page)).transform.SetAsFirstSibling();

                var so = new SerializedObject(settings);
                so.FindProperty("signList").objectReferenceValue = page.GetComponentInChildren<SignListView>(true);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[SignList] The Dictionary page now uses the SignList prefab.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("Sign Racers/Use Sign List In Main Menu")]
        public static void UseInMenu()
        {
            var menu = Object.FindFirstObjectByType<MenuController>();
            if (menu == null)
            {
                EditorUtility.DisplayDialog("Open the MainMenu scene", "No MenuController in the open scene. Open the MainMenu scene and run this again.", "OK");
                return;
            }

            var picker = new SerializedObject(menu).FindProperty("pickerPanel").objectReferenceValue as GameObject;
            if (picker == null) { Debug.LogError("[SignList] The MenuController has no Picker Panel. Nothing changed."); return; }

            // Same place the old search box, chips and list took up: below the tray, above the BACK / RANDOM buttons.
            var list = Swap(picker.transform, new[] { "SearchField", "FilterChips", "WordList" }, new Vector2(60, 350), new Vector2(-60, -290));
            var so = new SerializedObject(menu);
            so.FindProperty("signList").objectReferenceValue = list;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            Debug.Log("[SignList] Pick 5 Signs now uses the SignList prefab. Save the scene (Cmd+S).");
        }

        [MenuItem("Sign Racers/Use Sign List In Voting Screen")]
        public static void UseInVoting()
        {
            const string votingPath = "Assets/Prefabs/UI/VoteScreen.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(votingPath) == null)
            {
                EditorUtility.DisplayDialog("Vote screen prefab not found", "Couldn't find " + votingPath + ".", "OK");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(votingPath);
            try
            {
                var view = root.GetComponent<VoteView>();
                var vote = root.transform.Find("SafeArea");
                if (view == null || vote == null)
                {
                    Debug.LogError("[SignList] Couldn't find SafeArea or VoteView in " + votingPath + ". Nothing changed.");
                    return;
                }

                var list = Swap(vote, new[] { "SearchBar", "FilterChips", "WordScroll", "NoMatchText" }, new Vector2(60, 330), new Vector2(-60, -350));
                var so = new SerializedObject(view);
                so.FindProperty("signList").objectReferenceValue = list;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, votingPath);
                Debug.Log("[SignList] The voting screen now uses the SignList prefab.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Removes the old search/chips/list objects from a screen and puts the SignList prefab in their place (once).</summary>
        private static SignListView Swap(Transform screen, string[] oldNames, Vector2 offsetMin, Vector2 offsetMax)
        {
            foreach (string old in oldNames)
            {
                var child = screen.Find(old);
                if (child != null) Object.DestroyImmediate(child.gameObject);
            }

            var existing = screen.GetComponentInChildren<SignListView>(true);
            if (existing != null) return existing;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(GetOrBuild(), screen);
            var rect = (RectTransform)instance.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
            return instance.GetComponent<SignListView>();
        }

        // =============================================================== pieces

        private static TMP_InputField MakeSearch(RectTransform parent, UiSkin skin, out Button clear)
        {
            var frame = NewRect("SearchField", parent);
            var image = frame.gameObject.AddComponent<Image>();
            image.sprite = skin.frame;
            image.type = skin.frame != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = skin.frame != null ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            Size(frame.gameObject, SearchHeight, SearchHeight);
            var field = frame.gameObject.AddComponent<TMP_InputField>();

            var area = NewRect("Text Area", frame);
            Stretch(area);
            area.offsetMin = new Vector2(30, 10); area.offsetMax = new Vector2(-110, -10);
            area.gameObject.AddComponent<RectMask2D>();

            var placeholder = MakeText(area, "Placeholder", "Search signs...", 46, new Color(skin.textColor.r, skin.textColor.g, skin.textColor.b, 0.4f), Body(skin));
            placeholder.fontStyle = FontStyles.Italic;
            var text = MakeText(area, "Text", "", 46, skin.textColor, Body(skin));
            placeholder.alignment = text.alignment = TextAlignmentOptions.Left;
            Stretch(placeholder.rectTransform); Stretch(text.rectTransform);

            field.targetGraphic = image;
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.caretColor = skin.textColor;
            field.customCaretColor = true;
            field.selectionColor = new Color(skin.mainColor.r, skin.mainColor.g, skin.mainColor.b, 0.4f);

            // round X on the right, shown only while there is text
            clear = MakeButton(frame, "ClearButton", "X", 44, skin, 80);
            var clearRect = (RectTransform)clear.transform;
            clearRect.anchorMin = clearRect.anchorMax = new Vector2(1, 0.5f);
            clearRect.pivot = new Vector2(1, 0.5f);
            clearRect.sizeDelta = new Vector2(80, 80);
            clearRect.anchoredPosition = new Vector2(-16, 0);
            Object.DestroyImmediate(clear.GetComponent<LayoutElement>());
            clear.gameObject.SetActive(false);
            return field;
        }

        /// <summary>"All" plus one chip per category named in the "#chips:" line of Resources/SignCategories.txt.</summary>
        private static Button[] MakeChips(RectTransform content, UiSkin skin)
        {
            var names = new List<string> { "All" };
            var file = Resources.Load<TextAsset>("SignCategories");
            if (file == null) Debug.LogWarning("[SignList] Assets/Resources/SignCategories.txt not found: only the 'All' chip was added.");
            else
                foreach (string raw in file.text.Split('\n'))
                    if (raw.StartsWith("#chips:"))
                        foreach (string c in raw.Substring(7).Split(',')) if (c.Trim().Length > 0) names.Add(c.Trim());

            var chips = new Button[names.Count];
            for (int i = 0; i < chips.Length; i++)
            {
                chips[i] = MakeButton(content, "Chip_" + names[i], names[i], 38, skin, ChipHeight);
                var layout = chips[i].GetComponent<LayoutElement>();
                layout.minWidth = layout.preferredWidth = Mathf.Max(130, 60 + 22 * names[i].Length);
            }
            return chips;
        }

        private static ScrollRect MakeScroll(RectTransform parent, string name, bool vertical, out RectTransform content)
        {
            var rect = NewRect(name, parent);
            rect.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0); // catches drags
            var scroll = rect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = !vertical; scroll.vertical = vertical;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = NewRect("Viewport", rect);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = NewRect("Content", viewport);
            content.anchorMin = vertical ? new Vector2(0, 1) : new Vector2(0, 0);
            content.anchorMax = vertical ? new Vector2(1, 1) : new Vector2(0, 1);
            content.pivot = vertical ? new Vector2(0.5f, 1) : new Vector2(0, 0.5f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            scroll.viewport = viewport; scroll.content = content;
            return scroll;
        }

        // =============================================================== tiny helpers

        private static TMP_FontAsset Body(UiSkin skin) => skin.bodyFont != null ? skin.bodyFont : skin.font;

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static void Size(GameObject go, float minHeight, float preferredHeight = -1, float flexibleHeight = -1)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.minHeight = minHeight;
            if (preferredHeight >= 0) element.preferredHeight = preferredHeight;
            if (flexibleHeight >= 0) element.flexibleHeight = flexibleHeight;
        }

        private static TMP_Text MakeText(Transform parent, string name, string text, float size, Color color, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>A row or chip: the skin's row sprite and colour, text auto-shrinks to fit.</summary>
        private static Button MakeButton(Transform parent, string name, string label, float size, UiSkin skin, float height)
        {
            var rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = skin.row;
            image.type = skin.row != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = skin.RowColor;
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var text = MakeText(rect, "Label", label, size, skin.textColor, skin.font);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(24, 8); text.rectTransform.offsetMax = new Vector2(-24, -8);
            text.enableAutoSizing = true; text.fontSizeMax = size; text.fontSizeMin = Mathf.Max(18, size * 0.4f);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            return button;
        }
    }
}
