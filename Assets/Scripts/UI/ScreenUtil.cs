using TMPro;
using UnityEngine;

namespace SignRacers.UI
{
    /// <summary>Small helpers the vote and review screens share.</summary>
    internal static class ScreenUtil
    {
        /// <summary>Shows or hides a whole screen: fades it, blocks taps, and switches its content off so nothing draws behind the race.</summary>
        public static void Show(CanvasGroup group, GameObject content, bool visible)
        {
            if (group != null)
            {
                group.alpha = visible ? 1f : 0f;
                group.blocksRaycasts = visible;
                group.interactable = visible;
            }
            if (content != null && content.activeSelf != visible) content.SetActive(visible);
        }

        public static void SetText(TMP_Text text, string value)
        {
            if (text != null && text.text != value) text.text = value;
        }

        public static string FormatTime(float seconds)
        {
            int whole = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return $"{whole / 60}:{whole % 60:00}";
        }
    }
}
