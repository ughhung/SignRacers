#if UNITY_EDITOR
using System.IO;
using SignRacers.Core;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Add Tap Answers To HUD: adds what Tap prompts need to the race HUD prefab (RaceHudCanvas.prefab) and connects it to the SignViewHud:
    /// a video box (TapVideoBox, top centre, over the map) and the word buttons, right under the word panel (3 on the first row, 2 on the second,
    /// styled like the other row buttons from the UiSkin). Everything is a plain anchored object (no layout groups), so you can move and resize each one by hand.
    /// Running it again replaces both objects (hand edits to them are lost); the rest of the HUD is not touched.
    /// </summary>
    public static class AddTapAnswersToHud
    {
        private const string HudPath = "Assets/Prefabs/UI/RaceHudCanvas.prefab";
        private const float ButtonWidth = 300f, ButtonHeight = 150f, Gap = 20f, GapBelowWordPanel = 16f;

        [MenuItem("Sign Racers/Add Tap Answers To HUD")]
        public static void Run()
        {
            if (!File.Exists(HudPath))
            {
                EditorUtility.DisplayDialog("HUD prefab not found", "Couldn't find " + HudPath + ". Nothing was changed.", "OK");
                return;
            }

            UiSkin skin = VotingBuilder.EnsureSkin();
            Sprite fallback = RaceHudBuilder.GetPanelSprite();

            var root = PrefabUtility.LoadPrefabContents(HudPath);
            try
            {
                var view = root.GetComponentInChildren<SignViewHud>(true);
                var so = view != null ? new SerializedObject(view) : null;
                var wordPanel = so != null ? so.FindProperty("signPanel").objectReferenceValue as CanvasGroup : null;
                if (wordPanel == null)
                {
                    EditorUtility.DisplayDialog("No sign view", "The HUD prefab has no SignViewHud with a word panel. Nothing was changed.", "OK");
                    return;
                }

                var wordRect = (RectTransform)wordPanel.transform;
                var parent = (RectTransform)wordRect.parent;
                foreach (string stale in new[] { "AnswerPanel", "TapVideoBox" })
                {
                    var old = parent.Find(stale);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                }

                // The Tap video box: a plain object you can move and resize by hand. It sits over the map box (drawn after it, under the word panel).
                var videoBox = RaceHudBuilder.MakeRect("TapVideoBox", parent);
                videoBox.anchorMin = videoBox.anchorMax = new Vector2(0.5f, 1f);
                videoBox.pivot = new Vector2(0.5f, 1f);
                videoBox.anchoredPosition = new Vector2(0f, -20f);
                videoBox.sizeDelta = new Vector2(900f, 540f);
                videoBox.SetSiblingIndex(wordRect.GetSiblingIndex());
                var videoGroup = videoBox.gameObject.AddComponent<CanvasGroup>();
                videoGroup.alpha = 0f;
                videoGroup.blocksRaycasts = false;
                videoGroup.interactable = false;

                var backdrop = RaceHudBuilder.MakeRect("Backdrop", videoBox);
                RaceHudBuilder.Stretch(backdrop);
                var backdropImage = backdrop.gameObject.AddComponent<Image>();
                backdropImage.sprite = fallback;
                backdropImage.type = Image.Type.Sliced;
                backdropImage.color = new Color(0f, 0f, 0f, 0.85f);
                backdropImage.raycastTarget = false;

                var videoSlot = RaceHudBuilder.MakeRect("VideoSlot", videoBox);
                RaceHudBuilder.Stretch(videoSlot);
                videoSlot.offsetMin = new Vector2(12f, 12f);
                videoSlot.offsetMax = new Vector2(-12f, -12f);

                // The panel hangs under the word panel (same anchor, top edge a little below the word panel's bottom edge).
                var panel = RaceHudBuilder.MakeRect("AnswerPanel", parent);
                panel.anchorMin = panel.anchorMax = wordRect.anchorMin;
                panel.pivot = new Vector2(0.5f, 1f);
                float wordBottom = wordRect.anchoredPosition.y - wordRect.sizeDelta.y * wordRect.pivot.y;
                panel.anchoredPosition = new Vector2(wordRect.anchoredPosition.x, wordBottom - GapBelowWordPanel);
                panel.sizeDelta = new Vector2(3f * ButtonWidth + 2f * Gap, 2f * ButtonHeight + Gap);
                panel.SetSiblingIndex(wordRect.GetSiblingIndex() + 1);

                var group = panel.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;

                var buttons = new Button[GameSession.SignsPerGame];
                for (int i = 0; i < buttons.Length; i++)
                {
                    int row = i < 3 ? 0 : 1;
                    int inRow = row == 0 ? i : i - 3;
                    int rowCount = row == 0 ? 3 : buttons.Length - 3;
                    float x = (inRow - (rowCount - 1) * 0.5f) * (ButtonWidth + Gap);
                    float y = -(ButtonHeight * 0.5f + row * (ButtonHeight + Gap));

                    var button = LobbyBuilder.MakeButton("Answer" + (i + 1), panel, skin.row != null ? skin.row : fallback, skin.RowColor,
                        "WORD", 50, new Vector2(ButtonWidth, ButtonHeight));
                    var rect = (RectTransform)button.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = new Vector2(x, y);

                    var label = button.GetComponentInChildren<TMP_Text>(true);
                    label.color = skin.textColor;
                    if (skin.font != null) label.font = skin.font;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 24f;
                    label.fontSizeMax = 50f;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.raycastTarget = false;
                    buttons[i] = button;
                }

                so.FindProperty("tapVideoBox").objectReferenceValue = videoGroup;
                so.FindProperty("tapVideoSlot").objectReferenceValue = videoSlot;
                so.FindProperty("answerPanel").objectReferenceValue = group;
                var list = so.FindProperty("answerButtons");
                list.arraySize = buttons.Length;
                for (int i = 0; i < buttons.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, HudPath);
                Debug.Log("[Tap] Added the Tap video box and the answer buttons to " + HudPath + ". The copy in your race scene picks them up automatically; save the scene.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
#endif
