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
    /// Sign Racers > Use Track Path In Menu. Open the MainMenu scene first.
    /// Turns the Solo track screen from swipeable cards into a level path (see SoloTrackCards): it removes the swipe area and the two
    /// arrow buttons, then adds the path area, the hidden stop and dot templates and the preview card, and connects them.
    /// The title, Back button and CHOOSE button stay as they are. Running it again replaces the path (hand edits to it are lost).
    /// Put this file in a folder named Editor.
    /// </summary>
    public static class UseTrackPathInMenu
    {
        private const float SideMargin = 60f, TopMargin = 340f, BottomMargin = 480f;
        private const float NodeSize = 150f, DotSize = 22f, CardWidth = 440f, CardHeight = 330f;

        [MenuItem("Sign Racers/Use Track Path In Menu")]
        public static void Build()
        {
            var menu = Object.FindFirstObjectByType<MenuController>();
            if (menu == null)
            {
                EditorUtility.DisplayDialog("Open the menu scene", "Open the MainMenu scene first (the one with the MenuController), then run this again.", "OK");
                return;
            }

            var trackPanel = new SerializedObject(menu).FindProperty("trackPanel").objectReferenceValue as GameObject;
            var cards = trackPanel != null ? trackPanel.GetComponentInChildren<SoloTrackCards>(true) : null;
            if (cards == null)
            {
                EditorUtility.DisplayDialog("No track screen", "The menu has no track screen with a Solo Track Cards component. Nothing was changed.", "OK");
                return;
            }

            var root = (RectTransform)cards.transform;
            foreach (string old in new[] { "TrackPath", "TrackPager", "PrevTrackButton", "NextTrackButton" })
            {
                var stale = root.Find(old);
                if (stale != null) Object.DestroyImmediate(stale.gameObject);
            }
            var chooseButton = root.Find("ChooseButton").GetComponent<Button>();

            UiSkin skin = VotingBuilder.EnsureSkin();
            Sprite plain = RaceHudBuilder.GetPanelSprite();

            var path = RaceHudBuilder.MakeRect("TrackPath", root);
            Undo.RegisterCreatedObjectUndo(path.gameObject, "Add Track Path");
            path.anchorMin = Vector2.zero;
            path.anchorMax = Vector2.one;
            path.offsetMin = new Vector2(SideMargin, BottomMargin);
            path.offsetMax = new Vector2(-SideMargin, -TopMargin);

            // The dot: a small rounded square in a soft version of the text colour.
            var dotRect = RaceHudBuilder.MakeRect("DotTemplate", path);
            Center(dotRect, DotSize, DotSize);
            var dot = dotRect.gameObject.AddComponent<Image>();
            dot.sprite = plain;
            dot.type = Image.Type.Sliced;
            dot.color = new Color(skin.textColor.r, skin.textColor.g, skin.textColor.b, 0.35f);
            dot.raycastTarget = false;
            dotRect.gameObject.SetActive(false);

            // The stop: a round-cornered button with the track number.
            var nodeRect = RaceHudBuilder.MakeRect("NodeTemplate", path);
            Center(nodeRect, NodeSize, NodeSize);
            var nodeImage = nodeRect.gameObject.AddComponent<Image>();
            nodeImage.sprite = VotingBuilder.Pick(skin.row, plain);
            nodeImage.type = Image.Type.Sliced;
            nodeImage.color = skin.RowColor;
            var node = nodeRect.gameObject.AddComponent<Button>();
            node.targetGraphic = nodeImage;
            var number = RaceHudBuilder.MakeText("Label", nodeRect, "1", 64, TextAlignmentOptions.Center, skin.textColor);
            RaceHudBuilder.Stretch(number.rectTransform);
            number.fontStyle = FontStyles.Bold;
            if (skin.font != null) number.font = skin.font;
            number.raycastTarget = false;
            nodeRect.gameObject.SetActive(false);

            // The preview card: frame, picture, name. The picture's dark colour shows until a track has a thumbnail.
            var cardRect = RaceHudBuilder.MakeRect("PreviewCard", path);
            Center(cardRect, CardWidth, CardHeight);
            var frame = cardRect.gameObject.AddComponent<Image>();
            frame.sprite = VotingBuilder.Pick(skin.frame, plain);
            frame.type = Image.Type.Sliced;
            frame.color = skin.frame != null ? Color.white : new Color(1f, 1f, 1f, 0.15f);
            var card = cardRect.gameObject.AddComponent<Button>();
            card.targetGraphic = frame;

            var preview = RaceHudBuilder.MakeRect("Preview", cardRect);
            RaceHudBuilder.PinTop(preview, -20, 392, 220);
            var previewImage = preview.gameObject.AddComponent<Image>();
            previewImage.color = new Color(0.08f, 0.08f, 0.08f, 1f);
            previewImage.raycastTarget = false;

            var label = RaceHudBuilder.MakeText("Name", cardRect, "Track", 44, TextAlignmentOptions.Center, skin.textColor);
            label.fontStyle = FontStyles.Bold;
            if (skin.font != null) label.font = skin.font;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(1f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
            label.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            label.rectTransform.sizeDelta = new Vector2(-40f, 64f);

            var cardsObject = new SerializedObject(cards);
            cardsObject.FindProperty("path").objectReferenceValue = path;
            cardsObject.FindProperty("nodeTemplate").objectReferenceValue = node;
            cardsObject.FindProperty("dotTemplate").objectReferenceValue = dot;
            cardsObject.FindProperty("previewCard").objectReferenceValue = card;
            cardsObject.FindProperty("previewImage").objectReferenceValue = previewImage;
            cardsObject.FindProperty("previewName").objectReferenceValue = label;
            cardsObject.FindProperty("chooseButton").objectReferenceValue = chooseButton;
            cardsObject.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            EditorSceneManager.SaveScene(menu.gameObject.scene);
            Selection.activeGameObject = path.gameObject;
            Debug.Log("[TrackPath] The track screen is now a level path and the scene is saved. Tick the track panel in the Inspector to see it (the stops appear in Play mode).");
        }

        private static void Center(RectTransform rect, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
#endif
