using SignRacers.Skins;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Rebuild Home Screen: throws away everything inside the HomePanel of the MainMenu scene and builds the garage home screen
    /// from the UiSkin: title, kart picture (tap it to open the Locker) with a hint, SOLO, MULTIPLAYER and the coin box (the shared CoinBox prefab).
    /// There is no name chip: MenuController's Name button is optional, so it is cleared (players keep their random name).
    /// Only the home panel is rebuilt. The other menu screens, the canvas, the safe area and the sign list are not touched.
    /// MenuController's Solo / Multiplayer buttons are re-connected to the new ones.
    /// The scene is first copied to MainMenu_beforeHome.unity. Everything is pinned to the top or bottom edge (like the other builders),
    /// and the kart picture takes the space left in the middle, so it works on any phone shape.
    /// The coin box is an instance of the CoinBox prefab (run Sign Racers > Add Coins To HUD And Results first), so every screen matches.
    /// </summary>
    public static class RebuildHomeScreen
    {
        private const string ScenePath = "Assets/Scenes/MainMenu.unity";
        private const string BackupPath = "Assets/Scenes/MainMenu_beforeHome.unity";
        private const float SideMargin = 60f;

        [MenuItem("Sign Racers/Rebuild Home Screen")]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var menu = Object.FindFirstObjectByType<MenuController>();
            if (menu == null) { Debug.LogError("[Home] No MenuController in " + ScenePath); return; }

            var so = new SerializedObject(menu);
            var homeObject = so.FindProperty("homePanel").objectReferenceValue as GameObject;
            if (homeObject == null) { Debug.LogError("[Home] MenuController has no Home panel."); return; }

            var catalog = FindCatalog();
            if (catalog == null)
            {
                EditorUtility.DisplayDialog("No Skin Catalog", "Create one first (Create > Sign Racers > Skin Catalog), then run this again.", "OK");
                return;
            }

            if (!CoinBoxPrefab.EnsureExists() || !KartStageBuilder.EnsureExists()) return;

            if (!EditorUtility.DisplayDialog("Rebuild Home Screen",
                    "This deletes everything inside the Home panel and builds it again from the skin. Other menu screens are not touched. " +
                    "The scene is first copied to " + BackupPath + ". Continue?", "Rebuild", "Cancel"))
                return;

            AssetDatabase.DeleteAsset(BackupPath);
            AssetDatabase.CopyAsset(ScenePath, BackupPath);

            var skin = UiSkin.Resolve();
            var body = skin.bodyFont != null ? skin.bodyFont : skin.font;

            var home = (RectTransform)homeObject.transform;
            ClearChildren(home);
            var layout = home.GetComponent<LayoutGroup>();
            if (layout != null) Object.DestroyImmediate(layout); // positions below are pinned, a layout group would override them
            var fitter = home.GetComponent<ContentSizeFitter>();
            if (fitter != null) Object.DestroyImmediate(fitter);

            // ---------------- top ----------------
            const float titleTop = 110f, titleHeight = 190f;
            Label(home, "Title", "SIGN RACERS", 150, skin.font, skin.textColor, true, Pin(true, titleTop, 1000f, titleHeight));
            CoinBoxPrefab.AddTo(home);

            // ---------------- bottom, from the bottom edge up ----------------
            const float buttonHeight = 200f;
            const float multiY = 300f;
            const float soloY = 520f;
            const float hintY = 750f;

            var multiplayer = Btn(home, "MultiplayerButton", skin.buttonMain, skin.Tint(skin.buttonMain, skin.mainColor), "MULTIPLAYER",
                84, Color.white, skin.font, Pin(false, multiY, 860f, buttonHeight));

            var solo = Btn(home, "SoloButton", skin.buttonGo, skin.Tint(skin.buttonGo, skin.goColor), "SOLO",
                84, Color.white, skin.font, Pin(false, soloY, 860f, buttonHeight));

            Label(home, "KartHint", "Tap to change your kart", 40, body, skin.textColor, false, Pin(false, hintY, 860f, 60f));

            // ---------------- middle: the kart picture takes the space between the title and the hint ----------------
            var region = RaceHudBuilder.MakeRect("KartRegion", home);
            region.anchorMin = Vector2.zero;
            region.anchorMax = Vector2.one;
            region.offsetMin = new Vector2(40f, hintY + 60f + 10f);
            region.offsetMax = new Vector2(-40f, -(titleTop + titleHeight + 20f));

            var picture = RaceHudBuilder.MakeRect("KartShowcase", region);
            var raw = picture.gameObject.AddComponent<RawImage>();
            raw.color = new Color(1f, 1f, 1f, 0.2f); // faint box so you can see it in the editor; the script makes it clear when it runs
            raw.raycastTarget = true;
            var aspect = picture.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 800f / 700f; // the same shape as the picture's pixel size (800 x 700)
            var showcase = picture.gameObject.AddComponent<HomeKartShowcase>();
            var showcaseObject = new SerializedObject(showcase);
            showcaseObject.FindProperty("catalog").objectReferenceValue = catalog;
            showcaseObject.FindProperty("stagePrefab").objectReferenceValue = KartStageBuilder.Load();
            showcaseObject.ApplyModifiedPropertiesWithoutUndo();

            // ---------------- reconnect MenuController ----------------
            so.FindProperty("nameButton").objectReferenceValue = null; // optional in MenuController; the home screen has no name chip
            so.FindProperty("soloButton").objectReferenceValue = solo;
            so.FindProperty("multiplayerButton").objectReferenceValue = multiplayer;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            EditorSceneManager.SaveScene(menu.gameObject.scene);
            Debug.Log("[Home] Rebuilt the home screen (backup: " + BackupPath + "). Press Play to see it.");
        }

        // ---------------------------------------------------------------- helpers

        private struct Anchor { public bool top; public float y, width, height; }
        private static Anchor Pin(bool top, float y, float width, float height) => new Anchor { top = top, y = y, width = width, height = height };

        /// <summary>Pins to the top or bottom edge. Wide items (850+ px) stretch with the same side margin as the other screens.</summary>
        private static void Place(RectTransform rect, Anchor a)
        {
            float edge = a.top ? 1f : 0f;
            rect.pivot = new Vector2(0.5f, edge);
            if (a.width >= 850f)
            {
                rect.anchorMin = new Vector2(0f, edge);
                rect.anchorMax = new Vector2(1f, edge);
                rect.offsetMin = new Vector2(SideMargin, 0f);
                rect.offsetMax = new Vector2(-SideMargin, 0f);
                rect.sizeDelta = new Vector2(-2f * SideMargin, a.height);
            }
            else
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, edge);
                rect.sizeDelta = new Vector2(a.width, a.height);
            }
            rect.anchoredPosition = new Vector2(0f, a.top ? -a.y : a.y);
        }

        private static TMP_Text Label(RectTransform parent, string name, string text, float size, TMP_FontAsset font, Color color, bool bold, Anchor anchor)
        {
            var label = RaceHudBuilder.MakeText(name, parent, text, size, TextAlignmentOptions.Center, color);
            Place(label.rectTransform, anchor);
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Max(18f, size * 0.45f);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Truncate;
            label.raycastTarget = false;
            if (font != null) label.font = font;
            if (bold) label.fontStyle = FontStyles.Bold;
            return label;
        }

        private static Button Btn(RectTransform parent, string name, Sprite sprite, Color tint, string label, float size,
                                     Color textColor, TMP_FontAsset font, Anchor anchor)
        {
            var button = LobbyBuilder.MakeButton(name, parent, sprite, tint, label, size, new Vector2(anchor.width, anchor.height));
            Place((RectTransform)button.transform, anchor);
            var text = button.GetComponentInChildren<TMP_Text>();
            text.color = textColor;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Max(18f, size * 0.4f);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            if (font != null) text.font = font;
            return button;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(parent.GetChild(i).gameObject);
        }

        private static SkinCatalog FindCatalog()
        {
            string[] guids = AssetDatabase.FindAssets("t:SkinCatalog");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SkinCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }
}
