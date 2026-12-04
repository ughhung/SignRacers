using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// A row of word chips where one is selected: the review screen's five signs, the in-race popup's five signs.
    /// Tapping a chip raises Tapped(index). ChipRow.Style is THE chip look (the skin's Row / Row Chosen sprite and colours),
    /// so the sign list's filter chips and the vote tray use it too.
    /// </summary>
    public class ChipRow : MonoBehaviour
    {
        [SerializeField] private Button[] chips;

        public event Action<int> Tapped;

        /// <summary>The one chip look: plain, or "on" (chosen row sprite and colour, white text).</summary>
        public static void Style(Button chip, bool on)
        {
            var skin = UiSkin.Resolve();
            var image = (Image)chip.targetGraphic;
            var sprite = on && skin.rowChosen != null ? skin.rowChosen : skin.row;
            if (sprite != null) image.sprite = sprite;
            image.color = on ? skin.RowChosenColor : skin.RowColor;
            chip.GetComponentInChildren<TMP_Text>(true).color = on ? Color.white : skin.textColor;
        }

        private void Awake()
        {
            for (int i = 0; i < chips.Length; i++)
            {
                int index = i;
                chips[i].onClick.AddListener(() => Tapped?.Invoke(index));
            }
        }

        public void SetLabel(int index, string text)
        {
            var chip = chips[index];
            if (!chip.gameObject.activeSelf) chip.gameObject.SetActive(true);
            var label = chip.GetComponentInChildren<TMP_Text>();
            if (label.text != text) label.text = text;
        }

        /// <summary>Shows the first count chips, with the one at current selected (-1 = none). Chips beyond count are hidden.</summary>
        public void Refresh(int count, int current)
        {
            for (int i = 0; i < chips.Length; i++)
            {
                if (i >= count) { chips[i].gameObject.SetActive(false); continue; }
                Style(chips[i], i == current);
            }
        }
    }
}
