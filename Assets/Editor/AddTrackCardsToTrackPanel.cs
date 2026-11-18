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
    /// Sign Racers > Add Track Cards To Track Panel. Open the MainMenu scene first.
    /// Replaces the plain list of track buttons on the Solo track screen with the same swipeable cards the host sees in the lobby
    /// (UI skin, frame, arrows). The old button list is only switched off, not deleted. Put this file in a folder named Editor.
    /// </summary>
    public static class AddTrackCardsToTrackPanel
    {
        private const int MaxCards = 6;

        [MenuItem("Sign Racers/Add Track Cards To Track Panel")]
        public static void Build()
        {
            var menu = Object.FindFirstObjectByType<MenuController>();
            if (menu == null)
            {
                EditorUtility.DisplayDialog("Open the menu scene", "Open the MainMenu scene first (the one with the MenuController), then run this again.", "OK");
                return;
            }

            var so = new SerializedObject(menu);
            var cardsProperty = so.FindProperty("trackCards");
            var panel = so.FindProperty("trackPanel")?.objectReferenceValue as GameObject;
            if (cardsProperty == null)
            {
                EditorUtility.DisplayDialog("Update MenuController first", "MenuController has no Track Cards slot yet. Paste the new MenuController.cs and SoloTrackCards.cs, wait for Unity to compile, then run this again.", "OK");
                return;
            }
            if (panel == null)
            {
                EditorUtility.DisplayDialog("No track screen yet", "Run Sign Racers > Add Track Panel To Menu first, then run this again.", "OK");
                return;
            }
            if (cardsProperty.objectReferenceValue != null)
            {
                EditorUtility.DisplayDialog("Already built", "The track screen already has cards. Delete the 'TrackCards' object and clear the slot first if you want to build it again.", "OK");
                return;
            }

            UiSkin skin = VotingBuilder.EnsureSkin();
            Sprite plain = RaceHudBuilder.GetPanelSprite();

            var list = panel.transform.Find("TrackList");
            if (list != null) list.gameObject.SetActive(false);   // the old buttons stay, switched off

            var root = RaceHudBuilder.MakeRect("TrackCards", panel.transform);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Add Track Cards");
            RaceHudBuilder.Stretch(root);
            var cards = root.gameObject.AddComponent<SoloTrackCards>();

            // Swipe area, in the middle of the screen
            const float pagerHeight = 470f, centerY = 80f;
            var viewport = RaceHudBuilder.MakeRect("TrackPager", root);
            viewport.anchorMin = new Vector2(0f, 0.5f);
            viewport.anchorMax = new Vector2(1f, 0.5f);
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.anchoredPosition = new Vector2(0f, centerY);
            viewport.sizeDelta = new Vector2(0f, pagerHeight);
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher = viewport.gameObject.AddComponent<Image>();   // transparent: lets a swipe start anywhere
            catcher.color = new Color(0, 0, 0, 0);
            var pager = viewport.gameObject.AddComponent<SwipePager>();

            var pages = new RectTransform[MaxCards];
            var names = new TMP_Text[MaxCards];
            var previews = new Image[MaxCards];
            var buttons = new Button[MaxCards];
            for (int i = 0; i < MaxCards; i++)
            {
                var page = RaceHudBuilder.MakeRect("TrackCard" + (i + 1), viewport);
                RaceHudBuilder.Stretch(page);
                pages[i] = page;

                var frame = RaceHudBuilder.MakeRect("Frame", page);
                frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
                frame.pivot = new Vector2(0.5f, 0.5f);
                frame.sizeDelta = new Vector2(560, 430);
                var frameImage = frame.gameObject.AddComponent<Image>();
                frameImage.sprite = VotingBuilder.Pick(skin.frame, plain);
                frameImage.type = Image.Type.Sliced;
                frameImage.color = skin.frame != null ? Color.white : new Color(1f, 1f, 1f, 0.15f);
                var cardButton = frame.gameObject.AddComponent<Button>();
                cardButton.targetGraphic = frameImage;
                buttons[i] = cardButton;

                var preview = RaceHudBuilder.MakeRect("Preview", frame);
                RaceHudBuilder.PinTop(preview, -24, 480, 275);
                var previewImage = preview.gameObject.AddComponent<Image>();
                previewImage.color = new Color(0.08f, 0.08f, 0.08f, 1f);
                previewImage.raycastTarget = false;
                previews[i] = previewImage;

                var label = RaceHudBuilder.MakeText("Name", frame, "Track", 60, TextAlignmentOptions.Center, skin.textColor);
                label.fontStyle = FontStyles.Bold;
                if (skin.font != null) label.font = skin.font;
                label.rectTransform.anchorMin = new Vector2(0f, 0f);
                label.rectTransform.anchorMax = new Vector2(1f, 0f);
                label.rectTransform.pivot = new Vector2(0.5f, 0f);
                label.rectTransform.anchoredPosition = new Vector2(0, 14);
                label.rectTransform.sizeDelta = new Vector2(-40, 84);
                names[i] = label;
            }
            var pagerObject = new SerializedObject(pager);
            pagerObject.FindProperty("pages").arraySize = MaxCards;
            for (int i = 0; i < MaxCards; i++) pagerObject.FindProperty("pages").GetArrayElementAtIndex(i).objectReferenceValue = pages[i];
            pagerObject.ApplyModifiedPropertiesWithoutUndo();

            // Arrows beside the cards
            var previous = Arrow("PrevTrackButton", root, skin, plain, "<", skin.arrowLeft, -400f, centerY);
            var next = Arrow("NextTrackButton", root, skin, plain, ">", skin.arrowRight, 400f, centerY);

            // CHOOSE, above the Back button
            var choose = RaceHudBuilder.MakeRoundedButton("ChooseButton", root, VotingBuilder.Pick(skin.buttonGo, plain),
                skin.Tint(skin.buttonGo, skin.goColor), "CHOOSE", new Vector2(0f, 240f));
            var chooseLabel = choose.GetComponentInChildren<TMP_Text>();
            if (chooseLabel != null && skin.font != null) chooseLabel.font = skin.font;

            var cardsObject = new SerializedObject(cards);
            cardsObject.FindProperty("pager").objectReferenceValue = pager;
            SetArray(cardsObject.FindProperty("cardNames"), names);
            SetArray(cardsObject.FindProperty("cardPreviews"), previews);
            SetArray(cardsObject.FindProperty("cardButtons"), buttons);
            cardsObject.FindProperty("previousButton").objectReferenceValue = previous;
            cardsObject.FindProperty("nextButton").objectReferenceValue = next;
            cardsObject.FindProperty("chooseButton").objectReferenceValue = choose.GetComponent<Button>();
            cardsObject.ApplyModifiedPropertiesWithoutUndo();

            so.Update();
            cardsProperty.objectReferenceValue = cards;
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            EditorSceneManager.SaveScene(menu.gameObject.scene);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("[TrackCards] Added swipeable track cards to the Solo track screen and saved the scene.");
        }

        private static Button Arrow(string name, RectTransform parent, UiSkin skin, Sprite plain, string text, Sprite icon, float x, float y)
        {
            var rect = RaceHudBuilder.MakeRect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(120, 120);
            var image = rect.gameObject.AddComponent<Image>();
            var sprite = VotingBuilder.Pick(skin.buttonMain, plain);
            image.sprite = sprite; image.type = Image.Type.Sliced; image.color = skin.Tint(skin.buttonMain, skin.mainColor);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var label = RaceHudBuilder.MakeText("Label", rect, text, 64, TextAlignmentOptions.Center, Color.white);
            RaceHudBuilder.Stretch(label.rectTransform);
            label.fontStyle = FontStyles.Bold;
            VotingBuilder.AddArrowIcon(button, icon);
            return button;
        }

        private static void SetArray<T>(SerializedProperty property, T[] items) where T : Object
        {
            property.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
#endif
