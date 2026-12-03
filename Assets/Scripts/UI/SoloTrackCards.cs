using System;
using SignRacers.Core;
using SignRacers.Track;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// The Solo "Pick a track" screen as a list of rows like the game mode screen: one row (small picture on the left, name on the right) per track in the TrackCatalog.
    /// Tap a row to choose it (it takes the chosen look), then tap CHOOSE to go on. The track is kept in SoloTrackChoice.
    /// The rows are made from a hidden template when the screen first opens, so a track added to the TrackCatalog gets its row by itself;
    /// the list scrolls when there are more rows than fit. Built by Sign Racers > Use Track Rows In Menu.
    /// The template's parts are found by name (PictureBox/Picture and Name), so keep those names if you edit the template.
    /// Optional pictures: a Sprite named exactly like the track scene (for example Track_Hand) in Assets/Resources/TrackThumbs/.
    /// </summary>
    public class SoloTrackCards : MonoBehaviour
    {
        [Tooltip("The scroll view's content: a Vertical Layout Group the rows are added to.")]
        [SerializeField] private RectTransform listContent;
        [Tooltip("A hidden row copied once per track. Its Image is the frame; inside it are PictureBox/Picture and Name (the name text).")]
        [SerializeField] private Button rowTemplate;
        [SerializeField] private Button chooseButton;

        /// <summary>Raised when the player taps CHOOSE.</summary>
        public event Action Chosen;

        private Image[] frames;   // each row's frame and name, recoloured when chosen
        private TMP_Text[] names;

        private void Awake()
        {
            chooseButton.onClick.AddListener(() => Chosen?.Invoke());
            rowTemplate.gameObject.SetActive(false);
        }

        // Runs every time the screen is shown, so it opens on the track chosen last time.
        private void OnEnable()
        {
            if (frames == null) Build();
            Select(SoloTrackChoice.TrackId);
        }

        private void Build()
        {
            frames = new Image[TrackCatalog.Count];
            names = new TMP_Text[TrackCatalog.Count];
            for (int i = 0; i < frames.Length; i++)
            {
                var row = Instantiate(rowTemplate, listContent);
                row.gameObject.SetActive(true);
                frames[i] = (Image)row.targetGraphic;
                names[i] = row.transform.Find("Name").GetComponent<TMP_Text>();
                names[i].text = TrackCatalog.DisplayName(i);

                var thumb = Resources.Load<Sprite>("TrackThumbs/" + TrackCatalog.SceneName(i));
                if (thumb != null)
                {
                    var picture = row.transform.Find("PictureBox/Picture").GetComponent<Image>();
                    picture.sprite = thumb;
                    picture.color = Color.white;
                    picture.GetComponent<AspectRatioFitter>().aspectRatio = thumb.rect.width / thumb.rect.height;   // fills the box and crops, never stretches
                }

                int id = i;
                row.onClick.AddListener(() => Select(id));
            }
        }

        private void Select(int id)
        {
            id = TrackCatalog.Wrap(id);
            SoloTrackChoice.TrackId = id;

            var skin = UiSkin.Resolve();
            for (int i = 0; i < frames.Length; i++)
            {
                bool on = i == id;
                var sprite = on && skin.rowChosen != null ? skin.rowChosen : skin.row;
                if (sprite != null) frames[i].sprite = sprite;
                frames[i].color = on ? skin.RowChosenColor : skin.RowColor;
                names[i].color = on ? Color.white : skin.textColor;
            }
        }
    }
}
