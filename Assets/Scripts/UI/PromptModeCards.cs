using System;
using SignRacers.Signs;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// The "How do you want to play?" screen: one row per mode (Sign to Race, Tap to Race, Hybrid).
    /// Tap a row to select it (it takes the skin's chosen look), then tap CHOOSE to go on.
    /// The mode you pick is kept in PromptModeChoice, and the screen opens on the mode picked last time.
    /// </summary>
    public class PromptModeCards : MonoBehaviour
    {
        [Tooltip("One row button per mode, in this order: Sign, Tap, Hybrid. Every text inside a row changes colour when it is selected.")]
        [SerializeField] private Button[] rows = new Button[0];
        [SerializeField] private Button chooseButton;

        /// <summary>Raised when the player taps CHOOSE.</summary>
        public event Action Chosen;

        private static readonly PromptMode[] Order = { PromptMode.Sign, PromptMode.Tap, PromptMode.Hybrid };

        private void Awake()
        {
            chooseButton.onClick.AddListener(() => Chosen?.Invoke());
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].onClick.AddListener(() => Select(index));
            }
        }

        private void OnEnable() => Select(Array.IndexOf(Order, PromptModeChoice.Mode));

        private void Select(int index)
        {
            PromptModeChoice.Mode = Order[index];
            var skin = UiSkin.Resolve();
            for (int i = 0; i < rows.Length; i++)
            {
                bool on = i == index;
                var image = (Image)rows[i].targetGraphic;
                var sprite = on && skin.rowChosen != null ? skin.rowChosen : skin.row;
                if (sprite != null) image.sprite = sprite;
                image.color = on ? skin.RowChosenColor : skin.RowColor;
                foreach (var text in rows[i].GetComponentsInChildren<TMP_Text>(true))
                    text.color = on ? Color.white : skin.textColor;
            }
        }
    }
}
