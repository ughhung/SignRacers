using System.IO;
using SignRacers.Signs;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers / Build Settings Prefab    : makes Assets/Prefabs/UI/SettingsMenu.prefab (Kenney look: yellow card, blue header, green/blue/red buttons).
    /// Sign Racers / Build Sign Toolkit Prefab: makes the empty shell of Assets/Prefabs/Toolkit/SignToolkit.prefab (you paste the toolkit objects into it).
    /// Run once, then open the prefab and restyle it however you like (re-running overwrites your edits).
    /// </summary>
    public static class SettingsBuilder
    {
        public const string SettingsPath = "Assets/Prefabs/UI/SettingsMenu.prefab";
        private const string ToolkitPath = "Assets/Prefabs/Toolkit/SignToolkit.prefab";
        private const string Art = "Assets/Art/UI/ui_kn_";

        private static readonly Color Gold = new Color(0.941f, 0.827f, 0.408f);   // #F0D368
        private static readonly Color Ink = new Color(0.18f, 0.19f, 0.31f);       // dark text
        private static readonly Color None = new Color(0f, 0f, 0f, 0f);

        private static Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        /// <summary>The red button comes from the original Kenney file (ui_kn_button_red_gloss) when it is in the project.</summary>
        private static Sprite ButtonSprite(string kind) => (kind == "red" ? Spr("button_red_gloss") : null) ?? Spr("button_" + kind);

        private static Color Fallback(string kind) => kind switch
        {
            "blue" => new Color(0.18f, 0.71f, 0.94f),
            "green" => new Color(0.13f, 0.77f, 0.54f),
            "red" => new Color(0.96f, 0.25f, 0.35f),
            _ => new Color(0.93f, 0.93f, 0.95f),
        };

        // =============================================================== settings prefab

        // The old "Build Settings Prefab" menu item is switched off: the pages are built by "Restyle Settings (Main Menu Page)" and "Build Race Settings Prefab".
        public static void BuildSettings()
        {
            if (File.Exists(SettingsPath) && !EditorUtility.DisplayDialog("Settings prefab",
                    "SettingsMenu.prefab already exists. Rebuilding replaces it and loses any edits you made. Continue?", "Rebuild", "Cancel"))
                return;
            if (Spr("button_blue") == null)
                Debug.LogWarning("[Settings] Kenney sprites not found in Assets/Art/UI (ui_kn_*.png). Using plain colours; rebuild after importing them.");

            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            var skin = UiSkin.Resolve();

            var root = new GameObject("SettingsMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60; // above lobby (30) and voting (31), below the loading screen (100)
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            var view = root.AddComponent<SettingsView>();
            var practice = root.AddComponent<PracticeController>();
            var rootRect = (RectTransform)root.transform;

            // Open button, top-right.
            var open = MakeButton(rootRect, "OpenButton", "Settings", "blue", 90);
            var openRect = (RectTransform)open.transform;
            openRect.anchorMin = openRect.anchorMax = openRect.pivot = Vector2.one;
            openRect.sizeDelta = new Vector2(230, 90);
            openRect.anchoredPosition = new Vector2(-24, -24);
            open.GetComponent<LayoutElement>().ignoreLayout = true;
            UseSettingsIcon(open);

            // Dim overlay + card.
            var overlay = MakeImage(rootRect, "Overlay", null, new Color(0, 0, 0, 0.6f));
            Fill((RectTransform)overlay.transform);
            var cardImage = MakeImage(overlay.transform, "Card", null, Gold);
            var card = (RectTransform)cardImage.transform;
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(900, 1500);

            // Header: back arrow, title, red X.
            var header = MakeImage(card, "Header", Spr("button_blue"), Fallback("blue"));
            var headerRect = (RectTransform)header.transform;
            headerRect.anchorMin = new Vector2(0, 1); headerRect.anchorMax = Vector2.one; headerRect.pivot = new Vector2(0.5f, 1);
            headerRect.sizeDelta = new Vector2(0, 120); headerRect.anchoredPosition = Vector2.zero;
            var back = MakeIconButton(headerRect, "BackButton", Spr("arrow_left"), "<");
            Corner((RectTransform)back.transform, 0, 24);
            var close = MakeButton(headerRect, "CloseButton", "X", "red", 80);
            UseIcon(close, Spr("icon_cross"));
            Corner((RectTransform)close.transform, 1, -24);
            var title = MakeText(headerRect, "Title", "Settings", 60, Color.white, true);
            Fill((RectTransform)title.transform, 120, 0, 120, 0);

            var body = NewRect("Body", card);
            Fill(body, 0, 0, 0, 120);

            // ---------- Home ----------
            var home = NewRect("HomePage", body); Fill(home); Stack(home, 28, 24);
            var menuGroup = NewRect("MenuGroup", home); Stack(menuGroup, 0, 24);
            var menuTutorial = MakeButton(menuGroup, "TutorialButton", "Tutorial", "blue", 120);
            var dictionary = MakeButton(menuGroup, "DictionaryButton", "Dictionary", "green", 120);

            var raceGroup = NewRect("RaceGroup", home); Stack(raceGroup, 0, 16); Size(raceGroup.gameObject, -1, -1, 1);
            var signArea = NewRect("SignArea", raceGroup); Size(signArea.gameObject, 700, -1, 1);
            var signPager = MakePager(signArea, "SignPager");
            var signCards = new PracticeCard[5];
            for (int i = 0; i < signCards.Length; i++) signCards[i] = MakeCard((RectTransform)signPager.transform, $"Sign{i + 1}", false);
            var prev = MakeIconButton(signArea, "PrevButton", Spr("arrow_left"), "<");
            Edge((RectTransform)prev.transform, 0, 6);
            var next = MakeIconButton(signArea, "NextButton", Spr("arrow_right"), ">");
            Edge((RectTransform)next.transform, 1, -6);
            var signCount = MakeText(raceGroup, "SignCount", "1 / 5", 40, Ink); Size(signCount.gameObject, 60);
            var row = NewRect("Buttons", raceGroup); Size(row.gameObject, 120); Row(row, 16);
            var raceTutorial = MakeButton(row, "TutorialButton", "Tutorial", "blue", 120);
            var leave = MakeButton(row, "LeaveButton", "Leave game", "red", 120);

            // ---------- Tutorial ----------
            var tutorial = NewRect("TutorialPage", body); Fill(tutorial); Stack(tutorial, 28, 20);
            var tutorialPager = MakePager(tutorial, "TutorialPager"); Size(tutorialPager.gameObject, 700, -1, 1);
            string[] captions = { "1. Pick a track", "2. Sign the word to power up", "3. Race to the finish" };
            foreach (string caption in captions) MakeTutorialPage((RectTransform)tutorialPager.transform, caption);
            var tutorialCount = MakeText(tutorial, "PageCount", "1 / 3", 40, Ink); Size(tutorialCount.gameObject, 60);

            // ---------- Dictionary ----------
            var dict = NewRect("DictionaryPage", body); Fill(dict); Stack(dict, 28, 18);
            var signList = ((GameObject)PrefabUtility.InstantiatePrefab(SignListBuilder.GetOrBuild(), dict)).GetComponent<SignListView>();

            // ---------- One word ----------
            var word = NewRect("WordPage", body); Fill(word);
            var wordCard = MakeCard(word, "WordCard", true);

            // ---------- Leave ----------
            var confirm = NewRect("ConfirmPage", body); Fill(confirm); Stack(confirm, 28, 24);
            Size(MakeText(confirm, "Info", "You will go back to the main menu.", 44, Ink).gameObject, 80);
            var yes = MakeButton(confirm, "YesButton", "Yes, leave", "red", 120);
            var no = MakeButton(confirm, "StayButton", "Stay", "green", 120);

            // ---------- wire it up ----------
            var so = new SerializedObject(view);
            Set(so, "openButton", openRect); Set(so, "card", card); Set(so, "openClick", open); Set(so, "overlay", overlay.gameObject);
            Set(so, "title", title); Set(so, "backButton", back); Set(so, "closeButton", close);
            Set(so, "homePage", home.gameObject); Set(so, "tutorialPage", tutorial.gameObject); Set(so, "dictionaryPage", dict.gameObject);
            Set(so, "wordPage", word.gameObject); Set(so, "confirmPage", confirm.gameObject);
            Set(so, "menuGroup", menuGroup.gameObject); Set(so, "raceGroup", raceGroup.gameObject);
            Set(so, "menuTutorialButton", menuTutorial); Set(so, "dictionaryButton", dictionary);
            Set(so, "raceTutorialButton", raceTutorial); Set(so, "leaveButton", leave);
            Set(so, "signPager", signPager); SetArray(so, "signCards", signCards); Set(so, "signCount", signCount);
            Set(so, "signPrev", prev); Set(so, "signNext", next);
            Set(so, "tutorialPager", tutorialPager); Set(so, "tutorialCount", tutorialCount);
            Set(so, "signList", signList);
            Set(so, "wordCard", wordCard); Set(so, "confirmYes", yes); Set(so, "confirmNo", no); Set(so, "practice", practice);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Everything starts hidden; the view switches pages on.
            overlay.gameObject.SetActive(false);
            foreach (var p in new[] { home, tutorial, dict, word, confirm }) p.gameObject.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, SettingsPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPath);
            Debug.Log("[Settings] Built " + SettingsPath + ". Drag it into the MainMenu scene and the race scene.");
        }

        // =============================================================== sign toolkit shell

        [MenuItem("Sign Racers/Build Sign Toolkit Prefab")]
        public static void BuildToolkit()
        {
            if (File.Exists(ToolkitPath)) { Debug.LogWarning("[Settings] " + ToolkitPath + " already exists; not touching it."); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(ToolkitPath));

            var root = new GameObject("SignToolkit", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -50; // behind everything
            var group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false; // never drawn, never clickable
            var toolkit = root.AddComponent<SignToolkit>();

            var cameraRoot = new GameObject("CameraRoot", typeof(RectTransform));
            cameraRoot.transform.SetParent(root.transform, false);
            Fill((RectTransform)cameraRoot.transform);
            cameraRoot.SetActive(false); // the camera only runs while a screen asks for it

            var so = new SerializedObject(toolkit);
            so.FindProperty("cameraRoot").objectReferenceValue = cameraRoot;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ToolkitPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(ToolkitPath);
            Debug.Log("[Settings] Built the empty " + ToolkitPath + ". Open it and paste in the toolkit objects (see the steps).");
        }

        // =============================================================== pieces

        private static PracticeCard MakeCard(RectTransform parent, string name, bool withReview)
        {
            var rect = NewRect(name, parent); Fill(rect);
            var card = rect.gameObject.AddComponent<PracticeCard>();
            Stack(rect, 24, 16);

            var word = MakeText(rect, "Word", "WORD", 90, Ink, true); Size(word.gameObject, 110);
            var frame = MakeImage(rect, "MediaFrame", Spr("frame"), Color.white); Size(frame.gameObject, 420, -1, 1);
            var media = NewRect("Media", frame.transform); Fill(media, 14, 14, 14, 14);
            var hint = MakeText(media, "Hint", withReview ? "Tap Watch to see the sign, Practice to try it" : "Tap Watch to see the sign", 38, Ink);
            Fill((RectTransform)hint.transform, 20, 0, 20, 0);

            var cameraObject = new GameObject("CameraImage", typeof(RectTransform), typeof(RawImage));
            cameraObject.transform.SetParent(media, false);
            Fill((RectTransform)cameraObject.transform);
            cameraObject.GetComponent<RawImage>().raycastTarget = false;
            cameraObject.SetActive(false);

            var status = MakeText(rect, "Status", "", 42, Ink, true); Size(status.gameObject, 70);
            var buttons = NewRect("Buttons", rect); Size(buttons.gameObject, 110); Row(buttons, 16);
            var learn = MakeButton(buttons, "LearnButton", "Watch", "blue", 110);
            Button review = withReview ? MakeButton(buttons, "ReviewButton", "Practice", "green", 110) : null;

            var so = new SerializedObject(card);
            Set(so, "wordText", word); Set(so, "mediaSlot", media); Set(so, "hintText", hint);
            Set(so, "cameraImage", cameraObject.GetComponent<RawImage>()); Set(so, "frame", frame);
            Set(so, "statusText", status); Set(so, "learnButton", learn); Set(so, "reviewButton", review);
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        private static void MakeTutorialPage(RectTransform pager, string caption)
        {
            var page = NewRect("Page", pager); Fill(page); Stack(page, 0, 16);
            var frame = MakeImage(page, "PictureFrame", Spr("frame"), Color.white); Size(frame.gameObject, 400, -1, 1);
            var picture = new GameObject("Picture", typeof(RectTransform), typeof(RawImage)); // drop a screenshot into Texture
            picture.transform.SetParent(frame.transform, false);
            Fill((RectTransform)picture.transform, 14, 14, 14, 14);
            picture.GetComponent<RawImage>().color = new Color(0.86f, 0.87f, 0.9f);
            var text = MakeText(page, "Caption", caption, 46, Ink, true); Size(text.gameObject, 80);
        }

        private static SwipePager MakePager(RectTransform parent, string name)
        {
            var rect = NewRect(name, parent); Fill(rect);
            rect.gameObject.AddComponent<RectMask2D>();
            rect.gameObject.AddComponent<Image>().color = None; // catches drags
            return rect.gameObject.AddComponent<SwipePager>();
        }

        // =============================================================== tiny helpers

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Fill(RectTransform r, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Pin to the left (0) or right (1) side of the header, vertically centred.</summary>
        private static void Corner(RectTransform r, int side, float x)
        {
            r.anchorMin = r.anchorMax = new Vector2(side, 0.5f); r.pivot = new Vector2(side, 0.5f);
            r.sizeDelta = new Vector2(80, 80); r.anchoredPosition = new Vector2(x, 0);
            r.GetComponent<LayoutElement>().ignoreLayout = true;
        }

        private static void Edge(RectTransform r, int side, float x)
        {
            r.anchorMin = r.anchorMax = new Vector2(side, 0.5f); r.pivot = new Vector2(side, 0.5f);
            r.sizeDelta = new Vector2(80, 80); r.anchoredPosition = new Vector2(x, 0);
        }

        private static void Stack(RectTransform r, float padding, float spacing)
        {
            var group = r.gameObject.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            group.spacing = spacing;
            group.childAlignment = TextAnchor.UpperCenter;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true; group.childForceExpandHeight = false;
        }

        private static void Row(RectTransform r, float spacing)
        {
            var group = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true; group.childForceExpandHeight = true;
        }

        private static LayoutElement Size(GameObject go, float minHeight = -1, float preferredHeight = -1, float flexibleHeight = -1)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (minHeight >= 0) element.minHeight = minHeight;
            if (preferredHeight >= 0) element.preferredHeight = preferredHeight;
            if (flexibleHeight >= 0) element.flexibleHeight = flexibleHeight;
            return element;
        }

        private static Image MakeImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = sprite != null ? Color.white : color;
            return image;
        }

        private static TMP_Text MakeText(Transform parent, string name, string text, float size, Color color, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            var skin = UiSkin.Resolve();
            if (skin.font != null) t.font = skin.font;
            t.text = text; t.fontSize = size; t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.raycastTarget = false;
            return t;
        }

        private static Button MakeButton(Transform parent, string name, string label, string kind, float height)
        {
            var image = MakeImage(parent, name, ButtonSprite(kind), Fallback(kind));
            var element = image.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = MakeText(image.transform, "Label", label, 46, kind == "grey" ? Ink : Color.white, true);
            Fill((RectTransform)text.transform);
            return button;
        }

        /// <summary>
        /// If a settings.png sprite is anywhere in the project, the Open button becomes that picture (no text, no backdrop).
        /// The PNG itself is never changed; only its import type is set to Sprite when it isn't already.
        /// </summary>
        private static void UseSettingsIcon(Button button)
        {
            foreach (string guid in AssetDatabase.FindAssets("settings t:Texture2D"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.Equals(Path.GetFileNameWithoutExtension(path), "settings", System.StringComparison.OrdinalIgnoreCase)) continue;

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.SaveAndReimport();
                }
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (icon == null) continue;

                var image = button.GetComponent<Image>();
                image.sprite = icon;
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
                image.color = Color.white;
                Object.DestroyImmediate(button.GetComponentInChildren<TMP_Text>().gameObject);
                ((RectTransform)button.transform).sizeDelta = new Vector2(110, 110);
                return;
            }
            Debug.Log("[Settings] No settings.png found in the project; the Open button says \"Settings\".");
        }

        /// <summary>Swap a button's letter for an icon (if the icon is in the project; otherwise the letter stays).</summary>
        private static void UseIcon(Button button, Sprite icon)
        {
            if (icon == null) return;
            var label = button.GetComponentInChildren<TMP_Text>();
            Object.DestroyImmediate(label.gameObject);
            var image = MakeImage(button.transform, "Icon", icon, Color.white);
            var rect = (RectTransform)image.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(44, 44);
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
        }

        private static Button MakeIconButton(Transform parent, string name, Sprite icon, string fallbackLabel)
        {
            var image = MakeImage(parent, name, icon, Fallback("grey"));
            image.type = Image.Type.Simple;
            var element = image.gameObject.AddComponent<LayoutElement>();
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (icon == null) { var text = MakeText(image.transform, "Label", fallbackLabel, 50, Ink, true); Fill((RectTransform)text.transform); }
            return button;
        }

        private static void Set(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property == null) { Debug.LogWarning("[Settings] Missing field " + field); return; }
            property.objectReferenceValue = value;
        }

        private static void SetArray<T>(SerializedObject so, string field, T[] values) where T : Object
        {
            var property = so.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
