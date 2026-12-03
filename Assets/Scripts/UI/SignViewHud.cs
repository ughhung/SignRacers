using SignRacers.Core;
using SignRacers.Kart;
using SignRacers.Signs;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// The signing screen on the Race HUD prefab. When you tap a power-up a separate camera box grows out of the map box's corner
    /// and fades in over the map, and the word you must sign appears in the
    /// middle, grayed out, with a timer bar under it. A correct sign fills the word with color;
    /// a wrong one (or a timeout) shakes it red. The camera box then shrinks back to the map.
    /// Tap prompts (see PromptMode) look different: a separate video box (TapVideoBox) grows out of the map the same way and plays a video
    /// of the hidden sign, the panel asks "WHICH SIGN?", and one button per word appears under it. The right button turns green, a wrong tap
    /// turns red, and the panel then shows the real word. The camera is not used.
    /// It only reads state from AslPowerupSignSource; it never decides anything (a button tap is passed on as Answer(index)).
    /// </summary>
    public class SignViewHud : MonoBehaviour
    {
        private const float ResultHoldSeconds = 1.1f;   // how long the result stays up before going back to the map
        private const float FillSeconds = 0.35f;        // correct: word fills with color
        private const float ShakeSeconds = 0.5f;        // wrong: word shakes
        private const float FlashSeconds = 0.5f;        // colored flash over the camera


        [Header("Map and camera box (top left)")]
        [Tooltip("The map box. It never changes size; the camera box and the Tap video box grow out of its corner.")]
        [SerializeField] private RectTransform box;
        [SerializeField] private CanvasGroup mapContent;
        [Tooltip("The camera box: a separate object next to the map box (not inside it). Move and resize it by hand; it grows to the size you give it in the prefab.")]
        [SerializeField] private CanvasGroup cameraArea;
        [SerializeField] private Image cameraFlash;

        [SerializeField] private float transitionSeconds = 0.25f;

        [Header("Word and timer (center)")]
        [Tooltip("Optional. Leave empty to use Resources/UiTheme (create it with Sign Racers > Create UI Theme). " +
                 "Colours for the word, timer and flash are set there. If the Fill text has Color Gradient ticked, " +
                 "its gradient is shown instead of the correct colour.")]
        [SerializeField] private UiTheme theme;
        [SerializeField] private CanvasGroup signPanel;
        [SerializeField] private RectTransform wordRoot;
        [SerializeField] private TMP_Text ghostText;
        [SerializeField] private TMP_Text fillText;
        [SerializeField] private RectMask2D fillMask;
        [SerializeField] private RectTransform timerFill;
        [SerializeField] private Image timerFillImage;
        [SerializeField] private GameObject hint;

        [Header("Tap video (Tap prompts)")]
        [Tooltip("The box that shows the sign video during a Tap prompt. Added by Sign Racers > Add Tap Answers To HUD; move and resize it by hand.")]
        [SerializeField] private CanvasGroup tapVideoBox;
        [Tooltip("The area inside that box the video fills.")]
        [SerializeField] private RectTransform tapVideoSlot;

        [Header("Tap answers (Tap prompts)")]
        [Tooltip("The panel holding the word buttons. Added by Sign Racers > Add Tap Answers To HUD.")]
        [SerializeField] private CanvasGroup answerPanel;
        [Tooltip("One button per word of the race. Buttons beyond the number of words stay hidden.")]
        [SerializeField] private Button[] answerButtons = new Button[0];

        private KartPathFollower kart;
        private AslPowerupSignSource signs;
        private Vector2 mapSize;
        private float cameraT;
        private float tapT;           // the same 0..1 animation for the Tap video box
        private RectTransform cameraRect;
        private Vector2 cameraTargetSize; // the size you gave the camera box in the prefab: where its grow animation ends
        private RectTransform tapRect;
        private Vector2 tapTargetSize; // the size you gave TapVideoBox in the prefab: where its grow animation ends
        private string shownWord = "";
        private float lastTimer;
        private bool latched;          // a result has been shown and the panel is still on screen
        private bool latchedCorrect;
        private float wordWidth;       // cached text width, measured only when the word changes
        private int tagLength;         // characters of the small progress tag (Magnet 1/3) that don't count towards the word's size

        private TMP_Text[] answerLabels;
        private Image[] answerImages;
        private Color[] answerBase;    // each button's own colour, restored after a result tint
        private string[] answerWords;   // the word each button currently shows, so labels are only rewritten when they change
        private int videoPrompt = -1;  // the prompt whose video is playing (AslPowerupSignSource.PromptCount), or -1

        private void Awake()
        {
            if (box != null) mapSize = box.sizeDelta;
            if (cameraArea != null)
            {
                cameraRect = (RectTransform)cameraArea.transform;
                cameraTargetSize = cameraRect.sizeDelta;   // the box grows from the map's size to this
                cameraRect.sizeDelta = mapSize;
                cameraArea.blocksRaycasts = false;
            }
            if (tapVideoBox != null)
            {
                tapRect = (RectTransform)tapVideoBox.transform;
                tapTargetSize = tapRect.sizeDelta;   // the box grows from the map's size to this
                tapRect.sizeDelta = mapSize;
            }
            WireAnswers();
        }

        private void WireAnswers()
        {
            int count = answerButtons.Length;
            answerLabels = new TMP_Text[count];
            answerImages = new Image[count];
            answerBase = new Color[count];
            answerWords = new string[count];
            for (int i = 0; i < count; i++)
            {
                int index = i;
                answerLabels[i] = answerButtons[i].GetComponentInChildren<TMP_Text>(true);
                answerImages[i] = answerButtons[i].targetGraphic as Image;
                answerBase[i] = answerImages[i] != null ? answerImages[i].color : Color.white;
                answerButtons[i].onClick.AddListener(() => { if (signs != null) signs.Answer(index); });
            }
            if (answerPanel != null) { answerPanel.alpha = 0f; answerPanel.blocksRaycasts = false; answerPanel.interactable = false; }
        }

        private UiTheme Th => UiTheme.Resolve(theme);
        private Color correctColor => Th.correct;
        private Color wrongColor => Th.wrong;
        private Color ghostColor => Th.ghost;

        private void Update()
        {
            FindLocalKart();
            if (signs == null || box == null) return;

            bool signing = signs.IsSigning;
            float since = Time.time - signs.LastResultTime;
            bool showingResult = !signing && signs.LastResult != PromptResult.None && since < ResultHoldSeconds;
            bool cameraMode = signing || showingResult;

            if (signing) latched = false;
            else if (showingResult) { latched = true; latchedCorrect = signs.LastResult == PromptResult.Correct; }

            bool tap = signs.Kind == PromptKind.Tap;

            if (signing)
            {
                // A Tap prompt hides the word (the video is the question). A Sign prompt shows it.
                shownWord = tap ? "WHICH SIGN?" : string.IsNullOrEmpty(signs.Word) ? "" : signs.Word.ToUpperInvariant();
                tagLength = 0;
                if (signs.StreakNeeded > 1 && shownWord.Length > 0)
                {
                    string tag = "  <size=35%>" + (signs.StreakDone + 1) + "/" + signs.StreakNeeded + "</size>";
                    shownWord += tag;
                    tagLength = tag.Length - 2;
                }
                lastTimer = signs.TimeLeft01;
            }
            else if (showingResult && tap)
            {
                // After a Tap answer the panel shows the real word, so a miss teaches it.
                shownWord = string.IsNullOrEmpty(signs.LastWord) ? "" : signs.LastWord.ToUpperInvariant();
                tagLength = 0;
            }

            UpdateBox(cameraMode, showingResult, since, tap);
            UpdateWord(cameraMode, signing, showingResult, since);
            UpdateVideo(signing, showingResult, tap);
            UpdateAnswers(cameraMode, signing, showingResult, tap);
        }

        // ---------- Tap prompts: the video and the word buttons ----------

        /// <summary>Plays the clip in the Tap video box for each new Tap prompt, keeps it up while the result shows, and gives the video player back after that
        /// (or as soon as a Sign prompt starts).</summary>
        private void UpdateVideo(bool signing, bool showingResult, bool tap)
        {
            var toolkit = SignToolkit.Instance;
            if (toolkit == null || tapVideoSlot == null) return;

            if (signing && tap)
            {
                if (signs.PromptCount != videoPrompt)
                {
                    videoPrompt = signs.PromptCount;
                    toolkit.PlayVideoIn(tapVideoSlot, signs.Word);
                }
                else toolkit.RefitVideo(tapVideoSlot);   // the clip's own size is only known a few frames after it starts
            }
            else if (videoPrompt != -1)
            {
                if (tap && showingResult) toolkit.RefitVideo(tapVideoSlot);   // the clip stays up while the result shows
                else
                {
                    videoPrompt = -1;
                    toolkit.StopVideo(tapVideoSlot);
                }
            }
        }

        private void UpdateAnswers(bool cameraMode, bool signing, bool showingResult, bool tap)
        {
            if (answerPanel == null) return;

            answerPanel.alpha = Mathf.MoveTowards(answerPanel.alpha, cameraMode && tap ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            bool live = signing && tap;
            answerPanel.blocksRaycasts = live;
            answerPanel.interactable = live;
            if (answerPanel.alpha <= 0.001f) return;

            var words = signs.EquippedSigns;
            for (int i = 0; i < answerButtons.Length; i++)
            {
                bool used = i < words.Count;
                var buttonObject = answerButtons[i].gameObject;
                if (buttonObject.activeSelf != used) buttonObject.SetActive(used);
                if (!used) continue;

                string word = words[i];
                if (answerWords[i] != word)
                {
                    answerWords[i] = word;
                    if (answerLabels[i] != null) answerLabels[i].text = SignLibrary.Display(word);
                }
                if (answerImages[i] == null) continue;

                Color c = answerBase[i];
                if (showingResult)
                {
                    if (word == signs.LastWord) c = correctColor;                 // the right word is always shown in green
                    else if (word == signs.PickedAnswer) c = wrongColor;         // a wrong tap in red
                }
                if (answerImages[i].color != c) answerImages[i].color = c;
            }
        }

        // ---------- the top-left box: map <-> camera ----------

        /// <summary>The map box becomes the camera (Sign prompt) or the Tap video box grows out of it (Tap prompt). The two animate independently,
        /// so a Tap prompt right after a Sign prompt crossfades instead of snapping.</summary>
        private void UpdateBox(bool cameraMode, bool showingResult, float since, bool tap)
        {
            float step = Time.unscaledDeltaTime / Mathf.Max(0.05f, transitionSeconds);
            cameraT = Mathf.MoveTowards(cameraT, cameraMode && !tap ? 1f : 0f, step);
            tapT = Mathf.MoveTowards(tapT, cameraMode && tap ? 1f : 0f, step);
            float e = Mathf.SmoothStep(0f, 1f, cameraT);
            float t = Mathf.SmoothStep(0f, 1f, tapT);

            if (mapContent != null) mapContent.alpha = 1f - Mathf.Clamp01(Mathf.Max(e, t) * 2f);   // the map fades out first...
            if (cameraArea != null)
            {
                cameraRect.sizeDelta = Vector2.Lerp(mapSize, cameraTargetSize, e);                  // ...the camera box grows from the map's size
                cameraArea.alpha = Mathf.Clamp01(e * 2f - 1f);                                      // ...and fades in
            }
            if (tapVideoBox != null)
            {
                tapRect.sizeDelta = Vector2.Lerp(mapSize, tapTargetSize, t);                        // ...or the video box grows from the map's size
                tapVideoBox.alpha = Mathf.Clamp01(t * 2f - 1f);
            }
            showingResult &= !tap;   // the red/green flash is part of the camera box

            if (cameraFlash != null)
            {
                Color c = signs.LastResult == PromptResult.Correct ? correctColor : wrongColor;
                c.a = showingResult ? 0.55f * (1f - Mathf.Clamp01(since / FlashSeconds)) : 0f;
                cameraFlash.color = c;
            }
        }

        // ---------- the word, timer and result effects ----------

        private void UpdateWord(bool cameraMode, bool signing, bool showingResult, float since)
        {
            if (signPanel != null)
                signPanel.alpha = Mathf.MoveTowards(signPanel.alpha, cameraMode ? 1f : 0f, Time.unscaledDeltaTime * 6f);

            if (ghostText == null || fillText == null) return;

            // Nothing to draw while the panel is hidden and no sign is in progress.
            if (!cameraMode && signPanel != null && signPanel.alpha <= 0.001f) return;

            if (ghostText.text != shownWord)
            {
                // Longer words get a smaller font so they stay inside the panel.
                float fontSize = Mathf.Min(190f, 880f / Mathf.Max(1f, (shownWord.Length - tagLength) * 0.62f));
                ghostText.fontSize = fillText.fontSize = fontSize;
                ghostText.text = fillText.text = shownWord;
                wordWidth = fillText.preferredWidth;
            }

            float fill = 0f;
            Color ghost = ghostColor;
            float shakeX = 0f;
            float scale = 1f;
            bool correct = latched ? latchedCorrect : signs.LastResult == PromptResult.Correct;

            if (showingResult)
            {
                if (correct)
                {
                    float f = Mathf.Clamp01(since / FillSeconds);
                    fill = f;
                    scale = 1f + 0.12f * Mathf.Sin(f * Mathf.PI); // a little pop as it fills
                }
                else
                {
                    ghost = Color.Lerp(ghostColor, wrongColor, Mathf.Clamp01(since / 0.1f));
                    shakeX = Mathf.Sin(since * 70f) * 18f * Mathf.Clamp01(1f - since / ShakeSeconds);
                }
            }
            else if (!signing && latched)
            {
                // The result time is over but the panel is still fading out: keep the final look
                // (filled, or red) so the word doesn't snap back to the faded white first.
                if (correct) fill = 1f;
                else ghost = wrongColor;
            }

            ghostText.color = ghost;
            fillText.color = fillText.enableVertexGradient ? Color.white : correctColor;
            if (wordRoot != null)
            {
                wordRoot.anchoredPosition = new Vector2(shakeX, wordRoot.anchoredPosition.y);
                wordRoot.localScale = new Vector3(scale, scale, 1f);
            }

            // Color the word in from left to right by clipping the colored copy from the right.
            if (fillMask != null)
            {
                float rectWidth = fillMask.rectTransform.rect.width;
                float left = (rectWidth - wordWidth) * 0.5f;
                float visibleRight = left + wordWidth * fill;
                fillMask.padding = new Vector4(0f, 0f, Mathf.Max(0f, rectWidth - visibleRight), 0f);
            }

            // Timer bar: full at the start, empty at the end. After a wrong sign it sits at empty.
            float t = signing ? signs.TimeLeft01 : (showingResult && correct ? lastTimer : 0f);
            if (timerFill != null) timerFill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
            if (timerFillImage != null) timerFillImage.color = Th.timerColor;
            if (hint != null) hint.SetActive(signing && signs.Kind == PromptKind.Sign); // the 'tap again to check early' tip is for signing
        }

        private void FindLocalKart()
        {
            if (kart != null) return; // Unity's null check also covers a destroyed kart
            foreach (var k in KartPathFollower.All)
            {
                if (k.IsBot || !k.HasStateAuthority) continue;
                kart = k;
                signs = k.GetComponent<AslPowerupSignSource>();
                return;
            }
            signs = null;
        }
    }
}
