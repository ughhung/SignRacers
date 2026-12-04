using System.Collections.Generic;
using SignRacers.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SignRacers.Signs;

namespace SignRacers.UI
{
    /// <summary>
    /// The main-menu Settings page (Assets/Prefabs/UI/SettingsMenu.prefab, restyled by "Sign Racers / Restyle Settings (Main Menu Page)").
    /// A full-screen yellow page: Tutorial, Dictionary (search + chips + A-Z list; tap a word to watch it and practise it with the camera),
    /// and Player name (tap to roll a new random one). The Back button at the bottom goes up one page; the X closes it.
    /// The button shows on the main menu's home screen only. The race has its own popup (RaceSettingsView).
    /// Drag the prefab into the MainMenu scene (top level of the Hierarchy).
    /// Tutorial pages = the children of TutorialPager. Duplicate a page to add one, delete one to remove it.
    /// </summary>
    public class SettingsView : MonoBehaviour
    {
        private enum Page { Home, Tutorial, Dictionary, Word }

        [Header("Open button, overlay, page")]
        [SerializeField] private RectTransform openButton, card;
        [SerializeField] private Button openClick;
        [SerializeField] private GameObject overlay;

        [Header("Header and Back")]
        [SerializeField] private TMP_Text title;
        [SerializeField] private Button backButton, closeButton;

        [Header("Pages")]
        [SerializeField] private GameObject homePage, tutorialPage, dictionaryPage, wordPage;

        [Header("Home rows")]
        [SerializeField] private Button menuTutorialButton, dictionaryButton;
        [Tooltip("The Player name row. Tap it to roll a new random name.")]
        [SerializeField] private SettingsRow nameRow;

        [Header("Tutorial")]
        [SerializeField] private SwipePager tutorialPager;
        [SerializeField] private TMP_Text tutorialCount;

        [Header("Dictionary")]
        [Tooltip("The shared search box + chips + word list (the SignList prefab).")]
        [SerializeField] private SignListView signList;

        [Header("One word")]
        [SerializeField] private PracticeCard wordCard;

        [SerializeField] private PracticeController practice;

        private Canvas canvas;
        private MenuController menu;
        private Page page;
        private string[] allSigns;

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            menu = FindFirstObjectByType<MenuController>();

            var pages = new List<RectTransform>();
            foreach (Transform child in tutorialPager.transform) pages.Add((RectTransform)child);
            tutorialPager.SetPages(pages.ToArray());
            tutorialPager.SetCount(pages.Count);
            tutorialPager.PageChanged += OnTutorialPage;

            openClick.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            backButton.onClick.AddListener(() => Show(page == Page.Word ? Page.Dictionary : Page.Home));
            menuTutorialButton.onClick.AddListener(() => Show(Page.Tutorial));
            dictionaryButton.onClick.AddListener(() => Show(Page.Dictionary));
            nameRow.GetComponent<Button>().onClick.AddListener(() => { PlayerNames.Roll(); RefreshName(); });
            signList.WordTapped += OpenWord;

            RaceHudView.EnsureEventSystem();
            Close();
        }

        private void Update()
        {
            bool show = menu != null && menu.IsHomeShown;
            if (openButton.gameObject.activeSelf != show)
            {
                if (show) PlacePage(); // the screen size can change after Awake (the Simulator, rotation)
                openButton.gameObject.SetActive(show);
            }
            if (!show && overlay.activeSelf) Close();
        }

        /// <summary>Keeps the page inside the notch / status bar. (The open button sits inside a SafeArea object, so it needs nothing.)</summary>
        private void PlacePage()
        {
            float scale = Mathf.Max(0.01f, canvas.scaleFactor);
            var safe = Screen.safeArea;
            float top = Mathf.Max(0f, Screen.height - safe.yMax) / scale;
            card.offsetMin = new Vector2(0f, Mathf.Max(0f, safe.yMin) / scale);
            card.offsetMax = new Vector2(0f, -top);
        }

        private void Open()
        {
            PlacePage();
            overlay.SetActive(true);
            Show(Page.Home);
        }

        private void Close()
        {
            practice.Stop();
            overlay.SetActive(false);
        }

        private void Show(Page next)
        {
            practice.Stop();
            page = next;
            // In the Dictionary any sign can be checked.
            bool inDictionary = next == Page.Dictionary || next == Page.Word;
            if (inDictionary && allSigns == null) allSigns = SignLibrary.Load().ToArray();
            practice.Vocabulary = inDictionary ? allSigns : null;

            homePage.SetActive(next == Page.Home);
            tutorialPage.SetActive(next == Page.Tutorial);
            dictionaryPage.SetActive(next == Page.Dictionary);
            wordPage.SetActive(next == Page.Word);
            backButton.gameObject.SetActive(next != Page.Home);

            switch (next)
            {
                case Page.Home:
                    title.text = "Settings";
                    RefreshName();
                    break;
                case Page.Tutorial:
                    title.text = "How to play";
                    tutorialPager.GoTo(0, true);
                    OnTutorialPage(0);
                    break;
                case Page.Dictionary:
                    title.text = "Dictionary";
                    signList.Show();
                    break;
                case Page.Word:
                    title.text = "Dictionary";
                    break;
            }
        }

        private void RefreshName()
        {
            string name = PlayerNames.Get();
            nameRow.Value.text = name;
            nameRow.SetGlyph(name.Substring(0, 1));
        }

        private void OnTutorialPage(int index) => tutorialCount.text = $"{index + 1} / {tutorialPager.Count}";

        private void OpenWord(string word)
        {
            Show(Page.Word);
            practice.Bind(wordCard, word);
        }
    }
}
