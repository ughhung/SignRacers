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
    /// Sign Racers > Add Mode Cards To Menu. Open the MainMenu scene first.
    /// Adds the Solo "How do you want to play?" screen (ModePanel) with three swipeable cards: Sign to Race, Tap to Race, Hybrid.
    /// It copies the Track panel's title, Back button and card look, then connects everything to MenuController.
    /// Run Add Track Cards To Track Panel first. Put this file in a folder named Editor.
    /// </summary>
    public static class AddModeCardsToMenu
    {
        private static readonly string[] Names = { "SIGN TO RACE", "TAP TO RACE", "HYBRID" };
        private static readonly string[] Blurbs =
        {
            "A word shows up.\nSign it to the camera.",
            "A video of a sign plays.\nTap the word it means.",
            "Switches between signing and tapping as you race.",
        };

        [MenuItem("Sign Racers/Add Mode Cards To Menu")]
        public static void Build()
        {
            var menu = Object.FindFirstObjectByType<MenuController>();
            if (menu == null)
            {
                EditorUtility.DisplayDialog("Open the menu scene", "Open the MainMenu scene first (the one with the MenuController), then run this again.", "OK");
                return;
            }

            var so = new SerializedObject(menu);
            var modePanelProp = so.FindProperty("modePanel");
            if (modePanelProp == null)
            {
                EditorUtility.DisplayDialog("Update MenuController first", "MenuController has no Mode Panel slot yet. Paste the new MenuController.cs and PromptModeCards.cs, wait for Unity to compile, then run this again.", "OK");
                return;
            }
            var trackPanel = so.FindProperty("trackPanel")?.objectReferenceValue as GameObject;
            if (trackPanel == null)
            {
                EditorUtility.DisplayDialog("No track screen yet", "Run Add Track Panel To Menu and Add Track Cards To Track Panel first, then run this again.", "OK");
                return;
            }
            if (modePanelProp.objectReferenceValue != null)
            {
                EditorUtility.DisplayDialog("Already built", "The menu already has a Mode Panel. Delete it (and clear the slot) first if you want to build it again.", "OK");
                return;
            }

            UiSkin skin = VotingBuilder.EnsureSkin();
            Sprite plain = RaceHudBuilder.GetPanelSprite();

            // The panel: a copy of the track panel's title and Back button, but none of its cards.
            var panel = RaceHudBuilder.MakeRect("ModePanel", trackPanel.transform.parent);
            Undo.RegisterCreatedObjectUndo(panel.gameObject, "Add Mode Panel");
            RaceHudBuilder.Stretch(panel);

            var title = trackPanel.transform.Find("Title");
            if (title != null)
            {
                var copy = Object.Instantiate(title.gameObject, panel);
                copy.name = "Title";
                copy.GetComponent<TMP_Text>().text = "How do you want to play?";
            }
            var backSource = trackPanel.transform.Find("BackButton");
            Button back = null;
            if (backSource != null)
            {
                var copy = Object.Instantiate(backSource.gameObject, panel);
                copy.name = "BackButton";
                back = copy.GetComponent<Button>();
                back.onClick.RemoveAllListeners();
            }

            var cards = panel.gameObject.AddComponent<PromptModeCards>();

            const float pagerHeight = 470f, centerY = 80f;
            var viewport = RaceHudBuilder.MakeRect("ModePager", panel);
            viewport.anchorMin = new Vector2(0f, 0.5f);
            viewport.anchorMax = new Vector2(1f, 0.5f);
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.anchoredPosition = new Vector2(0f, centerY);
            viewport.sizeDelta = new Vector2(0f, pagerHeight);
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher = viewport.gameObject.AddComponent<Image>();   // transparent: lets a swipe start anywhere
            catcher.color = new Color(0, 0, 0, 0);
            var pager = viewport.gameObject.AddComponent<SwipePager>();

            var pages = new RectTransform[3];
            var buttons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                var page = RaceHudBuilder.MakeRect("ModeCard" + (i + 1), viewport);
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

                var name = RaceHudBuilder.MakeText("Name", frame, Names[i], 56, TextAlignmentOptions.Center, skin.textColor);
                name.fontStyle = FontStyles.Bold;
                if (skin.font != null) name.font = skin.font;
                name.enableAutoSizing = true; name.fontSizeMin = 30; name.fontSizeMax = 56;
                name.rectTransform.anchorMin = new Vector2(0f, 1f);
                name.rectTransform.anchorMax = new Vector2(1f, 1f);
                name.rectTransform.pivot = new Vector2(0.5f, 1f);
                name.rectTransform.anchoredPosition = new Vector2(0, -40);
                name.rectTransform.sizeDelta = new Vector2(-40, 100);

                var blurb = RaceHudBuilder.MakeText("Blurb", frame, Blurbs[i], 38, TextAlignmentOptions.Center, skin.textColor);
                if (skin.font != null) blurb.font = skin.font;
                blurb.rectTransform.anchorMin = new Vector2(0f, 0f);
                blurb.rectTransform.anchorMax = new Vector2(1f, 1f);
                blurb.rectTransform.offsetMin = new Vector2(40, 40);
                blurb.rectTransform.offsetMax = new Vector2(-40, -150);
            }
            var pagerObject = new SerializedObject(pager);
            pagerObject.FindProperty("pages").arraySize = 3;
            for (int i = 0; i < 3; i++) pagerObject.FindProperty("pages").GetArrayElementAtIndex(i).objectReferenceValue = pages[i];
            pagerObject.ApplyModifiedPropertiesWithoutUndo();

            var previous = Arrow("PrevModeButton", panel, skin, plain, "<", skin.arrowLeft, -400f, centerY);
            var next = Arrow("NextModeButton", panel, skin, plain, ">", skin.arrowRight, 400f, centerY);

            var choose = RaceHudBuilder.MakeRoundedButton("ChooseButton", panel, VotingBuilder.Pick(skin.buttonGo, plain),
                skin.Tint(skin.buttonGo, skin.goColor), "CHOOSE", new Vector2(0f, 240f));
            var chooseLabel = choose.GetComponentInChildren<TMP_Text>();
            if (chooseLabel != null && skin.font != null) chooseLabel.font = skin.font;

            var cardsObject = new SerializedObject(cards);
            cardsObject.FindProperty("pager").objectReferenceValue = pager;
            var list = cardsObject.FindProperty("cardButtons");
            list.arraySize = 3;
            for (int i = 0; i < 3; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
            cardsObject.FindProperty("previousButton").objectReferenceValue = previous;
            cardsObject.FindProperty("nextButton").objectReferenceValue = next;
            cardsObject.FindProperty("chooseButton").objectReferenceValue = choose.GetComponent<Button>();
            cardsObject.ApplyModifiedPropertiesWithoutUndo();

            so.Update();
            modePanelProp.objectReferenceValue = panel.gameObject;
            so.FindProperty("modeCards").objectReferenceValue = cards;
            so.FindProperty("modeBackButton").objectReferenceValue = back;
            so.ApplyModifiedProperties();

            panel.gameObject.SetActive(false);   // hidden like the other panels (the menu turns the right one on)
            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            EditorSceneManager.SaveScene(menu.gameObject.scene);
            Selection.activeGameObject = panel.gameObject;
            Debug.Log("[ModeCards] Added the mode screen to the Solo flow and saved the scene. Tick ModePanel in the Inspector to edit it.");
        }

        private static Button Arrow(string name, RectTransform parent, UiSkin skin, Sprite plain, string text, Sprite icon, float x, float y)
        {
            var rect = RaceHudBuilder.MakeRect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(120, 120);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = VotingBuilder.Pick(skin.buttonMain, plain); image.type = Image.Type.Sliced;
            image.color = skin.Tint(skin.buttonMain, skin.mainColor);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var label = RaceHudBuilder.MakeText("Label", rect, text, 64, TextAlignmentOptions.Center, Color.white);
            RaceHudBuilder.Stretch(label.rectTransform);
            label.fontStyle = FontStyles.Bold;
            VotingBuilder.AddArrowIcon(button, icon);
            return button;
        }
    }
}
#endif
