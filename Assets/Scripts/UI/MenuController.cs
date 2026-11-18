using System.Collections.Generic;
using System.Linq;
using SignRacers.Core;
using SignRacers.Signs;
using SignRacers.Track;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// The main menu: Home (Solo / Multiplayer), the Solo word picker, and the Multiplayer
    /// screens (Quick play / Create game / Join game with a room code).
    /// The screens themselves are ordinary Unity UI objects (built by the editor tool
    /// "Sign Racers > Build Main Menu Scene"), so restyle them in the editor. This script
    /// only fills in the word buttons and reacts to taps.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        [Header("Scenes")]
        [Tooltip("Exact name of your race scene. It must be in the Build Profiles scene list.")]
        [SerializeField] private string raceSceneName = "Game";

        [Header("Panels")]
        [SerializeField] private GameObject homePanel;
        [SerializeField] private GameObject pickerPanel;
        [SerializeField] private GameObject multiplayerPanel;
        [SerializeField] private GameObject joinPanel;
        [Tooltip("Optional. The Browse public games screen.")]
        [SerializeField] private GameObject browsePanel;

        [Header("Home")]
        [Tooltip("Optional. Shows your name (for example Blue Fox). Tap it to get a new one. Add it with Sign Racers > Add Player Name To Menu.")]
        [SerializeField] private Button nameButton;
        [SerializeField] private Button soloButton;
        [SerializeField] private Button multiplayerButton;

        [Header("Word picker")]
        [Tooltip("Optional. Not needed now that the tray shows your picks.")]
        [SerializeField] private TMP_Text counterText;
        [Tooltip("The shared search box + chips + word list (the SignList prefab).")]
        [SerializeField] private SignListView signList;
        [SerializeField] private Button randomButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Button backButton;
        [Tooltip("Optional. The row of 5 slots above the list that shows your picks. Tap a filled slot to remove that word.")]
        [SerializeField] private Button[] traySlots;

        [Header("Multiplayer")]
        [Tooltip("Optional. Joins any open public room (or starts one). Add it with Sign Racers > Add Quick Play Button To Menu.")]
        [SerializeField] private Button quickPlayButton;
        [Tooltip("Optional. Opens the list of public rooms hosts have made. Add it with Sign Racers > Add Browse Games Screen To Menu.")]
        [SerializeField] private Button browseButton;
        [SerializeField] private Button createButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button multiplayerBackButton;

        [Header("Join")]
        [SerializeField] private TMP_InputField joinCodeField;
        [SerializeField] private Button joinConfirmButton;
        [SerializeField] private Button joinBackButton;
        [SerializeField] private TMP_Text joinErrorText;

        [Header("Browse")]
        [SerializeField] private PublicGameBrowser browser;
        [SerializeField] private Button browseBackButton;

        [Header("Solo track choice (built by Sign Racers > Add Track Panel To Menu)")]
        [SerializeField] private GameObject trackPanel;
        [Tooltip("The list the track buttons are added to.")]
        [SerializeField] private RectTransform trackListContent;
        [Tooltip("A hidden button that is copied once per track in the TrackCatalog.")]
        [SerializeField] private Button trackButtonTemplate;
        [SerializeField] private Button trackBackButton;
        [Tooltip("Swipeable track cards (built by Sign Racers > Add Track Cards To Track Panel). When set, they replace the button list.")]
        [SerializeField] private SoloTrackCards trackCards;

        [Header("Solo prompt mode (built by Sign Racers > Add Mode Cards To Menu)")]
        [Tooltip("The 'How do you want to play?' screen: Sign to Race / Tap to Race / Hybrid.")]
        [SerializeField] private GameObject modePanel;
        [SerializeField] private PromptModeCards modeCards;
        [SerializeField] private Button modeBackButton;

        private List<string> allSigns = new List<string>();
        private readonly List<string> selected = new List<string>();
        private readonly List<string> shownChosen = new List<string>(); // the words the list currently shows as picked
        private bool choosingRoomMode;   // the mode cards are open to pick the mode of a room being created (Multiplayer > Create), not for Solo

        private int Required => Mathf.Min(GameSession.SignsPerGame, allSigns.Count);

        private void Start()
        {
            allSigns = SignLibrary.Load();
            signList.SetWords(allSigns);
            signList.WordTapped += Toggle;

            // The picker always starts empty (0 picked); last picks are not restored.

            // Home
            if (nameButton != null)
            {
                RefreshName();
                nameButton.onClick.AddListener(() => { PlayerNames.Roll(); RefreshName(); });
            }
            BuildTrackList();
            if (trackBackButton != null) trackBackButton.onClick.AddListener(() => Show(HasModeChoice ? modePanel : homePanel));
            if (modeBackButton != null) modeBackButton.onClick.AddListener(() => Show(choosingRoomMode ? multiplayerPanel : homePanel));
            if (modeCards != null) modeCards.Chosen += () => { if (choosingRoomMode) CreateRoom(); else Show(AfterMode); };
            soloButton.onClick.AddListener(() => { choosingRoomMode = false; Show(HasModeChoice ? modePanel : AfterMode); });
            multiplayerButton.onClick.AddListener(() => Show(multiplayerPanel));

            // Word picker
            backButton.onClick.AddListener(() => Show(HasTrackChoice ? trackPanel : HasModeChoice ? modePanel : homePanel));
            randomButton.onClick.AddListener(FillRandom);
            startButton.onClick.AddListener(StartSolo);

            // Multiplayer
            if (quickPlayButton != null) quickPlayButton.onClick.AddListener(QuickPlay);
            if (browseButton != null) browseButton.onClick.AddListener(() => Show(browsePanel));
            if (browseBackButton != null) browseBackButton.onClick.AddListener(() => Show(multiplayerPanel));
            if (browser != null) browser.JoinRequested += OnBrowseJoin;
            createButton.onClick.AddListener(() => { choosingRoomMode = HasModeChoice; if (choosingRoomMode) Show(modePanel); else CreateRoom(); });
            joinButton.onClick.AddListener(() => { ClearJoinForm(); Show(joinPanel); });
            multiplayerBackButton.onClick.AddListener(() => Show(homePanel));

            // Join
            joinCodeField.onValueChanged.AddListener(OnCodeChanged);
            joinConfirmButton.onClick.AddListener(JoinRoom);
            joinBackButton.onClick.AddListener(() => Show(multiplayerPanel));

            Refresh();
            Show(homePanel);

            // Coming back after a failed join: show why, on the join screen.
            string error = GameSession.ConsumeError();
            if (!string.IsNullOrEmpty(error))
            {
                ClearJoinForm();
                Show(joinPanel);
                joinErrorText.text = error;
            }
        }

        private void RefreshName()
        {
            var label = nameButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = PlayerNames.Get() + "  (tap to change)";
        }

        /// <summary>True while the home screen (Solo / Multiplayer) is showing. The Settings button uses it.</summary>
        public bool IsHomeShown => homePanel != null && homePanel.activeSelf;

        private void Show(GameObject panel)
        {
            homePanel.SetActive(panel == homePanel);
            pickerPanel.SetActive(panel == pickerPanel);
            multiplayerPanel.SetActive(panel == multiplayerPanel);
            joinPanel.SetActive(panel == joinPanel);
            if (browsePanel != null) browsePanel.SetActive(panel == browsePanel);
            if (trackPanel != null) trackPanel.SetActive(panel == trackPanel);
            if (modePanel != null) modePanel.SetActive(panel == modePanel);
        }

        /// <summary>True when the mode screen exists (Sign / Tap / Hybrid choice).</summary>
        private bool HasModeChoice => modePanel != null && modeCards != null;

        /// <summary>The screen after the mode choice: the track cards if there is a track choice, otherwise the word picker.</summary>
        private GameObject AfterMode => HasTrackChoice ? trackPanel : pickerPanel;

        // ---------------- Solo track choice ----------------

        /// <summary>True when there is a track screen and more than one track to choose from. Otherwise Solo goes straight to the words.</summary>
        private bool HasTrackChoice => trackPanel != null && (trackCards != null || trackButtonTemplate != null) && TrackCatalog.Count > 1;

        private void BuildTrackList()
        {
            SoloTrackChoice.TrackId = TrackCatalog.Wrap(SoloTrackChoice.TrackId);
            if (trackCards != null)
            {
                trackCards.Chosen += () => Show(pickerPanel);
                return;
            }
            if (trackButtonTemplate == null) return;
            trackButtonTemplate.gameObject.SetActive(false);

            SoloTrackChoice.TrackId = TrackCatalog.Wrap(SoloTrackChoice.TrackId);
            for (int i = 0; i < TrackCatalog.Count; i++)
            {
                Button button = Instantiate(trackButtonTemplate, trackListContent != null ? trackListContent : trackButtonTemplate.transform.parent);
                button.gameObject.SetActive(true);
                button.name = "Track_" + TrackCatalog.DisplayName(i);

                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = TrackCatalog.DisplayName(i);

                int id = i;
                button.onClick.AddListener(() =>
                {
                    SoloTrackChoice.TrackId = id;
                    Show(pickerPanel);
                });
            }
        }

        // ---------------- Solo word picker ----------------

        private void Toggle(string word)
        {
            if (selected.Contains(word)) selected.Remove(word);
            else if (selected.Count < Required) selected.Add(word);
            Refresh();
        }

        /// <summary>Keeps the player's picks and fills the remaining slots at random.</summary>
        private void FillRandom()
        {
            var pool = allSigns.Where(w => !selected.Contains(w)).OrderBy(_ => Random.value).ToList();
            foreach (string word in pool)
            {
                if (selected.Count >= Required) break;
                selected.Add(word);
            }
            Refresh();
        }

        private void Refresh()
        {
            // Only the words whose picked state changed are touched.
            foreach (string word in shownChosen) if (!selected.Contains(word)) signList.SetChosen(word, false);
            foreach (string word in selected) signList.SetChosen(word, true);
            shownChosen.Clear();
            shownChosen.AddRange(selected);

            RefreshTray(UiSkin.Resolve());
            if (counterText != null) counterText.text = $"{selected.Count} / {Required} picked";
            startButton.interactable = Required > 0 && selected.Count == Required;
        }

        private void RefreshTray(UiSkin skin)
        {
            if (traySlots == null) return;
            for (int i = 0; i < traySlots.Length; i++)
            {
                var slot = traySlots[i];
                if (slot == null) continue;
                slot.gameObject.SetActive(i < Required);
                bool filled = i < selected.Count;
                var image = slot.targetGraphic as Image;
                var label = slot.GetComponentInChildren<TMP_Text>(true);
                slot.onClick.RemoveAllListeners();
                slot.interactable = filled;
                if (filled)
                {
                    string word = selected[i];
                    slot.onClick.AddListener(() => Toggle(word));
                    if (image != null) { if (skin.rowChosen != null) image.sprite = skin.rowChosen; image.color = skin.RowChosenColor; }
                    if (label != null) { label.text = SignLibrary.Display(word); label.color = Color.white; }
                }
                else
                {
                    if (image != null) { if (skin.row != null) image.sprite = skin.row; image.color = new Color(1f, 1f, 1f, 0.35f); }
                    if (label != null) { label.text = "empty"; label.color = new Color(skin.textColor.r, skin.textColor.g, skin.textColor.b, 0.45f); }
                }
            }
        }

        private void StartSolo()
        {
            GameSession.Mode = SessionMode.Solo;
            GameSession.IsCreatingRoom = false;
            GameSession.IsPublic = false;
            GameSession.RoomCode = "";
            GameSession.SelectedSigns = selected.ToArray();
            GameSession.SaveLastPicks(selected);
            LaunchRace();
        }

        // ---------------- Multiplayer ----------------

        /// <summary>Join any open public room, or start one if none is open. No room code.</summary>
        private void QuickPlay()
        {
            GameSession.Mode = SessionMode.Multiplayer;
            GameSession.IsCreatingRoom = false;
            GameSession.IsPublic = true;
            GameSession.RoomCode = "";
            GameSession.SelectedSigns = null; // the words come from the room's vote
            LaunchRace();
        }

        private void CreateRoom()
        {
            GameSession.Mode = SessionMode.Multiplayer;
            GameSession.IsCreatingRoom = true;
            GameSession.IsPublic = false;
            GameSession.RoomCode = GameSession.GenerateRoomCode();
            GameSession.SelectedSigns = null; // multiplayer words come from voting
            LaunchRace();
        }

        private void JoinRoom()
        {
            string code = GameSession.CleanCode(joinCodeField.text);
            if (code.Length != GameSession.RoomCodeLength) return;

            GameSession.Mode = SessionMode.Multiplayer;
            GameSession.IsCreatingRoom = false;
            GameSession.IsPublic = false;
            GameSession.RoomCode = code;
            GameSession.SelectedSigns = null;
            LaunchRace();
        }

        /// <summary>A row in the Browse list was tapped: leave the room list, then join that room by its code.</summary>
        private async void OnBrowseJoin(string roomName)
        {
            string code = GameSession.CleanCode(roomName);
            if (code.Length != GameSession.RoomCodeLength) return;

            if (browser != null) await browser.StopAsync();

            GameSession.Mode = SessionMode.Multiplayer;
            GameSession.IsCreatingRoom = false;
            GameSession.IsPublic = false;
            GameSession.RoomCode = code;
            GameSession.SelectedSigns = null;
            LaunchRace();
        }

        private void OnCodeChanged(string raw)
        {
            string cleaned = GameSession.CleanCode(raw);
            if (cleaned != raw) joinCodeField.SetTextWithoutNotify(cleaned);
            joinConfirmButton.interactable = cleaned.Length == GameSession.RoomCodeLength;
            joinErrorText.text = "";
        }

        private void ClearJoinForm()
        {
            joinCodeField.SetTextWithoutNotify("");
            joinConfirmButton.interactable = false;
            joinErrorText.text = "";
        }

        private void LaunchRace()
        {
            // An online room's mode is the host's pick from Create Game. Quick Play and Join do not choose (a Quick Play room that this player starts is Sign);
            // a joiner's own value is replaced by the room's as soon as the RaceManager tells it (PromptModeChoice.Apply).
            if (GameSession.Mode != SessionMode.Solo && !(GameSession.IsCreatingRoom && choosingRoomMode)) PromptModeChoice.Mode = PromptMode.Sign;
            PromptModeChoice.Known = GameSession.Mode == SessionMode.Solo;
            GameSession.StartedFromMenu = true;
            SceneManager.LoadScene(raceSceneName);
        }
    }
}
