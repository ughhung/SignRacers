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
    /// Sign Racers > Use Track Rows In Menu. Open the MainMenu scene first.
    /// Turns the Solo track screen into a list of rows like the game mode screen (see SoloTrackCards): it removes the old swipe area, banners and
    /// arrow buttons, then adds a scroll view with a hidden row template and connects it. It also switches the old button list
    /// (TrackList) off and lines up the whole panel: the title across the top, the list in the middle, CHOOSE and Back at the bottom.
    /// Running it again replaces the list and puts the title, CHOOSE and Back back in these places (hand edits to them are lost).
    /// Put this file in a folder named Editor.
    /// </summary>
    public static class UseTrackRowsInMenu
    {
        private const float SideMargin = 60f, TopMargin = 300f, BottomMargin = 400f;
        private const float RowHeight = 240f, PictureWidth = 320f, Inset = 14f, Gap = 28f;   // the same row look as the game mode screen, with a small picture on the left

        [MenuItem("Sign Racers/Use Track Rows In Menu")]
        public static void Build()
        {
            var menu = Object.FindFirstObjectByType<MenuController>();
            if (menu == null)
            {
                EditorUtility.DisplayDialog("Open the menu scene", "Open the MainMenu scene first (the one with the MenuController), then run this again.", "OK");
                return;
            }

            var menuObject = new SerializedObject(menu);
            var trackPanel = menuObject.FindProperty("trackPanel").objectReferenceValue as GameObject;
            var old = trackPanel != null ? trackPanel.GetComponentInChildren<SoloTrackCards>(true) : null;
            if (old == null)
            {
                EditorUtility.DisplayDialog("No track screen", "The menu has no track screen with a Solo Track Cards component. Nothing was changed.", "OK");
                return;
            }

            // The panel itself carries the Solo Track Cards script: CHOOSE moves up into the panel and the extra TrackCards object goes.
            var panel = (RectTransform)trackPanel.transform;
            var chooseButton = (Button)new SerializedObject(old).FindProperty("chooseButton").objectReferenceValue;   // found by the script's own link
            chooseButton.transform.SetParent(panel, false);
            var cards = trackPanel.GetComponent<SoloTrackCards>();
            if (cards == null) cards = trackPanel.AddComponent<SoloTrackCards>();
            if (old != cards) Object.DestroyImmediate(old.gameObject);
            menuObject.FindProperty("trackCards").objectReferenceValue = cards;
            menuObject.ApplyModifiedPropertiesWithoutUndo();

            var stale = panel.Find("TrackScroll");
            if (stale != null) Object.DestroyImmediate(stale.gameObject);

            // The rest of the panel: the old button list off, then the title, CHOOSE and Back in their places.
            panel.Find("TrackList").gameObject.SetActive(false);
            Place((RectTransform)panel.Find("Title"), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(-2f * SideMargin, 160f));
            Place((RectTransform)chooseButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 210f), new Vector2(700f, 150f));
            Place((RectTransform)panel.Find("BackButton"), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(-2f * SideMargin, 120f));

            UiSkin skin = VotingBuilder.EnsureSkin();
            Sprite plain = RaceHudBuilder.GetPanelSprite();

            // The scroll view, between the title and the CHOOSE button.
            var scrollRect = RaceHudBuilder.MakeRect("TrackScroll", panel);
            Undo.RegisterCreatedObjectUndo(scrollRect.gameObject, "Add Track Rows");
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(SideMargin, BottomMargin);
            scrollRect.offsetMax = new Vector2(-SideMargin, -TopMargin);
            scrollRect.gameObject.AddComponent<RectMask2D>();
            var catcher = scrollRect.gameObject.AddComponent<Image>();   // transparent: lets a drag start in the gaps too
            catcher.color = new Color(0f, 0f, 0f, 0f);
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();

            var content = RaceHudBuilder.MakeRect("Content", scrollRect);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var stack = content.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = Gap;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = content;
            scroll.viewport = scrollRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;

            // The row template: frame (the button), a picture box on the left that crops, the name on the right.
            var rowRect = RaceHudBuilder.MakeRect("RowTemplate", content);
            rowRect.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;
            var frame = rowRect.gameObject.AddComponent<Image>();
            frame.sprite = VotingBuilder.Pick(skin.row, plain);
            frame.type = Image.Type.Sliced;
            frame.color = skin.RowColor;
            var button = rowRect.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;

            var pictureBox = RaceHudBuilder.MakeRect("PictureBox", rowRect);
            pictureBox.anchorMin = Vector2.zero;
            pictureBox.anchorMax = new Vector2(0f, 1f);
            pictureBox.pivot = new Vector2(0f, 0.5f);
            pictureBox.anchoredPosition = new Vector2(Inset, 0f);
            pictureBox.sizeDelta = new Vector2(PictureWidth, -2f * Inset);
            pictureBox.gameObject.AddComponent<RectMask2D>();
            var pictureRect = RaceHudBuilder.MakeRect("Picture", pictureBox);
            var picture = pictureRect.gameObject.AddComponent<Image>();
            picture.color = new Color(0.08f, 0.08f, 0.08f, 1f);   // shows until a track has a thumbnail
            picture.raycastTarget = false;
            var fit = pictureRect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;   // fills the box and crops the overflow, never stretches
            fit.aspectRatio = 1.75f;

            var title = RaceHudBuilder.MakeText("Name", rowRect, "Track", 56, TextAlignmentOptions.Left, skin.textColor);
            title.fontStyle = FontStyles.Bold;
            if (skin.font != null) title.font = skin.font;
            title.raycastTarget = false;
            RaceHudBuilder.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(Inset + PictureWidth + 32f, 0f);
            title.rectTransform.offsetMax = new Vector2(-32f, 0f);

            rowRect.gameObject.SetActive(false);

            var cardsObject = new SerializedObject(cards);
            cardsObject.FindProperty("listContent").objectReferenceValue = content;
            cardsObject.FindProperty("rowTemplate").objectReferenceValue = button;
            cardsObject.FindProperty("chooseButton").objectReferenceValue = chooseButton;
            cardsObject.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            EditorSceneManager.SaveScene(menu.gameObject.scene);
            Selection.activeGameObject = scrollRect.gameObject;
            Debug.Log("[TrackRows] The track screen is now a list of rows and the scene is saved. The rows appear in Play mode.");
        }

        private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
#endif
