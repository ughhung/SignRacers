#if UNITY_EDITOR
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Use Mode Rows In Menu. Open the MainMenu scene first.
    /// Turns the Solo "How do you want to play?" screen (ModePanel) from three swipeable cards into three rows:
    /// Sign to Race, Tap to Race, Hybrid. It removes the swipe area and the two arrow buttons, builds the rows inside a
    /// Vertical Layout Group (so you can resize or restyle them by hand), and connects them and the CHOOSE button to the
    /// new PromptModeCards script. The title, Back button and CHOOSE button stay as they are.
    /// Running it again replaces the rows (hand edits to them are lost). Put this file in a folder named Editor.
    /// </summary>
    public static class UseModeRowsInMenu
    {
        private const float RowHeight = 280f, RowGap = 28f, SideMargin = 60f, TopMargin = 340f, BottomMargin = 480f;

        private static readonly string[] Keys = { "Sign", "Tap", "Hybrid" };
        private static readonly string[] Names = { "SIGN TO RACE", "TAP TO RACE", "HYBRID" };
        private static readonly string[] Blurbs =
        {
            "Sign the word on your camera to boost.",
            "Watch the clip, then tap the right word.",
            "A mix: sometimes you sign, sometimes you tap.",
        };

        [MenuItem("Sign Racers/Use Mode Rows In Menu")]
        public static void Build()
        {
            var menu = Object.FindFirstObjectByType<MenuController>();
            if (menu == null)
            {
                EditorUtility.DisplayDialog("Open the menu scene", "Open the MainMenu scene first (the one with the MenuController), then run this again.", "OK");
                return;
            }

            var modePanel = new SerializedObject(menu).FindProperty("modePanel").objectReferenceValue as GameObject;
            var cards = modePanel != null ? modePanel.GetComponent<PromptModeCards>() : null;
            if (cards == null)
            {
                EditorUtility.DisplayDialog("No mode screen", "The menu has no Mode Panel with a Prompt Mode Cards component. Nothing was changed.", "OK");
                return;
            }

            var panel = (RectTransform)modePanel.transform;
            foreach (string old in new[] { "ModeRows", "ModePager", "PrevModeButton", "NextModeButton" })
            {
                var stale = panel.Find(old);
                if (stale != null) Object.DestroyImmediate(stale.gameObject);
            }
            var chooseButton = panel.Find("ChooseButton").GetComponent<Button>();

            UiSkin skin = VotingBuilder.EnsureSkin();
            Sprite plain = RaceHudBuilder.GetPanelSprite();

            var list = RaceHudBuilder.MakeRect("ModeRows", panel);
            Undo.RegisterCreatedObjectUndo(list.gameObject, "Add Mode Rows");
            list.anchorMin = Vector2.zero;
            list.anchorMax = Vector2.one;
            list.offsetMin = new Vector2(SideMargin, BottomMargin);
            list.offsetMax = new Vector2(-SideMargin, -TopMargin);
            var stack = list.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = RowGap;
            stack.childAlignment = TextAnchor.MiddleCenter;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            var buttons = new Button[Keys.Length];
            for (int i = 0; i < buttons.Length; i++) buttons[i] = MakeRow(list, skin, plain, Keys[i], Names[i], Blurbs[i]);

            var cardsObject = new SerializedObject(cards);
            var rows = cardsObject.FindProperty("rows");
            rows.arraySize = buttons.Length;
            for (int i = 0; i < buttons.Length; i++) rows.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
            cardsObject.FindProperty("chooseButton").objectReferenceValue = chooseButton;
            cardsObject.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            EditorSceneManager.SaveScene(menu.gameObject.scene);
            Selection.activeGameObject = list.gameObject;
            Debug.Log("[ModeRows] The mode screen now has three rows and the scene is saved. Tick ModePanel in the Inspector to see them.");
        }

        private static Button MakeRow(RectTransform parent, UiSkin skin, Sprite plain, string key, string name, string blurb)
        {
            var row = RaceHudBuilder.MakeRect("Row_" + key, parent);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;
            var image = row.gameObject.AddComponent<Image>();
            image.sprite = VotingBuilder.Pick(skin.row, plain);
            image.type = Image.Type.Sliced;
            image.color = skin.RowColor;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var title = RaceHudBuilder.MakeText("Name", row, name, 56, TextAlignmentOptions.Left, skin.textColor);
            title.fontStyle = FontStyles.Bold;
            if (skin.font != null) title.font = skin.font;
            title.enableAutoSizing = true;
            title.fontSizeMin = 30;
            title.fontSizeMax = 56;
            title.raycastTarget = false;
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -28f);
            titleRect.sizeDelta = new Vector2(-80f, 80f);

            var text = RaceHudBuilder.MakeText("Blurb", row, blurb, 38, TextAlignmentOptions.TopLeft, skin.textColor);
            if (skin.bodyFont != null) text.font = skin.bodyFont;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(40f, 24f);
            textRect.offsetMax = new Vector2(-40f, -116f);
            return button;
        }
    }
}
#endif
