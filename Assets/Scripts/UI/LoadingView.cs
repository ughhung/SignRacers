using SignRacers.Core;
using SignRacers.Race;
using SignRacers.Track;
using TMPro;
using UnityEngine;

namespace SignRacers.UI
{
    /// <summary>
    /// A solid cover shown while the Game scene gets ready: connecting to the room (online), starting the
    /// race manager, and loading the track. It fades out once the race manager exists and the track is loaded,
    /// so the player never sees the bare track. A track change in the lobby is not covered: the old track stays until the new one is ready.
    /// Build the prefab with Sign Racers > Build Loading Prefab.
    /// </summary>
    public class LoadingView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private float fadeSpeed = 4f;

        private string lastStatus = "", lastDetail = "";

        private void Awake()
        {
            if (group != null) { group.alpha = 1f; group.blocksRaycasts = true; group.interactable = false; }
        }

        private void Update()
        {
            var race = RaceManager.Instance;
            bool leaving = GameBootstrap.IsLeaving;
            // In the lobby a track change keeps the old track on screen until the new one is ready, so only the very first load needs the cover.
            bool loading = leaving || race == null || TrackLoader.LoadedName == null || (!race.TrackReady && race.State != RaceState.Lobby);

            if (group != null)
            {
                // Leaving covers the screen at once, so the track never shows while the room closes.
                if (leaving) group.alpha = 1f;
                else group.alpha = Mathf.MoveTowards(group.alpha, loading ? 1f : 0f, Time.unscaledDeltaTime * fadeSpeed);
                group.blocksRaycasts = group.alpha > 0.01f;
            }
            if (!loading) return;

            bool online = GameSession.Mode == SessionMode.Multiplayer;
            int dots = (int)(Time.unscaledTime * 2f) % 4;
            string word = leaving ? "Leaving"
                        : race == null && online ? (GameSession.IsPublic ? "Finding a game" : "Connecting")
                        : "Loading";
            string status = word + new string('.', dots);
            string detail = leaving ? ""
                          : race == null ? (online && !GameSession.IsPublic ? "Room " + GameSession.RoomCode : "")
                          : "Loading the track";

            if (statusText != null && status != lastStatus) { statusText.text = status; lastStatus = status; }
            if (detailText != null && detail != lastDetail) { detailText.text = detail; lastDetail = detail; }
        }
    }
}

