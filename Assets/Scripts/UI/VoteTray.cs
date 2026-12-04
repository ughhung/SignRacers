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
    /// The row of 5 slots above the word list: the words with the most votes right now.
    /// A slot is blue when you voted for that word. Tap one to vote for it (or remove your vote), like tapping its row.
    /// </summary>
    public class VoteTray : MonoBehaviour
    {
        [SerializeField] private Button[] slots;

        private int[] word;          // the word index shown in each slot (-1 = empty)
        private int[] lastVotes;
        private bool[] lastMine;
        private readonly List<int> leaders = new List<int>();

        private void Awake()
        {
            word = new int[slots.Length];
            lastVotes = new int[slots.Length];
            lastMine = new bool[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                word[i] = -1; lastVotes[i] = -2;
                int slot = i;
                slots[i].onClick.AddListener(() =>
                {
                    var local = PlayerVote.Local;
                    if (local != null && !local.IsDone && word[slot] >= 0) local.Toggle(word[slot]);
                });
            }
        }

        /// <summary>Shows the current leaders. voteCounts[w] is how many players voted for word w.</summary>
        public void Refresh(PlayerVote local, List<string> list, int[] voteCounts)
        {
            var skin = UiSkin.Resolve();

            leaders.Clear();
            for (int w = 0; w < voteCounts.Length; w++) if (voteCounts[w] > 0) leaders.Add(w);
            leaders.Sort((a, b) => voteCounts[a] != voteCounts[b] ? voteCounts[b].CompareTo(voteCounts[a]) : a.CompareTo(b));

            for (int i = 0; i < slots.Length; i++)
            {
                int w = i < leaders.Count ? leaders[i] : -1;
                if (w >= list.Count) w = -1;
                int votes = w >= 0 ? voteCounts[w] : 0;
                bool mine = w >= 0 && local.Has(w);
                slots[i].interactable = w >= 0 && !local.IsDone;
                if (w == word[i] && votes == lastVotes[i] && mine == lastMine[i]) continue;
                word[i] = w; lastVotes[i] = votes; lastMine[i] = mine;

                var image = slots[i].targetGraphic as Image;
                var label = slots[i].GetComponentInChildren<TMP_Text>(true);
                if (w >= 0)
                {
                    ChipRow.Style(slots[i], mine);
                    if (label != null) label.text = SignLibrary.Display(list[w]) + "\n" + votes;
                }
                else
                {
                    if (image != null) { if (skin.row != null) image.sprite = skin.row; image.color = new Color(1f, 1f, 1f, 0.35f); }
                    if (label != null) { label.text = "-"; label.color = new Color(skin.textColor.r, skin.textColor.g, skin.textColor.b, 0.45f); }
                }
            }
        }
    }
}
