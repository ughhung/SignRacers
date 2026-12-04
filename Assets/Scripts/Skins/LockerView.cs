using System.Collections.Generic;
using SignRacers.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SignRacers.Core;

namespace SignRacers.Skins
{
    /// <summary>
    /// The Locker scene (Assets/Scenes/Locker.unity, made by Sign Racers > Build Locker Scene).
    /// A turntable shows the skin you are looking at, a scrolling grid of tiles (three across, three rows showing) picks it, and one button
    /// equips it (if you own it) or buys it (if you have the coins). Back returns to the main menu.
    /// The look comes from UiSkin, like every other screen: tiles use ChipRow.Style, so changing the skin restyles them.
    /// All saving goes through PlayerSave.
    /// </summary>
    public class LockerView : MonoBehaviour
    {
        private const int Columns = 3, Rows = 3; // this many tiles fit the scroll area exactly; more skins scroll
        private const float TileSpacing = 16f;

        [SerializeField] private SkinCatalog catalog;

        [Header("Preview (KartDragRotate turns it)")]
        [SerializeField] private Transform turntable;

        [Header("UI")]
        [SerializeField] private TMP_Text namePlate;
        [SerializeField] private TMP_Text subText;
        [SerializeField] private TMP_Text actionLabel;
        [SerializeField] private Button backButton;
        [SerializeField] private Button actionButton;
        [Tooltip("The content of the scrolling grid. It needs a GridLayoutGroup. One tile is made per skin.")]
        [SerializeField] private GridLayoutGroup skinGrid;

        [SerializeField] private string menuScene = "MainMenu";

        private sealed class Tile
        {
            public Button button;
            public TMP_Text label;
        }

        private readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();
        private GameObject preview;
        private SkinEntry selected;
        private RectTransform viewport;
        private Vector2 fittedSize;

        private void Awake() => RaceHudView.EnsureEventSystem();

        private void Start()
        {
            if (catalog == null)
            {
                Debug.LogError("[Locker] The SkinCatalog is not set on the LockerController.", this);
                return;
            }

            PlayerSave.EnsureDefaults(catalog);

            backButton.onClick.AddListener(() => SceneManager.LoadScene(menuScene));
            actionButton.onClick.AddListener(OnAction);

            var first = catalog.Equipped;
            if (first == null)
            {
                Debug.LogError("[Locker] The SkinCatalog has no skins, or none is marked as the default (Starts Owned). Fill in the catalog.", catalog);
                return;
            }

            BuildTiles();
            Select(first);
        }

        // ------------------------------------------------------------------ tiles

        private void BuildTiles()
        {
            var skin = UiSkin.Resolve();

            viewport = (RectTransform)skinGrid.transform.parent;
            skinGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            skinGrid.constraintCount = Columns;
            skinGrid.spacing = new Vector2(TileSpacing, TileSpacing);

            foreach (var item in catalog.Skins)
            {
                var entry = item;
                var go = new GameObject(entry.id, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(skinGrid.transform, false);

                var image = go.GetComponent<Image>();
                image.type = Image.Type.Sliced;
                var button = go.GetComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(() => Select(entry));

                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelGo.transform.SetParent(go.transform, false);
                var rect = (RectTransform)labelGo.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(12f, 8f);
                rect.offsetMax = new Vector2(-12f, -8f);

                var label = labelGo.GetComponent<TextMeshProUGUI>();
                if (skin.font != null) label.font = skin.font;
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                label.fontSizeMin = 22f;
                label.fontSizeMax = 40f;
                label.raycastTarget = false;

                tiles[entry.id] = new Tile { button = button, label = label };
            }
        }

        // The scroll area only has its real size once the canvas scaler has run, so the tiles are sized (and re-sized) here, not in Start.
        // Three columns by three rows fill it exactly, so no tile is ever cut off at the bottom.
        private void LateUpdate()
        {
            if (viewport == null || viewport.rect.size == fittedSize) return;
            fittedSize = viewport.rect.size;
            skinGrid.cellSize = new Vector2(Mathf.Floor((fittedSize.x - TileSpacing * (Columns - 1)) / Columns),
                                            Mathf.Floor((fittedSize.y - TileSpacing * (Rows - 1)) / Rows));
        }

        // ------------------------------------------------------------------ selecting

        private void Select(SkinEntry skin)
        {
            if (skin == null) return;
            selected = skin;

            if (preview != null) Destroy(preview);
            preview = SkinPreview.Spawn(skin.prefab, turntable);

            Refresh();
        }

        private void Refresh()
        {
            bool owned = PlayerSave.IsOwned(selected.id);
            bool equipped = owned && PlayerSave.EquippedSkinId == selected.id;

            namePlate.text = selected.displayName;
            subText.text = equipped ? "Equipped" : owned ? "Owned" : CoinsText(selected.price);
            actionLabel.text = equipped ? "EQUIPPED" : owned ? "EQUIP" : "BUY";
            actionButton.interactable = !equipped;

            foreach (var item in catalog.Skins)
            {
                if (!tiles.TryGetValue(item.id, out var tile)) continue;
                ChipRow.Style(tile.button, item.id == selected.id);
                tile.label.text = TileText(item);
            }
        }

        private void OnAction()
        {
            if (selected == null) return;

            if (!PlayerSave.IsOwned(selected.id) && !PlayerSave.TryBuy(selected))
            {
                subText.text = "Need " + CoinsText(selected.price - PlayerSave.Coins) + " more";
                return;
            }

            PlayerSave.EquippedSkinId = selected.id;
            Refresh();
        }

        /// <summary>Under the name: Equipped, nothing (owned), or the price (not owned yet).</summary>
        private static string TileText(SkinEntry item)
        {
            if (!PlayerSave.IsOwned(item.id)) return item.displayName + "\n" + CoinsText(item.price);
            return PlayerSave.EquippedSkinId == item.id ? item.displayName + "\nEquipped" : item.displayName;
        }

        private static string CoinsText(int amount) => amount == 1 ? "1 coin" : amount + " coins";
    }
}
