using System.IO;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers / Build Race Settings Prefab
    /// Builds Assets/Prefabs/UI/SettingsMenuRace.prefab from scratch (a small, clean popup).
    /// It writes over the existing file, so the copy in the Game scene updates by itself.
    /// Re-running replaces your hand edits in this prefab.
    /// </summary>
    public static class RaceSettingsBuilder
    {
        private const string PrefabPath = "Assets/Prefabs/UI/SettingsMenuRace.prefab";
        private const string Art = "Assets/Art/UI/ui_kn_";
        private static readonly Color Gold = new Color(0.941f, 0.827f, 0.408f);   // #F0D368

        private static Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        [MenuItem("Sign Racers/Build Race Settings Prefab")]
        public static void Build()
        {
            if (File.Exists(PrefabPath) && !EditorUtility.DisplayDialog("Race settings",
                    "This rebuilds SettingsMenuRace.prefab and replaces any edits you made to it. Continue?", "Rebuild", "Cancel"))
                return;
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var skin = UiSkin.Resolve();

            var root = new GameObject("SettingsMenuRace", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            var view = root.AddComponent<RaceSettingsView>();
            var practice = root.AddComponent<PracticeController>();
            var rootRect = (RectTransform)root.transform;

            // ---- open button (your settings icon, top right)
            var safe = New("SafeArea", rootRect);   // keeps the button clear of the notch
            Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();
            var open = New("OpenButton", safe);
            var openImage = open.gameObject.AddComponent<Image>();
            openImage.sprite = FindSettingsIcon();
            openImage.preserveAspect = true;
            if (openImage.sprite == null) { openImage.color = new Color(0.18f, 0.71f, 0.94f); Label(open, "Settings", 34, skin); }
            var openClick = open.gameObject.AddComponent<Button>();
            openClick.targetGraphic = openImage;
            open.anchorMin = open.anchorMax = open.pivot = Vector2.one;
            open.sizeDelta = new Vector2(110, 110);
            open.anchoredPosition = new Vector2(-35, -24);   // from the top-right corner of the safe area

            // ---- dim overlay + card (the card grows to fit what is inside it)
            var overlay = New("Overlay", rootRect);
            overlay.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);
            Stretch(overlay);
            var card = New("Card", overlay);
            var cardImage = card.gameObject.AddComponent<Image>();
            cardImage.sprite = skin.row;
            cardImage.type = skin.row != null ? Image.Type.Sliced : Image.Type.Simple;
            cardImage.color = Gold;
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(900, 0);
            Stack(card, 30, 20);
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // ---- header: centred title, red X
            var header = New("Header", card); Size(header.gameObject, 90);
            var title = Text(header, "Title", "Refresher", 70, skin.textColor, skin.font, TextAlignmentOptions.Center);
            Stretch((RectTransform)title.transform, 110, 0, 110, 0);
            var close = New("CloseButton", header);
            var closeImage = close.gameObject.AddComponent<Image>();
            closeImage.sprite = Spr("button_red_gloss");
            closeImage.type = Image.Type.Sliced;
            if (closeImage.sprite == null) closeImage.color = new Color(0.96f, 0.25f, 0.35f);
            var closeButton = close.gameObject.AddComponent<Button>(); closeButton.targetGraphic = closeImage;
            close.anchorMin = close.anchorMax = close.pivot = new Vector2(1, 0.5f);
            close.sizeDelta = new Vector2(80, 80); close.anchoredPosition = Vector2.zero;
            var cross = New("Icon", close);
            Stretch(cross, 18, 18, 18, 18);
            var crossImage = cross.gameObject.AddComponent<Image>();
            crossImage.sprite = Spr("icon_cross"); crossImage.raycastTarget = false; crossImage.preserveAspect = true;
            if (crossImage.sprite == null) { crossImage.enabled = false; Label(close, "X", 56, skin); }

            // ---- main: caption, chips, the sign, leave
            var main = New("Main", card); Stack(main, 0, 20);
            var caption = Text(main, "Caption", "This race's signs", 40, skin.textColor, skin.font, TextAlignmentOptions.MidlineLeft);
            Size(caption.gameObject, 50);

            var chipRow = New("Chips", main); Size(chipRow.gameObject, 60);
            var line = chipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            line.spacing = 10; line.childControlWidth = line.childControlHeight = true; line.childForceExpandWidth = line.childForceExpandHeight = true;
            var chips = new Button[5];
            for (int i = 0; i < chips.Length; i++)
            {
                var chip = New("Chip" + (i + 1), chipRow);
                var chipImage = chip.gameObject.AddComponent<Image>();
                chipImage.sprite = skin.row;
                chipImage.type = skin.row != null ? Image.Type.Sliced : Image.Type.Simple;
                chipImage.color = skin.RowColor;
                chips[i] = chip.gameObject.AddComponent<Button>(); chips[i].targetGraphic = chipImage;
                var label = Text(chip, "Label", "", 28, skin.textColor, skin.font, TextAlignmentOptions.Center);
                label.enableAutoSizing = true; label.fontSizeMin = 18; label.fontSizeMax = 28;
                Stretch((RectTransform)label.transform, 6, 0, 6, 0);
            }

            // the sign: word, video frame (exactly 16:9 inside), hidden LEARN button (a chip tap presses it)
            var sign = New("SignCard", main); Stack(sign, 0, 10);
            sign.gameObject.AddComponent<Image>().color = Color.clear;   // catches the swipe anywhere on the card
            var swipeStep = sign.gameObject.AddComponent<SwipeStep>();
            var signCard = sign.gameObject.AddComponent<PracticeCard>();
            var word = Text(sign, "Word", "WORD", 90, skin.textColor, skin.font, TextAlignmentOptions.Center);
            Size(word.gameObject, 110);
            var frame = New("MediaFrame", sign);
            var frameImage = frame.gameObject.AddComponent<Image>();
            frameImage.sprite = Spr("frame"); frameImage.type = Image.Type.Sliced;
            Size(frame.gameObject, 485);   // 840 wide - 28 border = 812 -> 457 high video + 28 border
            var media = New("Media", frame); Stretch(media, 14, 14, 14, 14);
            var hint = Text(media, "Hint", "Tap a word above to watch the sign", 38, skin.textColor, skin.bodyFont != null ? skin.bodyFont : skin.font, TextAlignmentOptions.Center);
            Stretch((RectTransform)hint.transform, 20, 0, 20, 0);
            var cameraObject = new GameObject("CameraImage", typeof(RectTransform), typeof(RawImage));
            cameraObject.transform.SetParent(media, false);
            Stretch((RectTransform)cameraObject.transform);
            cameraObject.GetComponent<RawImage>().raycastTarget = false;
            cameraObject.SetActive(false);
            var status = Text(sign, "Status", "", 36, skin.textColor, skin.font, TextAlignmentOptions.Center);
            Size(status.gameObject, 40);
            var learn = New("LearnButton", sign);
            learn.gameObject.AddComponent<Image>().color = Color.clear;
            var learnButton = learn.gameObject.AddComponent<Button>();
            learn.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            learn.gameObject.SetActive(false);

            var divider = New("Divider", main);
            divider.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.1f, 0.3f, 0.15f);
            Size(divider.gameObject, 4);
            var leave = MakeButton(main, "LeaveButton", "Leave game", "red", 120, skin);

            // ---- confirm: shown instead of Main
            var confirm = New("Confirm", card); Stack(confirm, 0, 20);
            confirm.gameObject.SetActive(false);
            var info = Text(confirm, "Info", "Leave the race and go back to the main menu?", 48, skin.textColor, skin.font, TextAlignmentOptions.Center);
            Size(info.gameObject, 130);
            var yes = MakeButton(confirm, "YesButton", "Yes, leave", "red", 120, skin);
            var no = MakeButton(confirm, "StayButton", "Stay", "green", 120, skin);

            // ---- wire it up
            var cso = new SerializedObject(signCard);
            cso.FindProperty("wordText").objectReferenceValue = word;
            cso.FindProperty("mediaSlot").objectReferenceValue = media;
            cso.FindProperty("hintText").objectReferenceValue = hint;
            cso.FindProperty("cameraImage").objectReferenceValue = cameraObject.GetComponent<RawImage>();
            cso.FindProperty("frame").objectReferenceValue = frameImage;
            cso.FindProperty("statusText").objectReferenceValue = status;
            cso.FindProperty("learnButton").objectReferenceValue = learnButton;
            cso.ApplyModifiedPropertiesWithoutUndo();

            var so = new SerializedObject(view);
            so.FindProperty("openButton").objectReferenceValue = open;
            so.FindProperty("openClick").objectReferenceValue = openClick;
            so.FindProperty("closeButton").objectReferenceValue = closeButton;
            so.FindProperty("overlay").objectReferenceValue = overlay.gameObject;
            so.FindProperty("signCard").objectReferenceValue = signCard;
            so.FindProperty("main").objectReferenceValue = main.gameObject;
            so.FindProperty("confirm").objectReferenceValue = confirm.gameObject;
            so.FindProperty("leaveButton").objectReferenceValue = leave;
            so.FindProperty("confirmYes").objectReferenceValue = yes;
            so.FindProperty("confirmNo").objectReferenceValue = no;
            so.FindProperty("practice").objectReferenceValue = practice;
            var chipsView = chipRow.gameObject.AddComponent<ChipRow>();
            var chipsObject = new SerializedObject(chipsView);
            var chipsProperty = chipsObject.FindProperty("chips");
            chipsProperty.arraySize = chips.Length;
            for (int i = 0; i < chips.Length; i++) chipsProperty.GetArrayElementAtIndex(i).objectReferenceValue = chips[i];
            chipsObject.ApplyModifiedPropertiesWithoutUndo();
            so.FindProperty("chips").objectReferenceValue = chipsView;
            so.FindProperty("swipe").objectReferenceValue = swipeStep;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[Settings] Built " + PrefabPath + ". The copy in the Game scene updates by itself.");
        }

        // ------------------------------------------------------------------ helpers

        private static Sprite FindSettingsIcon()
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/settings.png"))
                if (asset is Sprite sprite) return sprite;
            return null;
        }

        private static RectTransform New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform r, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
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

        /// <summary>A fixed height: nothing in the card stretches.</summary>
        private static void Size(GameObject go, float height)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
            element.flexibleHeight = 0;
        }

        private static TMP_Text Text(Transform parent, string name, string text, float size, Color color, TMP_FontAsset font, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private static void Label(RectTransform parent, string text, float size, UiSkin skin)
        {
            var label = Text(parent, "Label", text, size, Color.white, skin.font, TextAlignmentOptions.Center);
            Stretch((RectTransform)label.transform);
        }

        private static Button MakeButton(Transform parent, string name, string label, string kind, float height, UiSkin skin)
        {
            var rect = New(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Spr(kind == "red" ? "button_red_gloss" : "button_" + kind);
            image.type = Image.Type.Sliced;
            if (image.sprite == null) image.color = kind == "red" ? new Color(0.96f, 0.25f, 0.35f) : new Color(0.13f, 0.77f, 0.54f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            Size(rect.gameObject, height);
            Label(rect, label, 56, skin);
            return button;
        }
    }
}
