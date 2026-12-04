using System.Collections.Generic;
using SignRacers.Core;
using SignRacers.Race;
using SignRacers.Signs;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// The review minute (ReviewScreen prefab): one swipeable card per winning word (LEARN the reference video or REVIEW with the camera),
    /// word chips to jump between them, then READY. It also hands the winning words to this device's signing system once voting ends.
    /// In Tap to Race the player never signs, so the REVIEW (camera) button is hidden and only LEARN is left.
    /// Build the prefab with Sign Racers > Build Review Screen Prefab. The word vote is VoteView.
    /// </summary>
    public class ReviewView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [Tooltip("The SafeArea object: switched off while this screen is hidden.")]
        [SerializeField] private GameObject content;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private SwipePager pager;
        [SerializeField] private PracticeCard[] cards = new PracticeCard[PlayerVote.MaxChoices];
        [SerializeField] private ChipRow chips;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button readyButton;
        [SerializeField] private TMP_Text readyLabel;

        private List<string> words;
        private PracticeController practice;
        private bool resultsApplied;
        private bool wasShown;

        private List<string> Words => words ??= SignLibrary.Load();

        private void Awake()
        {
            RaceHudView.EnsureEventSystem();
            if (readyButton != null) readyButton.onClick.AddListener(() => PlayerVote.Local?.SetReady());
            practice = GetComponent<PracticeController>();
            if (practice == null) practice = gameObject.AddComponent<PracticeController>(); // runs LEARN and REVIEW for the cards
            if (pager != null) pager.PageChanged += _ => practice.Stop(); // swiping away puts the old card back to normal
            if (chips != null) chips.Tapped += page => { if (pager != null && !pager.Locked) pager.GoTo(page); };
            if (prevButton != null) prevButton.onClick.AddListener(() => pager?.Previous());
            if (nextButton != null) nextButton.onClick.AddListener(() => pager?.Next());
            ScreenUtil.Show(group, content, false);
        }

        private void Update()
        {
            var race = RaceManager.Instance;
            if (race == null) { ScreenUtil.Show(group, content, false); return; }

            ApplyWinningWords(race);

            bool review = race.State == RaceState.Review;
            if (!review && wasShown) // never leave a clip or the camera running behind the race (stop before the screen switches off)
            {
                practice.Stop();
                if (pager != null) pager.Locked = false;
            }
            ScreenUtil.Show(group, content, review);
            if (review && !wasShown) ShowReviewButtons(PromptModeChoice.Mode != PromptMode.Tap);
            wasShown = review;
            if (!review) return;

            var local = PlayerVote.Local;
            if (local == null) { ScreenUtil.SetText(infoText, "Add the PlayerVote component to your kart prefab."); return; }
            UpdateReview(race, local);
        }

        /// <summary>Tap to Race has no camera, so the REVIEW button is hidden (the Buttons row re-centres LEARN).</summary>
        private void ShowReviewButtons(bool visible)
        {
            foreach (var card in cards)
                if (card != null && card.ReviewButton != null) card.ReviewButton.gameObject.SetActive(visible);
        }

        /// <summary>Once voting is over, this device switches to the winning words.</summary>
        private void ApplyWinningWords(RaceManager race)
        {
            if (resultsApplied || race.FinalWordCount <= 0) return;
            if (race.State == RaceState.Lobby || race.State == RaceState.Voting) return;

            var list = Words;
            var chosen = new List<string>();
            for (int i = 0; i < race.FinalWordCount; i++)
            {
                int index = race.GetFinalWord(i);
                if (index >= 0 && index < list.Count) chosen.Add(list[index]);
            }
            if (chosen.Count == 0) return;
            GameSession.SetSigns(chosen.ToArray());
            resultsApplied = true;
        }

        private void UpdateReview(RaceManager race, PlayerVote local)
        {
            var list = Words;
            ScreenUtil.SetText(infoText, (race.HasPhaseTimer ? ScreenUtil.FormatTime(race.PhaseSecondsLeft) + "      " : "") + "swipe to practice each sign, then tap READY");

            int count = 0;
            for (int i = 0; i < cards.Length && i < race.FinalWordCount; i++)
            {
                int index = race.GetFinalWord(i);
                if (index < 0 || index >= list.Count || cards[i] == null) break;
                practice.Bind(cards[i], list[index]);
                if (chips != null) chips.SetLabel(i, SignLibrary.Display(list[index]));
                count++;
            }
            if (pager != null) { pager.SetCount(count); pager.Locked = practice.IsBusy; } // no swiping while the camera is checking a sign

            if (chips != null && pager != null) chips.Refresh(count, pager.Page);

            if (pager != null)
            {
                if (prevButton != null) prevButton.interactable = !pager.Locked && pager.Page > 0;
                if (nextButton != null) nextButton.interactable = !pager.Locked && pager.Page < count - 1;
            }

            int ready = 0;
            foreach (var voter in PlayerVote.All) if (voter.IsReady) ready++;
            ScreenUtil.SetText(statusText, local.IsReady
                ? $"Waiting for the others...  ({ready}/{PlayerVote.All.Count} ready)"
                : $"{ready}/{PlayerVote.All.Count} ready");
            if (readyButton != null) readyButton.interactable = !local.IsReady;
            ScreenUtil.SetText(readyLabel, local.IsReady ? "READY!" : "READY");
        }
    }
}
