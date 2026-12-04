using System.Collections.Generic;
using SignRacers.Core;
using SignRacers.Race;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SignRacers.Signs;

namespace SignRacers.UI
{
    /// <summary>
    /// The word vote screen (VoteScreen prefab): tap words to choose up to 5 (live vote counts in the tray), then DONE VOTING.
    /// Build the prefab with Sign Racers > Build Vote Screen Prefab. The review minute is ReviewView.
    /// </summary>
    public class VoteView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [Tooltip("The SafeArea object: switched off while this screen is hidden.")]
        [SerializeField] private GameObject content;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button doneButton;
        [SerializeField] private TMP_Text doneLabel;
        [Tooltip("The shared search box + chips + word list (the SignList prefab).")]
        [SerializeField] private SignListView signList;
        [Tooltip("Optional. The row of 5 slots above the list that shows the top-voted words.")]
        [SerializeField] private VoteTray tray;

        private List<string> words;
        private Dictionary<string, int> indexOf;
        private bool[] chosenShown;     // which words the list currently shows as picked
        private int[] voteCounts = new int[0];
        private bool listBuilt;
        private bool wasShown;

        private List<string> Words => words ??= SignLibrary.Load();

        private void Awake()
        {
            RaceHudView.EnsureEventSystem();
            if (doneButton != null) doneButton.onClick.AddListener(() => PlayerVote.Local?.SubmitDone());
            ScreenUtil.Show(group, content, false);
        }

        private void Update()
        {
            var race = RaceManager.Instance;
            bool voting = race != null && race.State == RaceState.Voting;
            ScreenUtil.Show(group, content, voting);
            if (voting && !wasShown && listBuilt) signList.ClearFilters(); // a new vote starts with the whole list showing
            wasShown = voting;
            if (!voting) return;

            var local = PlayerVote.Local;
            if (local == null) { ScreenUtil.SetText(infoText, "Add the PlayerVote component to your kart prefab."); return; }
            UpdateVoting(race, local);
        }

        private void BuildList()
        {
            if (listBuilt) return;
            listBuilt = true;
            var list = Words;
            indexOf = new Dictionary<string, int>(list.Count);
            for (int i = 0; i < list.Count; i++) indexOf[list[i]] = i;
            chosenShown = new bool[list.Count];
            signList.SetWords(list);
            signList.WordTapped += word => PlayerVote.Local?.Toggle(indexOf[word]);
        }

        private void UpdateVoting(RaceManager race, PlayerVote local)
        {
            BuildList();
            var list = Words;


            if (voteCounts.Length != list.Count) voteCounts = new int[list.Count];
            System.Array.Clear(voteCounts, 0, voteCounts.Length);
            int done = 0;
            foreach (var voter in PlayerVote.All)
            {
                if (voter.IsDone) done++;
                for (int i = 0; i < voter.ChoiceCount; i++)
                {
                    int word = voter.GetChoice(i);
                    if (word >= 0 && word < voteCounts.Length) voteCounts[word]++;
                }
            }

            for (int i = 0; i < chosenShown.Length; i++)
            {
                bool chosen = local.Has(i);
                if (chosen == chosenShown[i]) continue;
                chosenShown[i] = chosen;
                signList.SetChosen(list[i], chosen);
            }
            signList.SetInteractable(!local.IsDone);

            if (tray != null) tray.Refresh(local, list, voteCounts);

            // One line when the StatusText object is switched off in the Hierarchy, two separate texts otherwise.
            bool oneLine = statusText == null || !statusText.gameObject.activeSelf;
            string timer = race.HasPhaseTimer ? ScreenUtil.FormatTime(race.PhaseSecondsLeft) + "      " : "";
            string picked = $"You picked {local.ChoiceCount} / {PlayerVote.MaxChoices}";
            string status = local.IsDone
                ? (oneLine ? $"Waiting...  ({done}/{PlayerVote.All.Count} done)" : $"Waiting for the others...  ({done}/{PlayerVote.All.Count} done)")
                : $"{done}/{PlayerVote.All.Count} done";
            ScreenUtil.SetText(infoText, timer + picked + (oneLine ? "      " + status : ""));
            if (!oneLine) ScreenUtil.SetText(statusText, status);
            if (doneButton != null) doneButton.interactable = !local.IsDone;
            ScreenUtil.SetText(doneLabel, local.IsDone ? "DONE" : "DONE VOTING");
        }
    }
}
