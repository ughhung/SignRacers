#if UNITY_EDITOR
using System.IO;
using SignRacers.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Group Review Buttons: on every card of the review screen (ReviewScreen.prefab), puts LEARN and REVIEW into one
    /// "Buttons" row with a centred Horizontal Layout Group, in the same spots they have now. When REVIEW is hidden (Tap to Race),
    /// the row re-centres LEARN by itself. Cards that are already grouped are skipped, so running it twice is safe. Nothing else is touched.
    /// </summary>
    public static class GroupReviewButtons
    {
        private const string ReviewPath = "Assets/Prefabs/UI/ReviewScreen.prefab";
        private const string RowName = "Buttons";

        [MenuItem("Sign Racers/Group Review Buttons")]
        public static void Run()
        {
            if (!File.Exists(ReviewPath))
            {
                EditorUtility.DisplayDialog("Review screen not found", "Couldn't find " + ReviewPath + ". Nothing was changed.", "OK");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(ReviewPath);
            try
            {
                int grouped = 0;
                foreach (var card in root.GetComponentsInChildren<PracticeCard>(true))
                {
                    if (card.LearnButton == null || card.ReviewButton == null) continue;
                    var learn = (RectTransform)card.LearnButton.transform;
                    var review = (RectTransform)card.ReviewButton.transform;
                    if (learn.parent.name == RowName) continue;

                    var page = (RectTransform)learn.parent;
                    var row = new GameObject(RowName, typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
                    row.SetParent(page, false);
                    row.SetSiblingIndex(learn.GetSiblingIndex());
                    row.anchorMin = row.anchorMax = learn.anchorMin;
                    row.pivot = new Vector2(0.5f, learn.pivot.y);
                    row.anchoredPosition = new Vector2(0f, learn.anchoredPosition.y);
                    row.sizeDelta = new Vector2(review.anchoredPosition.x - learn.anchoredPosition.x + (learn.sizeDelta.x + review.sizeDelta.x) * 0.5f,
                                                Mathf.Max(learn.sizeDelta.y, review.sizeDelta.y));

                    var layout = row.GetComponent<HorizontalLayoutGroup>();
                    layout.childAlignment = TextAnchor.MiddleCenter;
                    layout.spacing = review.anchoredPosition.x - learn.anchoredPosition.x - (learn.sizeDelta.x + review.sizeDelta.x) * 0.5f;
                    layout.childControlWidth = layout.childControlHeight = false;
                    layout.childForceExpandWidth = layout.childForceExpandHeight = false;

                    foreach (var button in new[] { learn, review })
                    {
                        button.SetParent(row, false);
                        button.anchorMin = button.anchorMax = button.pivot = new Vector2(0.5f, 0.5f);
                    }
                    grouped++;
                }

                if (grouped == 0)
                {
                    EditorUtility.DisplayDialog("Nothing to do", "Every card is already grouped (or has no LEARN and REVIEW buttons).", "OK");
                    return;
                }
                PrefabUtility.SaveAsPrefabAsset(root, ReviewPath);
                Debug.Log("[Review] Grouped LEARN and REVIEW on " + grouped + " cards.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
#endif
