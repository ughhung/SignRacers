using System.Collections.Generic;
using SignRacers.Core;
using SignRacers.Kart;
using SignRacers.Race;
using SignRacers.Track;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// The online lobby screen, on a prefab (LobbyCanvas). Shows while the room is in the Lobby state:
    /// a room card (the code, tap it to copy, and the four player slots), the maps as a list of rows, and START (host only) and LEAVE.
    /// Private room: only the host can pick the map (tap a row); everyone else sees the highlighted row follow the host.
    /// Quick Play (public) room: there is no code and no START. Everyone taps a row to VOTE (votes are shown on the rows),
    /// and the room starts by itself on a timer once enough players are in.
    /// Build the prefab with Sign Racers > Build Lobby Prefab.
    /// Optional map pictures: put a Sprite named exactly like the track scene (e.g. Track_Hand) in Assets/Resources/TrackThumbs/.
    /// </summary>
    public class LobbyView : MonoBehaviour
    {
        private static readonly Color[] AvatarColors =
        {
            new Color(0.88f, 0.38f, 0.31f), new Color(0.17f, 0.47f, 0.72f), new Color(0.89f, 0.61f, 0.18f), new Color(0.35f, 0.64f, 0.38f),
        };

        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text codeLabel;
        [SerializeField] private TMP_Text codeText;
        [SerializeField] private Button copyButton;
        [SerializeField] private Button visibilityButton;
        [SerializeField] private TMP_Text visibilityLabel;

        [Header("Players (four slots)")]
        [SerializeField] private Image[] playerRows = new Image[4];
        [SerializeField] private Image[] playerAvatars = new Image[4];
        [SerializeField] private TMP_Text[] playerInitials = new TMP_Text[4];
        [SerializeField] private TMP_Text[] playerNames = new TMP_Text[4];
        [SerializeField] private GameObject[] playerHostTags = new GameObject[4];

        [Header("Maps")]
        [SerializeField] private TMP_Text mapLabel;
        [Tooltip("The scroll view's content: a Vertical Layout Group the map rows are added to.")]
        [SerializeField] private RectTransform listContent;
        [Tooltip("A hidden row copied once per track. Its Image is the frame; inside it are PictureBox/Picture, Name, Sub and Check.")]
        [SerializeField] private Button rowTemplate;

        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button leaveButton;

        private float copiedAt = -100f;
        private readonly List<KartPathFollower> karts = new List<KartPathFollower>();
        private Image[] frames;
        private TMP_Text[] subs;
        private GameObject[] checks;
        private TMP_Text[][] rowTexts;   // every text on each row, white on the chosen row
        private int[] voteCounts;

        private void Awake()
        {
            RaceHudView.EnsureEventSystem();
            copyButton.onClick.AddListener(() =>
            {
                GUIUtility.systemCopyBuffer = GameSession.RoomCode;
                copiedAt = Time.time;
            });
            visibilityButton.onClick.AddListener(() =>
            {
                var r = RaceManager.Instance;
                if (r != null) r.SetOpenToPublic(!r.OpenToPublic);
            });
            startButton.onClick.AddListener(() => RaceManager.Instance?.StartFromLobby());
            leaveButton.onClick.AddListener(() =>
            {
                var bootstrap = FindFirstObjectByType<GameBootstrap>();
                if (bootstrap != null) bootstrap.ReturnToMenu();
            });
            rowTemplate.gameObject.SetActive(false);
            Show(false);
        }

        private void Show(bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }

        private static int PlayerId(KartPathFollower kart) =>
            kart.Object != null && kart.Object.IsValid ? kart.Object.InputAuthority.PlayerId : 0;

        // One row per track in the TrackCatalog, copied from the hidden template.
        private void BuildRows()
        {
            int count = TrackCatalog.Count;
            frames = new Image[count];
            subs = new TMP_Text[count];
            checks = new GameObject[count];
            rowTexts = new TMP_Text[count][];
            voteCounts = new int[count];
            for (int i = 0; i < count; i++)
            {
                var row = Instantiate(rowTemplate, listContent);
                row.gameObject.SetActive(true);
                frames[i] = (Image)row.targetGraphic;
                subs[i] = row.transform.Find("Sub").GetComponent<TMP_Text>();
                checks[i] = row.transform.Find("Check").gameObject;
                rowTexts[i] = row.GetComponentsInChildren<TMP_Text>(true);
                row.transform.Find("Name").GetComponent<TMP_Text>().text = TrackCatalog.DisplayName(i);

                var thumb = Resources.Load<Sprite>("TrackThumbs/" + TrackCatalog.SceneName(i));
                if (thumb != null)
                {
                    var picture = row.transform.Find("PictureBox/Picture").GetComponent<Image>();
                    picture.sprite = thumb;
                    picture.color = Color.white;
                    picture.GetComponent<AspectRatioFitter>().aspectRatio = thumb.rect.width / thumb.rect.height;   // fills the box and crops, never stretches
                }

                int id = i;
                row.onClick.AddListener(() => OnRowTapped(id));
            }
        }

        /// <summary>Private room: the host picks the map. Quick Play: a tap is my vote for that map.</summary>
        private void OnRowTapped(int id)
        {
            var race = RaceManager.Instance;
            if (race == null) return;
            if (race.IsPublicRoom) PlayerVote.Local?.SetTrackVote(id);
            else if (race.HasStateAuthority) race.ChangeTrack(id - race.TrackId);
        }

        private void Update()
        {
            var race = RaceManager.Instance;
            bool show = race != null && race.State == RaceState.Lobby && !race.IsSolo;
            Show(show);
            if (!show) return;

            bool host = race.HasStateAuthority;
            bool isPublic = race.IsPublicRoom;

            codeLabel.text = isPublic ? "QUICK PLAY" : "ROOM CODE  -  TAP TO COPY";
            codeText.text = isPublic ? "PUBLIC" : Time.time - copiedAt < 2f ? "COPIED!" : GameSession.RoomCode;
            copyButton.interactable = !isPublic;
            // Host of a code room can open it to Quick Play players (or hide it again).
            visibilityButton.gameObject.SetActive(host && !isPublic);
            visibilityLabel.text = race.OpenToPublic ? "PUBLIC" : "PRIVATE";

            ShowPlayers(race);
            ShowRows(race, isPublic);

            startButton.gameObject.SetActive(host && !isPublic);
            startButton.interactable = race.TrackReady;

            string status;
            if (!race.TrackReady) status = "loading track...";
            else if (isPublic)
                status = race.LobbyCountdownRunning
                    ? $"Race starts in {Mathf.CeilToInt(race.LobbySecondsLeft)}..."
                    : $"Waiting for players...  ({karts.Count}/{race.PublicMinPlayers})";
            else status = host ? "" : "waiting for the host to start...";
            if (statusText.text != status) statusText.text = status;
        }

        private void ShowPlayers(RaceManager race)
        {
            karts.Clear();
            karts.AddRange(KartPathFollower.All);
            karts.Sort((a, b) => PlayerId(a).CompareTo(PlayerId(b)));
            var skin = UiSkin.Resolve();
            for (int i = 0; i < playerNames.Length; i++)
            {
                bool used = i < karts.Count;
                playerRows[i].color = !used ? new Color(1f, 1f, 1f, 0.45f) : karts[i].HasStateAuthority ? new Color(0.75f, 0.9f, 1f) : Color.white;   // my own row is tinted
                playerAvatars[i].color = used ? AvatarColors[PlayerId(karts[i]) % AvatarColors.Length] : new Color(0.56f, 0.54f, 0.66f);
                playerNames[i].color = used ? skin.textColor : new Color(0.56f, 0.54f, 0.66f);
                if (!used)
                {
                    playerNames[i].text = "Waiting...";
                    playerInitials[i].text = "";
                    playerHostTags[i].SetActive(false);
                    continue;
                }
                string label = PlayerVote.NameOf(karts[i].Object.InputAuthority);
                if (string.IsNullOrEmpty(label)) label = $"Player {PlayerId(karts[i])}";
                playerNames[i].text = label;
                playerInitials[i].text = label.Substring(0, 1).ToUpperInvariant();
                // The host is whoever owns the race manager.
                playerHostTags[i].SetActive(race.Object != null && race.Object.IsValid && karts[i].Object.InputAuthority == race.Object.StateAuthority);
            }
        }

        private void ShowRows(RaceManager race, bool isPublic)
        {
            if (frames == null) BuildRows();
            mapLabel.text = isPublic ? "TAP A MAP TO VOTE" : "MAP";

            System.Array.Clear(voteCounts, 0, voteCounts.Length);
            if (isPublic)
                foreach (var vote in PlayerVote.All)
                {
                    int track = vote.TrackVote - 1;
                    if (track >= 0 && track < voteCounts.Length) voteCounts[track]++;
                }
            int mine = isPublic && PlayerVote.Local != null ? PlayerVote.Local.TrackVote - 1 : -1;
            // Private: the host's pick. Quick Play: my own vote, or the leading map until I vote.
            int chosen = mine >= 0 ? mine : race.TrackId;

            var skin = UiSkin.Resolve();
            for (int i = 0; i < frames.Length; i++)
            {
                bool on = i == chosen;
                var sprite = on && skin.rowChosen != null ? skin.rowChosen : skin.row;
                if (sprite != null) frames[i].sprite = sprite;
                frames[i].color = on ? skin.RowChosenColor : skin.RowColor;
                checks[i].SetActive(on);
                foreach (var text in rowTexts[i]) text.color = on ? Color.white : skin.textColor;

                string sub = $"Track {i + 1} of {frames.Length}";
                if (i == mine) sub = voteCounts[i] > 1 ? $"Your vote  -  {voteCounts[i]} votes" : "Your vote";
                else if (voteCounts[i] > 0) sub = voteCounts[i] == 1 ? "1 vote" : voteCounts[i] + " votes";
                if (subs[i].text != sub) subs[i].text = sub;
            }
        }
    }
}
