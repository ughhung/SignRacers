using System;
using System.Collections.Generic;
using SignRacers.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SignRacers.Signs;

namespace SignRacers.UI
{
    /// <summary>
    /// The one search box + category chips + scrolling word list, shared by every screen that lists signs.
    /// Its look comes from UiSkin (rows, chosen rows, text colour, fonts), so changing the skin restyles every screen at once.
    /// The screen decides what a tap means: subscribe to WordTapped, and (for pick/vote screens) call SetChosen to show a picked word.
    /// Lives on the SignList prefab (Assets/Prefabs/UI/SignList.prefab, made by Sign Racers > Build Sign List Prefab).
    /// </summary>
    public class SignListView : MonoBehaviour
    {
        [SerializeField] private TMP_InputField searchField;
        [Tooltip("The filter chips. The first is 'All'; the others are named after a category in SignCategories.txt.")]
        [SerializeField] private Button[] filterChips = new Button[0];
        [SerializeField] private ScrollRect listScroll;
        [SerializeField] private RectTransform listContent;
        [Tooltip("One word row. Kept switched off; a copy is made for every sign.")]
        [SerializeField] private Button rowTemplate;
        [SerializeField] private TMP_Text noResults;

        [Header("Optional extras (the screen still works if any is left empty)")]
        [Tooltip("The round X inside the search box; shown only while there is text.")]
        [SerializeField] private Button clearButton;
        [Tooltip("'12 signs' under the chips.")]
        [SerializeField] private TMP_Text countText;
        [Tooltip("The small hint on the right of the count line.")]
        [SerializeField] private TMP_Text hintText;
        [Tooltip("The chip row's scroll view, so the right-edge fade + arrow can hide at the end.")]
        [SerializeField] private ScrollRect chipScroll;
        [Tooltip("Fade + arrow on the right edge of the chip row.")]
        [SerializeField] private Image chipFade;
        [SerializeField] private Color fadeColor = new Color(0.94f, 0.83f, 0.41f, 1f);
        [Tooltip("Words per row when the list is a grid.")]
        [SerializeField] private int columns = 3;
        [Tooltip("The A-Z strip on the right edge of the list. Its letters are made at runtime.")]
        [SerializeField] private RectTransform letterStrip;

        /// <summary>A word row was tapped (the word as it is written in signs.txt).</summary>
        public event Action<string> WordTapped;

        private sealed class Row
        {
            public GameObject go;
            public Image image;
            public TMP_Text label;
            public string word, category;
            public bool chosen;
        }

        private readonly List<Row> rows = new List<Row>();
        private readonly List<Row> visible = new List<Row>();
        private readonly TMP_Text[] letterLabels = new TMP_Text[26];
        private GridLayoutGroup grid;
        private readonly Dictionary<string, Row> byWord = new Dictionary<string, Row>();
        private string activeCategory = "";
        private bool wired;
        private float fittedWidth = -1f; // the viewport width the 3 columns were last sized for
        private CanvasGroup canvasGroup;

        private void Awake() => Wire();

        private void Wire()
        {
            if (wired) return;
            wired = true;
            rowTemplate.gameObject.SetActive(false);
            listContent.TryGetComponent(out grid);
            FitGrid();
            SyncChips();
            searchField.onValueChanged.AddListener(_ => { ApplyFilters(); UpdateClear(); });
            if (clearButton != null) clearButton.onClick.AddListener(() => { searchField.text = ""; searchField.ActivateInputField(); });
            UpdateClear();
            SetupChipFade();
            SetupLetterStrip();
            for (int i = 0; i < filterChips.Length; i++)
            {
                string category = ChipCategory(i);
                filterChips[i].onClick.AddListener(() => { activeCategory = category; RefreshChips(); ApplyFilters(); });
            }
            RefreshChips();
        }

