using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// One click: builds the online lobby screen as a prefab (Assets/Prefabs/UI/LobbyCanvas.prefab) and puts a copy
    /// in the open scene if there isn't one. Open the Game scene first. Sign Racers > Build Lobby Prefab.
    /// Layout: LOBBY title, a room card (the code, then the four player slots), the maps as a list of rows, START and LEAVE.
    /// Everything is laid out by layout groups, so you can resize a part in the prefab and the rest follows.
    /// Uses the same UiSkin as the voting screen (Kenney sprites, gold background, fonts).
    /// NOTE: running it again REPLACES the prefab, so hand edits to the prefab would be lost.
    /// </summary>
    public static class LobbyBuilder
    {
        private const string PrefabPath = "Assets/Prefabs/UI/LobbyCanvas.prefab";
        private const float SideMargin = 60f, Gap = 24f;
        private const float RowHeight = 200f, PictureWidth = 270f, Inset = 14f;   // one map row

        [MenuItem("Sign Racers/Build Lobby Prefab")]
        public static void Build()
        {
            if (EditorSceneManager.GetActiveScene().name != "Game"
                && !EditorUtility.DisplayDialog("Open the Game scene first",
                    "The open scene is '" + EditorSceneManager.GetActiveScene().name + "', not 'Game'. The screen would be put in that scene, " +
                    "and it would disappear whenever the track scene is swapped. Cancel, open the Game scene, and run this again.",
                    "Build anyway", "Cancel"))
                return;

            RaceHudBuilder.EnsureFolder("Assets/Prefabs/UI");
            UiSkin skin = VotingBuilder.EnsureSkin();
            Sprite plain = RaceHudBuilder.GetPanelSprite();   // plain fallback for any empty skin slot
            Color grey = new Color(0.56f, 0.54f, 0.66f);

            var root = new GameObject("LobbyCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                                      typeof(GraphicRaycaster), typeof(CanvasGroup));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;   // in front of the race HUD and the results screen
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var group = root.GetComponent<CanvasGroup>();

            var background = RaceHudBuilder.MakeRect("Background", root.transform);
            RaceHudBuilder.Stretch(background);
            var bg = background.gameObject.AddComponent<Image>();
            bg.sprite = skin.background;
            bg.color = skin.background != null && !skin.tintSprites ? Color.white : skin.backgroundColor;

            var safe = RaceHudBuilder.MakeRect("SafeArea", root.transform);
            RaceHudBuilder.Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            // Everything below is stacked top to bottom by this layout group.
            var panel = RaceHudBuilder.MakeRect("Panel", safe);
            RaceHudBuilder.Stretch(panel);
            var stack = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.padding = new RectOffset((int)SideMargin, (int)SideMargin, 40, 50);
            Stack(stack, Gap, TextAnchor.UpperCenter);

            var title = Label("Title", panel, "LOBBY", 96, TextAlignmentOptions.Center, skin.textColor, 120f);
            title.fontStyle = FontStyles.Bold;

            // ---------- room card: the code, then the four player slots ----------
            var card = RaceHudBuilder.MakeRect("RoomCard", panel);
            var cardImage = card.gameObject.AddComponent<Image>();
            cardImage.sprite = VotingBuilder.Pick(skin.card, plain); cardImage.type = Image.Type.Sliced; cardImage.color = Color.white;
            cardImage.raycastTarget = false;
            var cardStack = card.gameObject.AddComponent<VerticalLayoutGroup>();
            cardStack.padding = new RectOffset(28, 28, 24, 24);
            Stack(cardStack, 10f, TextAnchor.UpperCenter);

            // The code row is the copy button: tap anywhere on it to copy the code.
            var codeRow = RaceHudBuilder.MakeRect("CodeRow", card);
            Size(codeRow, height: 170f);
            var codeRowImage = codeRow.gameObject.AddComponent<Image>();
            codeRowImage.color = new Color(1f, 1f, 1f, 0f);   // see-through, but it still catches the tap
            var copy = codeRow.gameObject.AddComponent<Button>();
            copy.targetGraphic = codeRowImage;
            copy.transition = Selectable.Transition.None;
            var codeRowLayout = codeRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            Stack(codeRowLayout, 20f, TextAnchor.MiddleLeft);

            var codeBlock = RaceHudBuilder.MakeRect("CodeBlock", codeRow);
            Size(codeBlock, flexibleWidth: 1f);
            var codeBlockStack = codeBlock.gameObject.AddComponent<VerticalLayoutGroup>();
            Stack(codeBlockStack, 0f, TextAnchor.MiddleLeft);
            var codeLabel = Label("CodeLabel", codeBlock, "ROOM CODE  -  TAP TO COPY", 30, TextAlignmentOptions.Left, grey, 40f);
            var code = Label("CodeText", codeBlock, "ABCDE", 120, TextAlignmentOptions.Left, skin.textColor, 120f);
            code.fontStyle = FontStyles.Bold;
            code.enableAutoSizing = true; code.fontSizeMin = 50; code.fontSizeMax = 120;   // "COPIED!" is longer than a code

            // Host only: PRIVATE (code only) / PUBLIC (Quick Play players can find the room too).
            var visibility = LobbyBuilder.MakeButton("VisibilityButton", codeRow, VotingBuilder.Pick(skin.buttonSecondary, plain),
                skin.Tint(skin.buttonSecondary, skin.secondaryColor), "PRIVATE", 40, new Vector2(300f, 90f));
            Size((RectTransform)visibility.transform, width: 300f, height: 90f);

            var divider = RaceHudBuilder.MakeRect("Divider", card);
            Size(divider, height: 4f);
            divider.gameObject.AddComponent<Image>().color = new Color(0.93f, 0.93f, 0.96f, 1f);

            var playerRows = new Image[4];
            var avatars = new Image[4];
            var initials = new TMP_Text[4];
            var names = new TMP_Text[4];
            var hostTags = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                var row = RaceHudBuilder.MakeRect("PlayerRow" + (i + 1), card);
                Size(row, height: 96f);
                playerRows[i] = row.gameObject.AddComponent<Image>();
                playerRows[i].sprite = VotingBuilder.Pick(skin.row, plain); playerRows[i].type = Image.Type.Sliced;
                playerRows[i].color = Color.white; playerRows[i].raycastTarget = false;
                var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                rowLayout.padding = new RectOffset(14, 20, 8, 8);
                Stack(rowLayout, 20f, TextAnchor.MiddleLeft);

                var avatar = RaceHudBuilder.MakeRect("Avatar", row);
                Size(avatar, width: 72f, height: 72f);
                avatars[i] = avatar.gameObject.AddComponent<Image>();
                avatars[i].sprite = plain; avatars[i].type = Image.Type.Sliced; avatars[i].raycastTarget = false;
                initials[i] = RaceHudBuilder.MakeText("Initial", avatar, "", 40, TextAlignmentOptions.Center, Color.white);
                initials[i].fontStyle = FontStyles.Bold;
                initials[i].raycastTarget = false;
                RaceHudBuilder.Stretch(initials[i].rectTransform);

                names[i] = RaceHudBuilder.MakeText("Name", row, "Player " + (i + 1), 46, TextAlignmentOptions.Left, skin.textColor);
                names[i].raycastTarget = false;
                Size(names[i].rectTransform, flexibleWidth: 1f);

                var tag = RaceHudBuilder.MakeRect("HostTag", row);
                Size(tag, width: 130f, height: 48f);
                var tagImage = tag.gameObject.AddComponent<Image>();
                tagImage.sprite = plain; tagImage.type = Image.Type.Sliced; tagImage.color = skin.mainColor; tagImage.raycastTarget = false;
                var tagText = RaceHudBuilder.MakeText("Label", tag, "HOST", 28, TextAlignmentOptions.Center, Color.white);
                tagText.fontStyle = FontStyles.Bold;
                tagText.raycastTarget = false;
                RaceHudBuilder.Stretch(tagText.rectTransform);
                hostTags[i] = tag.gameObject;
            }

            // ---------- maps: a scrolling list of rows, like the Solo map screen ----------
            var mapLabel = Label("MapLabel", panel, "MAP", 36, TextAlignmentOptions.Left, skin.textColor, 50f);

            var scrollRect = RaceHudBuilder.MakeRect("MapScroll", panel);
            Size(scrollRect, height: RowHeight, flexibleHeight: 1f);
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
            var contentStack = content.gameObject.AddComponent<VerticalLayoutGroup>();
            Stack(contentStack, 20f, TextAnchor.UpperCenter);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = scrollRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;

            // The row template (copied once per track by LobbyView): frame, picture, name, small line, chosen dot.
            var rowRect = RaceHudBuilder.MakeRect("RowTemplate", content);
            Size(rowRect, height: RowHeight);
            var frame = rowRect.gameObject.AddComponent<Image>();
            frame.sprite = VotingBuilder.Pick(skin.row, plain); frame.type = Image.Type.Sliced; frame.color = skin.RowColor;
            var rowButton = rowRect.gameObject.AddComponent<Button>();
            rowButton.targetGraphic = frame;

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
            fit.aspectRatio = 1.5f;

            float textLeft = Inset + PictureWidth + 28f;
            var rowName = RaceHudBuilder.MakeText("Name", rowRect, "Track", 56, TextAlignmentOptions.BottomLeft, skin.textColor);
            rowName.fontStyle = FontStyles.Bold;
            rowName.raycastTarget = false;
            Fill(rowName.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), textLeft, -110f);
            var rowSub = RaceHudBuilder.MakeText("Sub", rowRect, "Track 1 of 2", 34, TextAlignmentOptions.TopLeft, skin.textColor);
            rowSub.raycastTarget = false;
            Fill(rowSub.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), textLeft, -110f);

            var check = RaceHudBuilder.MakeRect("Check", rowRect);
            check.anchorMin = check.anchorMax = new Vector2(1f, 0.5f);
            check.pivot = new Vector2(1f, 0.5f);
            check.anchoredPosition = new Vector2(-36f, 0f);
            check.sizeDelta = new Vector2(44f, 44f);
            var checkImage = check.gameObject.AddComponent<Image>();
            checkImage.sprite = plain; checkImage.type = Image.Type.Sliced; checkImage.color = Color.white; checkImage.raycastTarget = false;
            rowRect.gameObject.SetActive(false);

            // ---------- bottom ----------
            var status = Label("StatusText", panel, "", 40, TextAlignmentOptions.Center, skin.textColor, 60f);

            var start = LobbyBuilder.MakeButton("StartButton", panel, VotingBuilder.Pick(skin.buttonGo, plain),
                skin.Tint(skin.buttonGo, skin.goColor), "START", 64, new Vector2(700f, 150f));
            Size((RectTransform)start.transform, height: 150f);
            var leave = LobbyBuilder.MakeButton("LeaveButton", panel, VotingBuilder.Pick(skin.row, plain),
                skin.Tint(skin.row, skin.secondaryColor), "LEAVE", 50, new Vector2(700f, 110f));
            Size((RectTransform)leave.transform, height: 110f);
            leave.GetComponentInChildren<TMP_Text>().color = skin.textColor;   // the grey LEAVE button needs dark text; START keeps white

            // ---------- wire it up ----------
            var view = root.AddComponent<LobbyView>();
            var so = new SerializedObject(view);
            so.FindProperty("group").objectReferenceValue = group;
            so.FindProperty("codeLabel").objectReferenceValue = codeLabel;
            so.FindProperty("codeText").objectReferenceValue = code;
            so.FindProperty("copyButton").objectReferenceValue = copy;
            so.FindProperty("visibilityButton").objectReferenceValue = visibility;
            so.FindProperty("visibilityLabel").objectReferenceValue = visibility.GetComponentInChildren<TMP_Text>();
            for (int i = 0; i < 4; i++)
            {
                so.FindProperty("playerRows").GetArrayElementAtIndex(i).objectReferenceValue = playerRows[i];
                so.FindProperty("playerAvatars").GetArrayElementAtIndex(i).objectReferenceValue = avatars[i];
                so.FindProperty("playerInitials").GetArrayElementAtIndex(i).objectReferenceValue = initials[i];
                so.FindProperty("playerNames").GetArrayElementAtIndex(i).objectReferenceValue = names[i];
                so.FindProperty("playerHostTags").GetArrayElementAtIndex(i).objectReferenceValue = hostTags[i];
            }
            so.FindProperty("mapLabel").objectReferenceValue = mapLabel;
            so.FindProperty("listContent").objectReferenceValue = content;
            so.FindProperty("rowTemplate").objectReferenceValue = rowButton;
            so.FindProperty("statusText").objectReferenceValue = status;
            so.FindProperty("startButton").objectReferenceValue = start;
            so.FindProperty("leaveButton").objectReferenceValue = leave;
            so.ApplyModifiedPropertiesWithoutUndo();

            // The skin's fonts: the main font everywhere, the body font for the small lines.
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                bool small = text.name == "CodeLabel" || text.name == "MapLabel" || text.name == "StatusText" || text.name == "Sub";
                var chosen = small && skin.bodyFont != null ? skin.bodyFont : skin.font;
                if (chosen != null) text.font = chosen;
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            string report = "Built " + PrefabPath + ".\n";
            if (Object.FindFirstObjectByType<LobbyView>() == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(instance, "Add Lobby");
                EditorSceneManager.MarkSceneDirty(instance.scene);
                report += "Added a LobbyCanvas to the open scene (it should be the Game scene). Save the scene.";
            }
            else report += "The open scene already has a LobbyCanvas, and it updates from the prefab.";
            EditorUtility.DisplayDialog("Lobby prefab built", report, "OK");
        }

        // A layout group that sizes its children (they keep the size their LayoutElement asks for).
        private static void Stack(HorizontalOrVerticalLayoutGroup layout, float spacing, TextAnchor alignment)
        {
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout is VerticalLayoutGroup;   // a column fills its width; in a row only the flexible child stretches
            layout.childForceExpandHeight = false;
        }

        private static void Size(RectTransform rect, float width = -1f, float height = -1f, float flexibleWidth = -1f, float flexibleHeight = -1f)
        {
            var element = rect.GetComponent<LayoutElement>();
            if (element == null) element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;
            element.flexibleWidth = flexibleWidth;
            element.flexibleHeight = flexibleHeight;
        }

        private static TMP_Text Label(string name, RectTransform parent, string content, float size, TextAlignmentOptions alignment, Color color, float height)
        {
            var text = RaceHudBuilder.MakeText(name, parent, content, size, alignment, color);
            text.raycastTarget = false;
            Size(text.rectTransform, height: height);
            return text;
        }

        // Anchored to the given band of its parent, with a left and a right inset.
        private static void Fill(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, float left, float right)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(right, 0f);
        }

        /// <summary>A small rounded button with a centred label. Returns the Button.</summary>
        internal static Button MakeButton(string name, RectTransform parent, Sprite sprite, Color color, string label, float fontSize, Vector2 size)
        {
            var rect = RaceHudBuilder.MakeRect(name, parent);
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple; image.color = color;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = RaceHudBuilder.MakeText("Label", rect, label, fontSize, TextAlignmentOptions.Center, Color.white);
            RaceHudBuilder.Stretch(text.rectTransform);
            text.fontStyle = FontStyles.Bold;
            return button;
        }
    }
}
