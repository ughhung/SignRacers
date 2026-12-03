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
    /// Sign Racers > Use Track Banners In Menu. Open the MainMenu scene first.
    /// Turns the Solo track screen from swipeable cards into a scrolling list of banners (see SoloTrackCards): it removes the swipe area and
    /// the two arrow buttons, then adds a scroll view with a hidden banner template and connects it. It also switches the old button list
    /// (TrackList) off and lines up the whole panel: the title across the top, the list in the middle, CHOOSE and Back at the bottom.
    /// Running it again replaces the list and puts the title, CHOOSE and Back back in these places (hand edits to them are lost).
    /// Put this file in a folder named Editor.
    /// </summary>
    public static class UseTrackBannersInMenu
    {
        private const float SideMargin = 60f, TopMargin = 300f, BottomMargin = 400f;
        private const float BannerHeight = 760f, BandHeight = 130f, Inset = 12f, Gap = 32f;   // tall banners: about one and a half show at a time, so you scroll down to the next

        [MenuItem("Sign Racers/Use Track Banners In Menu")]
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
            foreach (string old in new[] { "TrackScroll", "TrackPath", "TrackPager", "PrevTrackButton", "NextTrackButton" })
            {
                var stale = root.Find(old);
                if (stale != null) Object.DestroyImmediate(stale.gameObject);
            }
            var chooseButton = root.Find("ChooseButton").GetComponent<Button>();

            // The rest of the panel: the old button list off, then the title, CHOOSE and Back in their places.
            var panel = trackPanel.transform;
            panel.Find("TrackList").gameObject.SetActive(false);
            Place((RectTransform)panel.Find("Title"), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(-2f * SideMargin, 160f));
            Place((RectTransform)chooseButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 210f), new Vector2(700f, 150f));
            Place((RectTransform)panel.Find("BackButton"), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(-2f * SideMargin, 120f));

            UiSkin skin = VotingBuilder.EnsureSkin();
            Sprite plain = RaceHudBuilder.GetPanelSprite();

            // The scroll view, between the title and the CHOOSE button.
            var scrollRect = RaceHudBuilder.MakeRect("TrackScroll", root);
            Undo.RegisterCreatedObjectUndo(scrollRect.gameObject, "Add Track Banners");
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

            // The banner template: frame (the button), picture box that crops, name band.
            var bannerRect = RaceHudBuilder.MakeRect("BannerTemplate", content);
            bannerRect.gameObject.AddComponent<LayoutElement>().preferredHeight = BannerHeight;
            var frame = bannerRect.gameObject.AddComponent<Image>();
            frame.sprite = VotingBuilder.Pick(skin.row, plain);
            frame.type = Image.Type.Sliced;
            frame.color = skin.RowColor;
            var button = bannerRect.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;

            var pictureBox = RaceHudBuilder.MakeRect("PictureBox", bannerRect);
            pictureBox.anchorMin = Vector2.zero;
            pictureBox.anchorMax = Vector2.one;
            pictureBox.offsetMin = new Vector2(Inset, Inset + BandHeight);
            pictureBox.offsetMax = new Vector2(-Inset, -Inset);
            pictureBox.gameObject.AddComponent<RectMask2D>();
            var pictureRect = RaceHudBuilder.MakeRect("Picture", pictureBox);
            var picture = pictureRect.gameObject.AddComponent<Image>();
            picture.color = new Color(0.08f, 0.08f, 0.08f, 1f);   // shows until a track has a thumbnail
            picture.raycastTarget = false;
            var fit = pictureRect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;   // fills the box and crops the overflow, never stretches
            fit.aspectRatio = 1.75f;

            var bandRect = RaceHudBuilder.MakeRect("Band", bannerRect);
            bandRect.anchorMin = new Vector2(0f, 0f);
            bandRect.anchorMax = new Vector2(1f, 0f);
            bandRect.pivot = new Vector2(0.5f, 0f);
            bandRect.anchoredPosition = new Vector2(0f, Inset);
            bandRect.sizeDelta = new Vector2(-2f * Inset, BandHeight);
            var band = bandRect.gameObject.AddComponent<Image>();
            band.sprite = plain;
            band.type = Image.Type.Sliced;
            band.color = skin.textColor;
            band.raycastTarget = false;

            var title = RaceHudBuilder.MakeText("Name", bandRect, "Track", 72, TextAlignmentOptions.Left, Color.white);
            title.fontStyle = FontStyles.Bold;
            if (skin.font != null) title.font = skin.font;
            title.raycastTarget = false;
            RaceHudBuilder.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(28f, 0f);
            title.rectTransform.offsetMax = new Vector2(-28f, 0f);

            bannerRect.gameObject.SetActive(false);

            var cardsObject = new SerializedObject(cards);
            cardsObject.FindProperty("listContent").objectReferenceValue = content;
            cardsObject.FindProperty("bannerTemplate").objectReferenceValue = button;
            cardsObject.FindProperty("chooseButton").objectReferenceValue = chooseButton;
            cardsObject.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            EditorSceneManager.SaveScene(menu.gameObject.scene);
            Selection.activeGameObject = scrollRect.gameObject;
            Debug.Log("[TrackBanners] The track screen is now a list of banners and the scene is saved. The banners appear in Play mode.");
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