        /// <summary>
        /// Makes the chips match the "#chips:" line of SignCategories.txt: renames them in order, clones one if the file lists more
        /// than the prefab has, switches off the extras. If the file has no chips line, the prefab's chips stay as they are.
        /// </summary>
        private void SyncChips()
        {
            var names = SignCategories.Chips;
            if (names.Count == 0 || filterChips.Length < 2) return;
            var synced = new List<Button> { filterChips[0] };   // the first chip is always 'All'
            var template = filterChips[1];
            for (int i = 0; i < names.Count; i++)
            {
                var chip = i + 1 < filterChips.Length ? filterChips[i + 1] : Instantiate(template, template.transform.parent);
                chip.gameObject.SetActive(true);
                chip.name = "Chip_" + names[i];
                chip.GetComponentInChildren<TMP_Text>(true).text = names[i];
                synced.Add(chip);
            }
            for (int i = names.Count + 1; i < filterChips.Length; i++) filterChips[i].gameObject.SetActive(false);
            filterChips = synced.ToArray();
        }

        /// <summary>Changes the small hint on the count line (for example "Tap a word to pick it").</summary>
        public void SetHint(string text)
        {
            if (hintText != null) hintText.text = text;
        }

        /// <summary>Fills the list with every sign in signs.txt, the first time only. Call it when the screen opens.</summary>
        public void Show()
        {
            if (rows.Count == 0) SetWords(SignLibrary.Load());
        }

        /// <summary>Fills the list with these words instead (already in the order you want).</summary>
        public void SetWords(IEnumerable<string> words)
        {
            Wire();
            foreach (var row in rows) Destroy(row.go);
            rows.Clear();
            byWord.Clear();

            var skin = UiSkin.Resolve();
            foreach (string word in words)
            {
                string w = word;
                var button = Instantiate(rowTemplate, listContent);
                button.gameObject.SetActive(true);
                var row = new Row
                {
                    go = button.gameObject,
                    image = (Image)button.targetGraphic,
                    label = button.GetComponentInChildren<TMP_Text>(),
                    word = w,
                    category = SignCategories.Of(w),
                };
                row.label.text = SignLibrary.Display(w);
                button.onClick.AddListener(() => WordTapped?.Invoke(w));
                rows.Add(row);
                byWord[w] = row;
                Style(row, skin);
            }
            ApplyFilters();
        }

        /// <summary>Shows a word as picked (the blue "chosen" look) or not.</summary>
        public void SetChosen(string word, bool chosen)
        {
            if (!byWord.TryGetValue(word, out var row) || row.chosen == chosen) return;
            row.chosen = chosen;
            Style(row, UiSkin.Resolve());
        }

        /// <summary>Greys the whole list out and stops taps (for example after you pressed DONE VOTING).</summary>
        public void SetInteractable(bool interactable)
        {
            if (canvasGroup == null && !TryGetComponent(out canvasGroup)) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            if (canvasGroup.interactable != interactable) canvasGroup.interactable = interactable;
        }

        /// <summary>Clears the search text and goes back to the 'All' chip.</summary>
        public void ClearFilters()
        {
            activeCategory = "";
            searchField.SetTextWithoutNotify("");
            RefreshChips();
            ApplyFilters();
        }

        // ------------------------------------------------------------------ looks

        private static void Style(Row row, UiSkin skin)
        {
            var sprite = row.chosen && skin.rowChosen != null ? skin.rowChosen : skin.row;
            if (sprite != null) row.image.sprite = sprite;
            row.image.color = row.chosen ? skin.RowChosenColor : skin.RowColor;
            row.label.color = row.chosen ? Color.white : skin.textColor;
        }

        private string ChipCategory(int i) => i == 0 ? "" : filterChips[i].GetComponentInChildren<TMP_Text>(true).text;

