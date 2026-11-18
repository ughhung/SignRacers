using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// The REVIEW screen prefab (Assets/Prefabs/UI/ReviewScreen.prefab). Sign Racers > Build Review Screen Prefab.
    /// Layout: arrows with the 5 word chips on top, then the word, the video box, LEARN and REVIEW under it, READY at the bottom.
    /// </summary>
    public static partial class VotingBuilder
    {
        private const string ReviewPath = "Assets/Prefabs/UI/ReviewScreen.prefab";

        [MenuItem("Sign Racers/Build Review Screen Prefab")]
        public static void BuildReview()
        {
            if (!Begin()) return;
            Sprite panel = RaceHudBuilder.GetPanelSprite();
            var root = NewScreen("ReviewScreen", out var group, out var safe);

            // ---------- review panel ----------
            var review = safe;

            var reviewTitle = RaceHudBuilder.MakeText("Title", review, "YOUR 5 SIGNS", 70, TextAlignmentOptions.Center, Color.white);
            reviewTitle.fontStyle = FontStyles.Bold;
            RaceHudBuilder.PinTop(reviewTitle.rectTransform, -40, 1000, 110);
            var reviewInfo = RaceHudBuilder.MakeText("InfoText", review, "1:00      swipe to practice, then tap READY", 44, TextAlignmentOptions.Center, Color.white);
            RaceHudBuilder.PinTop(reviewInfo.rectTransform, -150, 1000, 70);

            // Card layout: one wide (16:9) box for both the demo video and the camera.
            Vector2 mediaSize = new Vector2(900f, 506f);
            const float pad = 28f; // frame border around the media
            float frameW = mediaSize.x + pad * 2f, frameH = mediaSize.y + pad * 2f;
            float chipsY = 240f, chipsH = 100f;            // the arrows and the 5 word chips sit on top, above the cards
            float frameTopY = 190f;
            float statusTopY = frameTopY + frameH + 10f;
            float buttonsTopY = frameTopY + frameH + 120f; // LEARN | REVIEW under the video
            float pagerH = buttonsTopY + 140f + 20f;
            float pagerTopY = chipsY + chipsH + 20f;

            // Swipeable cards: a clipped viewport with five pages stacked side by side.
            var cardViewport = RaceHudBuilder.MakeRect("CardPager", review);
            RaceHudBuilder.PinTop(cardViewport, -pagerTopY, 1080, pagerH);
            cardViewport.gameObject.AddComponent<RectMask2D>();
            var cardCatcher = cardViewport.gameObject.AddComponent<Image>(); // transparent: lets a swipe start anywhere
            cardCatcher.color = new Color(0, 0, 0, 0);
            var pager = cardViewport.gameObject.AddComponent<SwipePager>();

            var pageRects = new RectTransform[5];
            var cards = new PracticeCard[5];
            for (int i = 0; i < 5; i++)
            {
                var page = RaceHudBuilder.MakeRect("Card" + (i + 1), cardViewport);
                RaceHudBuilder.Stretch(page);
                pageRects[i] = page;

                var word = RaceHudBuilder.MakeText("Word", page, "Word", 96, TextAlignmentOptions.Center, Color.white);
                word.fontStyle = FontStyles.Bold;
                RaceHudBuilder.PinTop(word.rectTransform, -25, 1000, 150);

                // Frame (turns green / red after a review) with the media area inside it.
                var frameRect = RaceHudBuilder.MakeRect("Frame", page);
                RaceHudBuilder.PinTop(frameRect, -frameTopY, frameW, frameH);
                var frameImage = frameRect.gameObject.AddComponent<Image>();
                frameImage.sprite = Pick(skin.frame, panel); frameImage.type = Image.Type.Sliced;
                frameImage.color = skin.frame != null ? Color.white : new Color(1f, 1f, 1f, 0.15f);
                frameImage.raycastTarget = false;

                var media = RaceHudBuilder.MakeRect("Media", frameRect);
                media.anchorMin = media.anchorMax = new Vector2(0.5f, 0.5f);
                media.pivot = new Vector2(0.5f, 0.5f);
                media.anchoredPosition = Vector2.zero;
                media.sizeDelta = mediaSize;
                media.gameObject.AddComponent<RectMask2D>(); // anything bigger than the box is clipped, never spills over the frame
                var mediaBg = media.gameObject.AddComponent<Image>();
                mediaBg.color = new Color(0.08f, 0.08f, 0.08f, 1f);
                mediaBg.raycastTarget = false;

                var hint = RaceHudBuilder.MakeText("Hint", media, "Tap LEARN to see the sign\nor REVIEW to try it", 32, TextAlignmentOptions.Center, Dim);
                RaceHudBuilder.Stretch(hint.rectTransform);
                hint.raycastTarget = false;

                var camRect = RaceHudBuilder.MakeRect("Camera", media);
                RaceHudBuilder.Stretch(camRect);
                var cam = camRect.gameObject.AddComponent<RawImage>();
                cam.raycastTarget = false;
                camRect.gameObject.SetActive(false);

                var status = RaceHudBuilder.MakeText("Status", page, "", 50, TextAlignmentOptions.Center, Color.white);
                status.fontStyle = FontStyles.Bold;
                status.raycastTarget = false;
                RaceHudBuilder.PinTop(status.rectTransform, -statusTopY, 1000, 100);

                var learnBtn = LobbyBuilder.MakeButton("LearnButton", page, Pick(skin.buttonMain, panel), skin.Tint(skin.buttonMain, Blue), "LEARN", 52, new Vector2(440, 140));
                var lrect = (RectTransform)learnBtn.transform;
                lrect.anchorMin = lrect.anchorMax = new Vector2(0.5f, 1f);
                lrect.pivot = new Vector2(0.5f, 1f);
                lrect.anchoredPosition = new Vector2(-235, -buttonsTopY);

                var reviewBtn = LobbyBuilder.MakeButton("ReviewButton", page, Pick(skin.buttonMain, panel), skin.Tint(skin.buttonMain, Blue), "REVIEW", 52, new Vector2(440, 140));
                var rrect = (RectTransform)reviewBtn.transform;
                rrect.anchorMin = rrect.anchorMax = new Vector2(0.5f, 1f);
                rrect.pivot = new Vector2(0.5f, 1f);
                rrect.anchoredPosition = new Vector2(235, -buttonsTopY);

                var card = page.gameObject.AddComponent<PracticeCard>();
                var cso = new SerializedObject(card);
                cso.FindProperty("wordText").objectReferenceValue = word;
                cso.FindProperty("mediaSlot").objectReferenceValue = media;
                cso.FindProperty("hintText").objectReferenceValue = hint;
                cso.FindProperty("cameraImage").objectReferenceValue = cam;
                cso.FindProperty("frame").objectReferenceValue = frameImage;
                cso.FindProperty("statusText").objectReferenceValue = status;
                cso.FindProperty("learnButton").objectReferenceValue = learnBtn;
                cso.FindProperty("reviewButton").objectReferenceValue = reviewBtn;
                cso.ApplyModifiedPropertiesWithoutUndo();
                cards[i] = card;
            }
            var pso = new SerializedObject(pager);
            for (int i = 0; i < 5; i++) pso.FindProperty("pages").arraySize = 5;
            for (int i = 0; i < 5; i++) pso.FindProperty("pages").GetArrayElementAtIndex(i).objectReferenceValue = pageRects[i];
            pso.ApplyModifiedPropertiesWithoutUndo();

            // The 5 word chips between the arrows: tap one to jump to that word. They share the width equally.
            var chipView = RaceHudBuilder.MakeRect("Chips", review);
            RaceHudBuilder.PinTop(chipView, -chipsY, 800, chipsH);
            var rowLayout = chipView.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 12;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = true;

            var chips = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                var chip = RaceHudBuilder.MakeRect("Chip" + (i + 1), chipView);
                var chipImage = chip.gameObject.AddComponent<Image>();
                chipImage.sprite = Pick(skin.row, panel); chipImage.type = Image.Type.Sliced;
                chipImage.color = skin.RowColor;
                chips[i] = chip.gameObject.AddComponent<Button>();
                chips[i].targetGraphic = chipImage;
                var chipLabel = RaceHudBuilder.MakeText("Label", chip, "Word", 40, TextAlignmentOptions.Center, Color.white);
                RaceHudBuilder.Stretch(chipLabel.rectTransform);
                chipLabel.rectTransform.offsetMin = new Vector2(8, 0); chipLabel.rectTransform.offsetMax = new Vector2(-8, 0);
                chipLabel.enableAutoSizing = true; chipLabel.fontSizeMax = 40; chipLabel.fontSizeMin = 18; // long words shrink to fit
                chipLabel.textWrappingMode = TextWrappingModes.NoWrap;
                chipLabel.overflowMode = TextOverflowModes.Truncate;
            }
            var chipRow = chipView.gameObject.AddComponent<ChipRow>();
            var chipObject = new SerializedObject(chipRow);
            var chipProperty = chipObject.FindProperty("chips");
            chipProperty.arraySize = chips.Length;
            for (int i = 0; i < chips.Length; i++) chipProperty.GetArrayElementAtIndex(i).objectReferenceValue = chips[i];
            chipObject.ApplyModifiedPropertiesWithoutUndo();

            // Arrow buttons either side of the chips: tap instead of swiping.
            var prevButton = LobbyBuilder.MakeButton("PrevButton", review, Pick(skin.buttonSecondary, panel), skin.Tint(skin.buttonSecondary, Slate), "<", 64, new Vector2(120, 100));
            AddArrowIcon(prevButton, skin.arrowLeft);
            var prect = (RectTransform)prevButton.transform;
            prect.anchorMin = prect.anchorMax = new Vector2(0.5f, 1f);
            prect.pivot = new Vector2(0.5f, 1f);
            prect.anchoredPosition = new Vector2(-480, -chipsY);
            var nextButton = LobbyBuilder.MakeButton("NextButton", review, Pick(skin.buttonSecondary, panel), skin.Tint(skin.buttonSecondary, Slate), ">", 64, new Vector2(120, 100));
            AddArrowIcon(nextButton, skin.arrowRight);
            var nrect = (RectTransform)nextButton.transform;
            nrect.anchorMin = nrect.anchorMax = new Vector2(0.5f, 1f);
            nrect.pivot = new Vector2(0.5f, 1f);
            nrect.anchoredPosition = new Vector2(480, -chipsY);

            var reviewStatus = RaceHudBuilder.MakeText("StatusText", review, "", 36, TextAlignmentOptions.Center, Dim);
            BottomText(reviewStatus, 195);
            var readyButton = MakeBottomButton("ReadyButton", review, Pick(skin.buttonGo, panel), skin.Tint(skin.buttonGo, Green), "READY");

            // ---------- wire it up ----------
            var view = root.AddComponent<ReviewView>();
            var so = new SerializedObject(view);
            so.FindProperty("group").objectReferenceValue = group;
            so.FindProperty("content").objectReferenceValue = safe.gameObject;
            so.FindProperty("infoText").objectReferenceValue = reviewInfo;
            so.FindProperty("pager").objectReferenceValue = pager;
            so.FindProperty("prevButton").objectReferenceValue = prevButton;
            so.FindProperty("nextButton").objectReferenceValue = nextButton;
            for (int i = 0; i < 5; i++) so.FindProperty("cards").GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            so.FindProperty("chips").objectReferenceValue = chipRow;
            so.FindProperty("statusText").objectReferenceValue = reviewStatus;
            so.FindProperty("readyButton").objectReferenceValue = readyButton;
            so.FindProperty("readyLabel").objectReferenceValue = readyButton.GetComponentInChildren<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();

            Finish(root, ReviewPath, typeof(ReviewView), "review");
        }
    }
}
