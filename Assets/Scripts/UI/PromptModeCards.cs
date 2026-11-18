using System;
using SignRacers.Signs;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// The Solo "How do you want to play?" screen: three swipeable cards (Sign to Race, Tap to Race, Hybrid), shown after the track cards.
    /// Swipe or tap the arrows to look through them, tap CHOOSE or the card to go on to the words.
    /// The mode you land on is kept in PromptModeChoice. Built by Sign Racers > Add Mode Cards To Menu.
    /// </summary>
    public class PromptModeCards : MonoBehaviour
    {
        [SerializeField] private SwipePager pager;
        [SerializeField] private Button[] cardButtons = new Button[0];
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button chooseButton;

        /// <summary>Raised when the player is happy with the mode (CHOOSE or a tap on the card).</summary>
        public event Action Chosen;

        // Card order on screen. Changing it here is all that is needed (the cards themselves are just pages).
        private static readonly PromptMode[] Order = { PromptMode.Sign, PromptMode.Tap, PromptMode.Hybrid };

        private void Awake()
        {
            if (previousButton != null) previousButton.onClick.AddListener(() => pager.Previous());
            if (nextButton != null) nextButton.onClick.AddListener(() => pager.Next());
            if (chooseButton != null) chooseButton.onClick.AddListener(() => Chosen?.Invoke());
            foreach (var card in cardButtons)
                if (card != null) card.onClick.AddListener(() => Chosen?.Invoke());
        }

        // Runs every time the screen is shown, so it opens on the mode chosen last time.
        private void OnEnable()
        {
            if (pager == null) return;
            pager.SetCount(Order.Length);
            pager.PageChanged += OnPage;
            pager.GoTo(Mathf.Max(0, Array.IndexOf(Order, PromptModeChoice.Mode)), true);
            OnPage(pager.Page);
        }

        private void OnDisable()
        {
            if (pager != null) pager.PageChanged -= OnPage;
        }

        private void OnPage(int page)
        {
            PromptModeChoice.Mode = Order[Mathf.Clamp(page, 0, Order.Length - 1)];
            if (previousButton != null) previousButton.interactable = page > 0;
            if (nextButton != null) nextButton.interactable = page < Order.Length - 1;
        }
    }
}
