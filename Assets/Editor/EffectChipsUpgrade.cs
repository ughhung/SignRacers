using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Upgrade Effect Chips: turns the four effect chips into pills with the name on the left, the seconds left on the right
    /// and a shrinking bar underneath. Works on the open Race HUD prefab (double-click RaceHudCanvas first) or the open scene. Safe to run twice.
    /// </summary>
    public static class EffectChipsUpgrade
    {
        private static readonly string[] Fields = { "boostChip", "superBoostChip", "penaltyChip", "slowedChip" };

        [MenuItem("Sign Racers/Upgrade Effect Chips")]
        public static void Run()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            var hud = stage != null ? stage.prefabContentsRoot.GetComponentInChildren<EffectsHud>(true) : Object.FindFirstObjectByType<EffectsHud>(FindObjectsInactive.Include);
            if (hud == null)
            {
                EditorUtility.DisplayDialog("Effect chips", "Open the RaceHudCanvas prefab first (double-click it in Assets/Prefabs), then run this again.", "OK");
                return;
            }

            var so = new SerializedObject(hud);
            int done = 0;
            foreach (var field in Fields)
            {
                var chip = so.FindProperty(field).objectReferenceValue as GameObject;
                if (chip != null && Upgrade(chip)) done++;
            }

            // Shield pill: a copy of the (already upgraded) boost pill with its own name and color.
            var boost = so.FindProperty(Fields[0]).objectReferenceValue as GameObject;
            AddCopy(so, "shieldChip", boost, "ShieldChip", "SHIELD", new Color(0.24f, 0.56f, 0.82f, 0.92f));
            AddCopy(so, "slowOthersChip", boost, "SlowOthersChip", "SLOW OTHERS", new Color(0.55f, 0.35f, 0.80f, 0.92f));
            AddCopy(so, "magnetChip", boost, "MagnetChip", "MAGNET", new Color(0.80f, 0.58f, 0.10f, 0.92f));
            AddCopy(so, "shotChip", boost, "ShotChip", "SHOT HIT", new Color(0.85f, 0.25f, 0.22f, 0.92f)); // text and color are set at runtime
            so.ApplyModifiedProperties();

            var scene = stage != null ? stage.scene : hud.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[EffectChips] Upgraded " + done + " chip(s) and made sure the Shield and Slow Others chips exist. Save the prefab (Cmd+S).");
        }

        private static void AddCopy(SerializedObject so, string field, GameObject template, string name, string text, Color color)
        {
            var property = so.FindProperty(field);
            if (property == null || property.objectReferenceValue != null || template == null) return;

            var copy = Object.Instantiate(template, template.transform.parent);
            copy.name = name;
            copy.GetComponent<Image>().color = color;
            var label = copy.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (label != null) label.text = text;
            copy.SetActive(false);
            property.objectReferenceValue = copy;
        }

        private static bool Upgrade(GameObject chip)
        {
            if (chip.transform.Find("Timer") != null) return false; // already done

            var rect = (RectTransform)chip.transform;
            rect.sizeDelta = new Vector2(320, 76);

            var label = chip.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (label != null)
            {
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.fontSize = 34;
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
                lr.offsetMin = new Vector2(28, 20); lr.offsetMax = new Vector2(-110, -4);
            }

            // Seconds, right side.
            var secondsRect = new GameObject("Seconds", typeof(RectTransform)).GetComponent<RectTransform>();
            secondsRect.SetParent(rect, false);
            secondsRect.anchorMin = Vector2.zero; secondsRect.anchorMax = Vector2.one;
            secondsRect.offsetMin = new Vector2(rect.sizeDelta.x - 130, 20); secondsRect.offsetMax = new Vector2(-28, -4);
            var seconds = secondsRect.gameObject.AddComponent<TextMeshProUGUI>();
            if (label != null) { seconds.font = label.font; seconds.fontSharedMaterial = label.fontSharedMaterial; seconds.fontStyle = label.fontStyle; }
            seconds.text = "3s";
            seconds.fontSize = 34;
            seconds.alignment = TextAlignmentOptions.MidlineRight;
            seconds.color = Color.white;
            seconds.raycastTarget = false;

            // Timer bar along the bottom: faint track + white fill that shrinks.
            var track = new GameObject("Timer", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            track.SetParent(rect, false);
            track.anchorMin = new Vector2(0, 0); track.anchorMax = new Vector2(1, 0);
            track.pivot = new Vector2(0.5f, 0);
            track.offsetMin = new Vector2(28, 10); track.offsetMax = new Vector2(-28, 18);
            var trackImage = track.GetComponent<Image>();
            trackImage.color = new Color(1, 1, 1, 0.3f);
            trackImage.raycastTarget = false;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            fill.SetParent(track, false);
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var fillImage = fill.GetComponent<Image>();
            fillImage.color = Color.white;
            fillImage.raycastTarget = false;

            EditorUtility.SetDirty(chip);
            return true;
        }
    }
}
