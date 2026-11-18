using System.IO;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers / Restyle Settings (Main Menu Page)
    /// Turns Assets/Prefabs/UI/SettingsMenu.prefab into the full-screen yellow page with rows: Tutorial, Dictionary, Player name.
    /// The race popup is separate: "Build Race Settings Prefab".
    /// It edits the prefab in place; running it again rebuilds only the three rows.
    /// </summary>
    public static class SettingsPageBuilder
    {
        private static readonly Color Gold = new Color(0.941f, 0.827f, 0.408f);   // #F0D368

        [MenuItem("Sign Racers/Restyle Settings (Main Menu Page)")]
        public static void Restyle()
        {
            string path = SettingsBuilder.SettingsPath;
            if (!File.Exists(path)) { Debug.LogError("[Settings] " + path + " not found."); return; }

            var skin = UiSkin.Resolve();
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = root.GetComponent<SettingsView>();
                Rect("Overlay", root).GetComponent<Image>().color = Gold;

                var card = Rect("Overlay/Card", root);
                var cardImage = card.GetComponent<Image>();
                cardImage.sprite = null; cardImage.color = Gold;
                card.anchorMin = Vector2.zero; card.anchorMax = Vector2.one;
                card.pivot = new Vector2(0.5f, 0.5f);
                card.offsetMin = card.offsetMax = Vector2.zero;

                var header = Rect("Overlay/Card/Header", root);
                var headerImage = header.GetComponent<Image>();
                headerImage.sprite = null; headerImage.color = Color.clear;
                header.sizeDelta = new Vector2(0, 160);

                var title = Rect("Overlay/Card/Header/Title", root).GetComponent<TMP_Text>();
                title.alignment = TextAlignmentOptions.Midline;
                var titleRect = title.rectTransform;
                titleRect.offsetMin = new Vector2(140, titleRect.offsetMin.y);   // same space each side, so the title sits dead centre
                titleRect.offsetMax = new Vector2(-140, titleRect.offsetMax.y);
                title.color = skin.textColor;
                if (skin.font != null) title.font = skin.font;
                title.enableAutoSizing = true; title.fontSizeMin = 40; title.fontSizeMax = 90; title.fontSize = 90;

                // The header arrow goes; a Back button sits at the bottom instead (shown on every page except the main one).
                var oldBack = root.transform.Find("Overlay/Card/Header/BackButton");
                if (oldBack != null) Object.DestroyImmediate(oldBack.gameObject);
                var oldBottom = root.transform.Find("Overlay/Card/BottomBack");
                if (oldBottom != null) Object.DestroyImmediate(oldBottom.gameObject);
                var backButton = MakeBackButton(card, skin);

                var body = Rect("Overlay/Card/Body", root);
                body.offsetMin = new Vector2(40, 190);   // room for the Back button
                body.offsetMax = new Vector2(-40, -160);

                // ---- rows
                var group = Rect("Overlay/Card/Body/HomePage/MenuGroup", root);
                for (int i = group.childCount - 1; i >= 0; i--) Object.DestroyImmediate(group.GetChild(i).gameObject);
                var stack = group.GetComponent<VerticalLayoutGroup>() ?? group.gameObject.AddComponent<VerticalLayoutGroup>();
                stack.spacing = 12; stack.padding = new RectOffset(0, 0, 0, 0);
                stack.childAlignment = TextAnchor.UpperCenter;
                stack.childControlWidth = stack.childControlHeight = true;
                stack.childForceExpandWidth = true; stack.childForceExpandHeight = false;

                var tutorial = MakeRow(group, "TutorialRow", "Tutorial", "?", new Color(0.23f, 0.58f, 0.82f), false, skin);
                var dictionary = MakeRow(group, "DictionaryRow", "Dictionary", "Aa", new Color(0.25f, 0.66f, 0.38f), false, skin);
                var gap = new GameObject("Gap", typeof(RectTransform), typeof(LayoutElement));
                gap.transform.SetParent(group, false);
                gap.GetComponent<LayoutElement>().minHeight = gap.GetComponent<LayoutElement>().preferredHeight = 40;
                var player = MakeRow(group, "PlayerNameRow", "Player name", "B", new Color(0.86f, 0.58f, 0.15f), true, skin);

                // The race parts live in SettingsMenuRace now.
                foreach (string gone in new[] { "RaceGroup" })
                {
                    var t = root.transform.Find("Overlay/Card/Body/HomePage/" + gone);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
                var confirm = root.transform.Find("Overlay/Card/Body/ConfirmPage");
                if (confirm != null) Object.DestroyImmediate(confirm.gameObject);

                var so = new SerializedObject(view);
                so.FindProperty("menuTutorialButton").objectReferenceValue = tutorial.GetComponent<Button>();
                so.FindProperty("dictionaryButton").objectReferenceValue = dictionary.GetComponent<Button>();
                so.FindProperty("backButton").objectReferenceValue = backButton;
                so.FindProperty("nameRow").objectReferenceValue = player;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[Settings] Main menu page restyled.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static RectTransform Rect(string path, GameObject root)
        {
            var t = root.transform.Find(path);
            if (t == null) throw new System.Exception("[Settings] Can't find '" + path + "' in the prefab. Was it renamed?");
            return (RectTransform)t;
        }

        private static RectTransform New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static TMP_Text Text(Transform parent, string name, string text, float size, Color color, TMP_FontAsset font, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        internal static Button MakeBackButton(Transform parent, UiSkin skin)
        {
            var rect = New("BottomBack", parent);
            rect.anchorMin = new Vector2(0, 0); rect.anchorMax = new Vector2(1, 0); rect.pivot = new Vector2(0.5f, 0);
            rect.offsetMin = new Vector2(40, 40); rect.offsetMax = new Vector2(-40, 170);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = skin.row;
            image.type = skin.row != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = skin.RowColor;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var label = Text(rect, "Label", "Back", 60, skin.textColor, skin.font, TextAlignmentOptions.Center);
            Stretch((RectTransform)label.transform);
            return button;
        }

        /// <summary>[icon slot] Label ............ (value) ></summary>
        private static SettingsRow MakeRow(Transform parent, string name, string label, string glyphText, Color tint, bool hasValue, UiSkin skin)
        {
            var rect = New(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = skin.row;
            image.type = skin.row != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = skin.RowColor;
            rect.gameObject.AddComponent<Button>().targetGraphic = image;
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = 150;
            var line = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            line.padding = new RectOffset(36, 36, 0, 0); line.spacing = 28;
            line.childAlignment = TextAnchor.MiddleLeft;
            line.childControlWidth = line.childControlHeight = true;
            line.childForceExpandWidth = line.childForceExpandHeight = false;

            var slot = New("IconSlot", rect);
            var slotElement = slot.gameObject.AddComponent<LayoutElement>();
            slotElement.minWidth = slotElement.preferredWidth = 96;
            slotElement.minHeight = slotElement.preferredHeight = 96;

            var badge = New("Badge", slot).gameObject.AddComponent<Image>();
            Stretch((RectTransform)badge.transform);
            badge.color = tint; badge.raycastTarget = false;
            var glyph = Text(badge.transform, "Glyph", glyphText, 54, Color.white, skin.font, TextAlignmentOptions.Center);
            Stretch((RectTransform)glyph.transform);

            var icon = New("Icon", slot).gameObject.AddComponent<Image>();
            Stretch((RectTransform)icon.transform);
            icon.preserveAspect = true; icon.raycastTarget = false; icon.enabled = false;

            var labelText = Text(rect, "Label", label, 56, skin.textColor, skin.font, TextAlignmentOptions.MidlineLeft);
            labelText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            TMP_Text value = null;
            if (hasValue) value = Text(rect, "Value", "", 46, skin.textColor, skin.bodyFont != null ? skin.bodyFont : skin.font, TextAlignmentOptions.MidlineRight);
            else Text(rect, "Chevron", ">", 64, skin.textColor, skin.font, TextAlignmentOptions.Center);

            var row = rect.gameObject.AddComponent<SettingsRow>();
            var so = new SerializedObject(row);
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("badge").objectReferenceValue = badge;
            so.FindProperty("glyph").objectReferenceValue = glyph;
            so.FindProperty("label").objectReferenceValue = labelText;
            so.FindProperty("value").objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return row;
        }
    }
}