        private void RefreshChips()
        {
            for (int i = 0; i < filterChips.Length; i++)
                ChipRow.Style(filterChips[i], string.Equals(ChipCategory(i), activeCategory, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Shows only the signs that match the search text AND the chosen chip.</summary>
        private void ApplyFilters()
        {
            string query = searchField.text.Trim().ToLowerInvariant();
            visible.Clear();
            foreach (var row in rows)
            {
                bool match = (activeCategory.Length == 0 || string.Equals(row.category, activeCategory, StringComparison.OrdinalIgnoreCase))
                             && (query.Length == 0 || row.word.Contains(query));
                row.go.SetActive(match);
                if (match) visible.Add(row);
            }
            int shown = visible.Count;
            noResults.gameObject.SetActive(shown == 0 && rows.Count > 0);
            if (countText != null) countText.text = shown == 1 ? "1 sign" : shown + " signs";
            listScroll.verticalNormalizedPosition = 1f;
            HighlightLetter();
        }

        // ------------------------------------------------------------------ extras

        private void UpdateClear()
        {
            if (clearButton != null) clearButton.gameObject.SetActive(searchField.text.Length > 0);
        }

        /// <summary>Right-edge fade + arrow on the chip row; hides once the row is scrolled to its end (or fits).</summary>
        private void SetupChipFade()
        {
            if (chipScroll == null || chipFade == null) return;
            if (chipFade.sprite == null)
            {
                var tex = new Texture2D(32, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 32; x++) tex.SetPixel(x, 0, new Color(1, 1, 1, Mathf.Clamp01(x / 22f)));
                tex.Apply();
                chipFade.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 1), new Vector2(0.5f, 0.5f));
            }
            chipFade.color = fadeColor;
            chipFade.raycastTarget = false;
            chipScroll.onValueChanged.AddListener(_ => UpdateChipFade());
            UpdateChipFade();
        }

        private void UpdateChipFade()
        {
            bool more = chipScroll.content.rect.width > chipScroll.viewport.rect.width + 1f && chipScroll.horizontalNormalizedPosition < 0.98f;
            if (chipFade.gameObject.activeSelf != more) chipFade.gameObject.SetActive(more);
        }

        private void OnEnable()
        {
            if (wired && chipScroll != null && chipFade != null) Invoke(nameof(UpdateChipFade), 0f);
        }

        /// <summary>Builds the A-Z labels once and lets you tap or drag along them to jump the list.</summary>
        private void SetupLetterStrip()
        {
            if (letterStrip == null) return;
            var skin = UiSkin.Resolve();
            var column = letterStrip.gameObject.GetComponent<VerticalLayoutGroup>() ?? letterStrip.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = column.childForceExpandHeight = true;
            column.padding = new RectOffset(0, 0, 6, 6);
            for (int i = 0; i < 26; i++)
            {
                var go = new GameObject(((char)('A' + i)).ToString(), typeof(RectTransform), typeof(TextMeshProUGUI));
                go.transform.SetParent(letterStrip, false);
                var t = go.GetComponent<TextMeshProUGUI>();
                if (skin.font != null) t.font = skin.font;
                t.text = ((char)('A' + i)).ToString();
                t.alignment = TextAlignmentOptions.Center;
                t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 34;
                t.raycastTarget = false;
                letterLabels[i] = t;
            }
            var image = letterStrip.gameObject.GetComponent<Image>() ?? letterStrip.gameObject.AddComponent<Image>();
            image.color = new Color(0, 0, 0, 0);      // invisible, but catches taps and drags
            image.raycastTarget = true;
            var touch = letterStrip.gameObject.AddComponent<LetterTouch>();
            touch.Init(letterStrip, JumpTo);
            listScroll.onValueChanged.AddListener(_ => HighlightLetter());
        }

        private static int LetterOf(Row row) => row.word.Length > 0 ? Mathf.Clamp(char.ToUpperInvariant(row.word[0]) - 'A', 0, 25) : 0;

        /// <summary>Scrolls to the first visible word that starts with this letter (or the next letter that has words).</summary>
        private void JumpTo(int letter)
        {
            if (visible.Count == 0) return;
            int index = visible.Count - 1;
            for (int i = 0; i < visible.Count; i++)
                if (LetterOf(visible[i]) >= letter) { index = i; break; }
            float max = Mathf.Max(0f, listContent.rect.height - ((RectTransform)listScroll.viewport).rect.height);
            float y = TopPadding() + (index / Columns()) * RowStep();
            listContent.anchoredPosition = new Vector2(listContent.anchoredPosition.x, Mathf.Clamp(y, 0f, max));
            HighlightLetter();
        }

        private int Columns() => grid != null ? Mathf.Max(1, columns) : 1;

        private float TopPadding()
        {
            if (grid != null) return grid.padding.top;
            return listContent.TryGetComponent(out VerticalLayoutGroup column) ? column.padding.top : 0f;
        }

        /// <summary>Height of one row of words plus the gap under it.</summary>
        private float RowStep()
        {
            if (grid != null) return grid.cellSize.y + grid.spacing.y;
            listContent.TryGetComponent(out VerticalLayoutGroup column);
            var layout = rowTemplate.GetComponent<LayoutElement>();
            float height = layout != null && layout.preferredHeight > 0 ? layout.preferredHeight : ((RectTransform)rowTemplate.transform).rect.height;
            return height + (column != null ? column.spacing : 0f);
        }

        /// <summary>Marks the letter of the word at the top of the list, and dims letters that have no word.</summary>
        private void HighlightLetter()
        {
            if (letterStrip == null || letterLabels[0] == null) return;
            var skin = UiSkin.Resolve();
            var has = new bool[26];
            foreach (var row in visible) has[LetterOf(row)] = true;
            int first = Mathf.FloorToInt((listContent.anchoredPosition.y - TopPadding() + 1f) / RowStep()) * Columns();
            int top = visible.Count == 0 ? -1 : LetterOf(visible[Mathf.Clamp(first, 0, visible.Count - 1)]);
            for (int i = 0; i < 26; i++)
            {
                var c = i == top ? skin.RowChosenColor : skin.textColor;
                c.a = has[i] ? 1f : 0.3f;
                letterLabels[i].color = c;
                letterLabels[i].fontStyle = i == top ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        /// <summary>Sizes the grid cells so exactly 'columns' words fit across the list.</summary>
        private void FitGrid()
        {
            if (grid == null) return;
            float view = ((RectTransform)listScroll.viewport).rect.width;
            float width = view - grid.padding.left - grid.padding.right - grid.spacing.x * (columns - 1);
            if (width <= 0f) return;
            fittedWidth = view;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.cellSize = new Vector2(width / columns, grid.cellSize.y);
        }

        // The viewport only gets its real width after the first layout pass (and changes with the screen), so re-fit whenever it differs.
        private void LateUpdate()
        {
            if (grid != null && ((RectTransform)listScroll.viewport).rect.width != fittedWidth) FitGrid();
        }

        /// <summary>Turns a finger position on the A-Z strip into a letter, for taps and drags.</summary>
        private sealed class LetterTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
        {
            private RectTransform strip;
            private Action<int> jump;
            private int last = -1;

            public void Init(RectTransform rect, Action<int> onJump) { strip = rect; jump = onJump; }

            public void OnPointerDown(PointerEventData e) => Handle(e);
            public void OnDrag(PointerEventData e) => Handle(e);
            public void OnPointerUp(PointerEventData e) => last = -1;

            private void Handle(PointerEventData e)
            {
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(strip, e.position, e.pressEventCamera, out var p)) return;
                float t = 1f - Mathf.InverseLerp(strip.rect.yMin, strip.rect.yMax, p.y);   // 0 at the top
                int letter = Mathf.Clamp(Mathf.FloorToInt(t * 26f), 0, 25);
                if (letter == last) return;
                last = letter;
                jump(letter);
            }
        }
    }
}
