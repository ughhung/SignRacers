using SignRacers.Core;
using SignRacers.Race;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SignRacers.Signs;

namespace SignRacers.UI
{
    /// <summary>
    /// The Settings popup during a race (Assets/Prefabs/UI/SettingsMenuRace.prefab, made by "Sign Racers / Build Race Settings Prefab").
    /// Chips (a ChipRow) = the 5 signs of this race. Tap a chip or swipe the card left / right: that sign's video plays. Leave game asks first. The X closes it.
    /// The button shows during the countdown and the race only. The main menu has its own page (SettingsView).
    /// </summary>
    public class RaceSettingsView : MonoBehaviour
    {
        private const string MenuScene = "MainMenu";

        [Header("Open button, overlay")]
        [SerializeField] private RectTransform openButton;
        [SerializeField] private Button openClick, closeButton;
        [SerializeField] private GameObject overlay;

        [Header("Signs")]
        [SerializeField] private ChipRow chips;
        [SerializeField] private SwipeStep swipe;
        [SerializeField] private PracticeCard signCard;

        [Header("Leave")]
        [SerializeField] private GameObject main, confirm;
        [SerializeField] private Button leaveButton, confirmYes, confirmNo;

        [SerializeField] private PracticeController practice;

        private string[] signs = new string[0];
        private int current = -1; // the sign on show (-1 = none chosen yet)

        private void Awake()
        {
            openClick.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            leaveButton.onClick.AddListener(() => ShowConfirm(true));
            confirmYes.onClick.AddListener(LeaveNow);
            confirmNo.onClick.AddListener(() => ShowConfirm(false));
            chips.Tapped += Select;
            swipe.Stepped += step =>
            {
                int next = Mathf.Clamp(current + step, 0, signs.Length - 1); // from "none", either swipe lands on the first sign
                if (signs.Length > 0 && next != current) Select(next);
            };
            RaceHudView.EnsureEventSystem();
            Close();
            openButton.gameObject.SetActive(false);
        }

        private void Update()
        {
            var race = RaceManager.Instance;
            bool show = race != null && (race.State == RaceState.Countdown || race.State == RaceState.Racing);
            if (openButton.gameObject.activeSelf != show) openButton.gameObject.SetActive(show);
            if (!show && overlay.activeSelf) Close(); // the race moved on while it was open
        }

        private void Open()
        {
            signs = GameSession.SelectedSigns ?? new string[0];
            for (int i = 0; i < signs.Length; i++) chips.SetLabel(i, SignLibrary.Display(signs[i]));
            overlay.SetActive(true);
            ShowConfirm(false);
            // Nothing is chosen yet: no chip highlighted, no word, just the hint.
            current = -1;
            chips.Refresh(signs.Length, -1);
            signCard.ShowIdle();
            signCard.SetWord("");
        }

        private void Close()
        {
            practice.Stop();
            overlay.SetActive(false);
        }

        private void ShowConfirm(bool on)
        {
            practice.Stop();
            main.SetActive(!on);
            confirm.SetActive(on);
        }

        /// <summary>Shows sign #index and plays its video right away (the card's hidden LEARN button does the work).</summary>
        private void Select(int index)
        {
            current = index;
            practice.Stop();
            practice.Bind(signCard, signs[index]);
            chips.Refresh(signs.Length, index);
            if (signCard.LearnButton != null) signCard.LearnButton.onClick.Invoke();
        }

        private void LeaveNow()
        {
            Close();
            var bootstrap = FindFirstObjectByType<GameBootstrap>();
            if (bootstrap != null) bootstrap.ReturnToMenu();
            else SceneManager.LoadScene(MenuScene);
        }
    }
}
