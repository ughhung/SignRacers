using System;
using SignRacers.Core;
using SignRacers.Track;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// The Solo "Choose a track" screen: swipeable track cards, the same as the host sees in the online lobby.
    /// Swipe (or tap the arrows) to look through the tracks, tap CHOOSE or the card to go on to the words.
    /// The track you land on is kept in SoloTrackChoice. Built by Sign Racers > Add Track Cards To Track Panel.
    /// Optional pictures: a Sprite named exactly like the track scene (for example Track_Hand) in Assets/Resources/TrackThumbs/.
    /// </summary>
    public class SoloTrackCards : MonoBehaviour
    {
        [SerializeField] private SwipePager pager;
        [SerializeField] private TMP_Text[] cardNames = new TMP_Text[0];
        [SerializeField] private Image[] cardPreviews = new Image[0];
        [SerializeField] private Button[] cardButtons = new Button[0];
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button chooseButton;

        /// <summary>Raised when the player is happy with the track (CHOOSE or a tap on the card).</summary>
        public event Action Chosen;

        private bool filled;

        private void Awake()
        {
            if (previousButton != null) previousButton.onClick.AddListener(() => pager.Previous());
            if (nextButton != null) nextButton.onClick.AddListener(() => pager.Next());
            if (chooseButton != null) chooseButton.onClick.AddListener(() => Chosen?.Invoke());
            foreach (var card in cardButtons)
                if (card != null) card.onClick.AddListener(() => Chosen?.Invoke());
        }

        // Runs every time the screen is shown, so it opens on the track chosen last time.
        private void OnEnable()
        {
            if (pager == null) return;
            if (!filled) Fill();
            pager.PageChanged += OnPage;
            pager.GoTo(SoloTrackChoice.TrackId, true);
            OnPage(pager.Page);
        }

        private void OnDisable()
        {
            if (pager != null) pager.PageChanged -= OnPage;
        }

        private void OnPage(int page)
        {
            SoloTrackChoice.TrackId = page;
            if (previousButton != null) previousButton.interactable = page > 0;
            if (nextButton != null) nextButton.interactable = page < pager.Count - 1;
        }

        private void Fill()
        {
            int count = Mathf.Min(TrackCatalog.Count, cardNames.Length);
            for (int i = 0; i < count; i++)
            {
                if (cardNames[i] != null) cardNames[i].text = TrackCatalog.DisplayName(i);
                var thumb = Resources.Load<Sprite>("TrackThumbs/" + TrackCatalog.SceneName(i));
                if (thumb != null && i < cardPreviews.Length && cardPreviews[i] != null)
                {
                    cardPreviews[i].sprite = thumb;
                    cardPreviews[i].color = Color.white;
                    cardPreviews[i].preserveAspect = false;
                }
            }
            pager.SetCount(count);
            filled = true;
        }
    }
}
