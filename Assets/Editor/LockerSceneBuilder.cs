using System.Collections.Generic;
using SignRacers.Skins;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace SignRacers.EditorTools
{
    /// <summary>
    /// One click: builds the Locker scene (Assets/Scenes/Locker.unity) and adds it to the build.
    /// Sign Racers > Build Locker Scene. It needs a SkinCatalog asset in the project.
    /// Built like the other screens: UiCanvas (1080 x 1920 scaler) with a SafeArea, the UiSkin look
    /// (Kenney sprites, gold background, fonts), and the same builder helpers.
    /// The scene has a 3D turntable behind the UI (an instance of the KartStage prefab, the same studio as the home screen's kart picture),
    /// so there is no full-screen background image: the camera clears to the skin's background colour instead.
    /// The skins sit in a scrolling grid (three across) in the bottom part of the screen; the kart is drawn in the part above it.
    /// NOTE: running it again REPLACES the scene.
    /// </summary>
    public static class LockerSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Locker.unity";
        private const float GridTop = 0.46f;  // the grid panel fills the bottom 46% of the screen
        private const float ViewBottom = 0.45f; // the kart camera draws only above it (a little overlap hides the seam)
        private const float SideMargin = 60f; // the same side margin as the lists on the other screens

        [MenuItem("Sign Racers/Build Locker Scene")]
        public static void Build()
        {
            if (!EditorUtility.DisplayDialog("Build Locker Scene",
                    "This replaces " + ScenePath + " with a fresh Locker scene and adds it to the build. Continue?", "Build", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!CoinBoxPrefab.EnsureExists() || !KartStageBuilder.EnsureExists()) return;

            SkinCatalog catalog = FindCatalog();
            if (catalog == null)
            {
                EditorUtility.DisplayDialog("No Skin Catalog",
                    "Create one first (Create > Sign Racers > Skin Catalog), add your skins to it, then run this again.", "OK");
                return;
            }

            UiSkin skin = VotingBuilder.EnsureSkin();
            Sprite panel = RaceHudBuilder.GetPanelSprite(); // plain fallback for any empty skin slot

            RaceHudBuilder.EnsureFolder("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- kart stage (the same photo studio the home screen uses) ----------

            // The stage prefab holds the turntable, plinth, light and camera. Here its camera draws straight to the screen
            // (no Render Texture), so it becomes the scene's main camera with the skin's background colour.
            var stage = (KartStage)PrefabUtility.InstantiatePrefab(KartStageBuilder.Load());
            var turntable = stage.Turntable;
            var cam = stage.StudioCamera;
            cam.gameObject.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = skin.backgroundColor;
            cam.rect = new Rect(0f, ViewBottom, 1f, 1f - ViewBottom); // the kart is drawn above the skin grid
            cam.enabled = true;

            // ---------- event system ----------

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var module = eventSystem.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif

            // ---------- canvas + safe area ----------

            var root = UiCanvas.Create("LockerCanvas", UiCanvas.Screen, false);
            var safe = UiCanvas.AddSafeArea(root.transform);

            // Full-screen touch area BEHIND everything else (first child): drag it to turn the kart.
            var touch = RaceHudBuilder.MakeRect("TouchArea", root.transform);
            RaceHudBuilder.Stretch(touch);
            touch.SetAsFirstSibling();
            touch.gameObject.AddComponent<Image>().color = Color.clear; // invisible, but catches drags
            var drag = touch.gameObject.AddComponent<KartDragRotate>();
            var dragObject = new SerializedObject(drag);
            dragObject.FindProperty("target").objectReferenceValue = turntable;
            dragObject.ApplyModifiedPropertiesWithoutUndo();

            // The panel the skin grid sits on. It covers the part of the screen the camera does not draw, so nothing shows through.
            var gridPanel = RaceHudBuilder.MakeRect("GridPanel", root.transform);
            gridPanel.anchorMin = Vector2.zero;
            gridPanel.anchorMax = new Vector2(1f, GridTop);
            gridPanel.offsetMin = Vector2.zero;
            gridPanel.offsetMax = Vector2.zero;
            gridPanel.SetSiblingIndex(1); // above the touch area, below everything else
            var gridPanelImage = gridPanel.gameObject.AddComponent<Image>();
            gridPanelImage.color = skin.backgroundColor;
            gridPanelImage.raycastTarget = false;

            // The coin total, top left: the shared CoinBox prefab (the same one the home screen and race HUD use). It updates itself.
            CoinBoxPrefab.AddTo(safe);

            // Name of the skin and its status, under the coin box.
            var namePlate = Label("NamePlate", safe, "", 80, skin.textColor, skin.font);
            RaceHudBuilder.PinTop(namePlate.rectTransform, -150, 900, 110);
            var subText = Label("SubText", safe, "", 44, skin.textColor, skin.bodyFont != null ? skin.bodyFont : skin.font);
            RaceHudBuilder.PinTop(subText.rectTransform, -260, 900, 70);

            // Bottom of the screen, from the bottom edge up: Back (like the other screens), Equip / Buy right above it, then the skin tiles.
            var back = LobbyBuilder.MakeButton("BackButton", safe, Pick(skin.row, panel), skin.RowColor, "BACK", 50, new Vector2(0f, 110f));
            PinBottomWide((RectTransform)back.transform, 30f, 110f);
            var backLabel = back.GetComponentInChildren<TMP_Text>(true);
            backLabel.color = skin.textColor;
            if (skin.font != null) backLabel.font = skin.font;

            var action = LobbyBuilder.MakeButton("ActionButton", safe, Pick(skin.buttonGo, panel),
                skin.Tint(skin.buttonGo, skin.goColor), "EQUIP", 64, new Vector2(0f, 140f));
            PinBottomWide((RectTransform)action.transform, 160f, 140f);
            StyleLabel(action, skin);

            // The skin tiles: a grid that scrolls up and down, so any number of skins fit. LockerView fills it and sets the tile size.
            // It sits above Equip / Buy (y 330) and stops just under the top of the grid panel.
            var scrollRect = RaceHudBuilder.MakeRect("SkinScroll", safe);
            scrollRect.anchorMin = new Vector2(0f, 0f);
            scrollRect.anchorMax = new Vector2(1f, GridTop);
            scrollRect.offsetMin = new Vector2(SideMargin, 330f);
            scrollRect.offsetMax = new Vector2(-SideMargin, -20f);
            var catcher = scrollRect.gameObject.AddComponent<Image>(); // invisible, but catches the drags
            catcher.color = Color.clear;
            scrollRect.gameObject.AddComponent<RectMask2D>();
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();

            var grid = RaceHudBuilder.MakeRect("SkinGrid", scrollRect);
            grid.anchorMin = new Vector2(0f, 1f);
            grid.anchorMax = new Vector2(1f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            grid.sizeDelta = Vector2.zero;
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>(); // LockerView sets columns, spacing and tile size
            grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = grid;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            // ---------- controller ----------

            var controller = new GameObject("LockerController");
            var view = controller.AddComponent<LockerView>();
            var so = new SerializedObject(view);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("turntable").objectReferenceValue = turntable;
            so.FindProperty("namePlate").objectReferenceValue = namePlate;
            so.FindProperty("subText").objectReferenceValue = subText;
            so.FindProperty("actionLabel").objectReferenceValue = action.GetComponentInChildren<TMP_Text>(true);
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("actionButton").objectReferenceValue = action;
            so.FindProperty("skinGrid").objectReferenceValue = gridLayout;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log("[Locker] Built " + ScenePath + " and added it to the build. Open it and press Play. " +
                      "The Back button loads the scene named on LockerController (default: MainMenu).");
        }

        // ---------------------------------------------------------------- helpers

        private static Sprite Pick(Sprite sprite, Sprite fallback) => sprite != null ? sprite : fallback;

        /// <summary>Pins to the bottom edge, stretched across the screen with the same side margin as the other screens.</summary>
        private static void PinBottomWide(RectTransform rect, float y, float height)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(SideMargin, y);
            rect.offsetMax = new Vector2(-SideMargin, y + height);
        }

        private static TMP_Text Label(string name, Transform parent, string text, float size, Color color, TMP_FontAsset font)
        {
            var label = RaceHudBuilder.MakeText(name, parent, text, size, TextAlignmentOptions.Center, color);
            if (font != null) label.font = font;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>The button text in the skin's main font.</summary>
        private static void StyleLabel(Button button, UiSkin skin)
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null && skin.font != null) label.font = skin.font;
        }

        private static SkinCatalog FindCatalog()
        {
            string[] guids = AssetDatabase.FindAssets("t:SkinCatalog");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SkinCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes) if (s.path == path) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
