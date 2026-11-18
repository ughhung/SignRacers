using Gtk.Unity;
using SignRacers.Signs;
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Builds the VOTE screen prefab (Assets/Prefabs/UI/VoteScreen.prefab) and puts a copy in the open scene if there isn't one.
    /// Open the Game scene first. Sign Racers > Build Vote Screen Prefab. (The review screen is VotingBuilder.Review.cs.)
    /// This file also holds what both screens share: the skin, the canvas, the fonts and the small button helpers.
    /// NOTE: running it again REPLACES the prefab, so hand edits to the prefab would be lost.
    /// </summary>
    public static partial class VotingBuilder
    {
        private const string VotePath = "Assets/Prefabs/UI/VoteScreen.prefab";
        private static readonly Color Dim = new Color(1f, 1f, 1f, 0.65f);
        private static UiSkin skin;
        private static Color Slate, Green, Blue;

        [MenuItem("Sign Racers/Build Vote Screen Prefab")]
        public static void BuildVote()
        {
            if (!Begin()) return;
            Sprite panel = RaceHudBuilder.GetPanelSprite(); // the built-in rounded shape, used for any empty slot
            var root = NewScreen("VoteScreen", out var group, out var safe);

            // ---------- voting panel ----------
            var vote = safe;

            var voteTitle = RaceHudBuilder.MakeText("Title", vote, "VOTE FOR 5 SIGNS", 70, TextAlignmentOptions.Center, Color.white);
            voteTitle.fontStyle = FontStyles.Bold;
            RaceHudBuilder.PinTop(voteTitle.rectTransform, -40, 1000, 110);
            var voteInfo = RaceHudBuilder.MakeText("InfoText", vote, "0:45      0 / 5 chosen", 44, TextAlignmentOptions.Center, Color.white);
            RaceHudBuilder.PinTop(voteInfo.rectTransform, -150, 1000, 70);

            // Tray of 5 slots (the words with the most votes right now), then the shared search box + chips + word list.
            var tray = AddTray(vote);
            var signList = (RectTransform)((GameObject)PrefabUtility.InstantiatePrefab(SignListBuilder.GetOrBuild(), vote)).transform;
            signList.anchorMin = Vector2.zero; signList.anchorMax = Vector2.one;
            signList.offsetMin = new Vector2(60, 330); signList.offsetMax = new Vector2(-60, -350);

            var voteStatus = RaceHudBuilder.MakeText("StatusText", vote, "", 36, TextAlignmentOptions.Center, Dim);
            BottomText(voteStatus, 195);
            var doneButton = MakeBottomButton("DoneButton", vote, Pick(skin.buttonMain, panel), skin.Tint(skin.buttonMain, Blue), "DONE VOTING");

            // ---------- wire it up ----------
            var view = root.AddComponent<VoteView>();
            var so = new SerializedObject(view);
            so.FindProperty("group").objectReferenceValue = group;
            so.FindProperty("content").objectReferenceValue = safe.gameObject;
            so.FindProperty("infoText").objectReferenceValue = voteInfo;
            so.FindProperty("statusText").objectReferenceValue = voteStatus;
            so.FindProperty("doneButton").objectReferenceValue = doneButton;
            so.FindProperty("doneLabel").objectReferenceValue = doneButton.GetComponentInChildren<TMP_Text>();
            so.FindProperty("signList").objectReferenceValue = signList.GetComponent<SignListView>();
            so.FindProperty("tray").objectReferenceValue = tray;
            so.ApplyModifiedPropertiesWithoutUndo();

            Finish(root, VotePath, typeof(VoteView), "vote");
        }

        /// <summary>Loads the skin and colours. False if the user cancelled.</summary>
        private static bool Begin()
        {
            if (EditorSceneManager.GetActiveScene().name != "Game"
                && !EditorUtility.DisplayDialog("Open the Game scene first",
                    "The open scene is '" + EditorSceneManager.GetActiveScene().name + "', not 'Game'. The screen would be put in that scene, " +
                    "and it would disappear whenever the track scene is swapped. Cancel, open the Game scene, and run this again.",
                    "Build anyway", "Cancel"))
                return false;

            RaceHudBuilder.EnsureFolder("Assets/Prefabs/UI");
            skin = EnsureSkin(); // creates Resources/UiSkin if needed and fills empty slots from Assets/Art/UI and your fonts
            Slate = skin.secondaryColor; Green = skin.goColor; Blue = skin.mainColor;
            return true;
        }

        /// <summary>A full-screen canvas with the skin's background and a safe area. Both screens start from this.</summary>
        private static GameObject NewScreen(string name, out CanvasGroup group, out RectTransform safe)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                                      typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 31;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            group = root.GetComponent<CanvasGroup>();

            var background = RaceHudBuilder.MakeRect("Background", root.transform);
            RaceHudBuilder.Stretch(background);
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.sprite = skin.background;
            backgroundImage.color = skin.background != null && !skin.tintSprites ? Color.white : skin.backgroundColor;

            safe = RaceHudBuilder.MakeRect("SafeArea", root.transform);
            RaceHudBuilder.Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();
            return root;
        }

        /// <summary>The skin's fonts and colours on every label, then saves the prefab and puts a copy in the scene if needed.</summary>
        private static void Finish(GameObject root, string path, System.Type view, string what)
        {
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.GetComponentInParent<SignListView>(true) != null) continue; // the SignList prefab styles itself from the skin
                bool small = label.name == "InfoText" || label.name == "StatusText" || label.name == "Status"
                             || label.name == "Hint" || label.name == "Votes";
                var chosen = small && skin.bodyFont != null ? skin.bodyFont : skin.font;
                if (chosen != null) label.font = chosen;

                // Dark text on the light background. Text on buttons (white) and the hint inside the dark camera box keep their colours.
                if (label.GetComponentInParent<Button>() == null && label.name != "Hint" && label.name != "Placeholder") label.color = skin.textColor;
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            string report = "Built " + path + ".\n";
            if (Object.FindFirstObjectByType(view) == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                Undo.RegisterCreatedObjectUndo(instance, "Add " + what + " screen");
                EditorSceneManager.MarkSceneDirty(instance.scene);
                report += "Added it to the open scene (it should be the Game scene). Save the scene.";
            }
            else report += "The open scene already has one, and it updates from the prefab.";
            EditorUtility.DisplayDialog("Screen built", report, "OK");
        }

        private const string SpriteFolder = "Assets/Art/UI/";

        /// <summary>Loads (or creates) Resources/UiSkin.asset and fills every EMPTY slot it can find. Never overwrites a slot you set.</summary>
        internal static UiSkin EnsureSkin()
        {
            const string path = "Assets/Resources/UiSkin.asset";
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            var s = AssetDatabase.LoadAssetAtPath<UiSkin>(path);
            if (s == null)
            {
                s = ScriptableObject.CreateInstance<UiSkin>();
                AssetDatabase.CreateAsset(s, path);
            }

            var missing = new System.Collections.Generic.List<string>();
            Sprite Find(string name)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + name + ".png");
                if (sprite == null) missing.Add(name);
                return sprite;
            }
            // Palette sprites replace the earlier ui_kit_* ones; anything you set yourself is left alone.
            void Fill(ref Sprite slot, string name)
            {
                bool replaceable = slot == null || (((slot.name.StartsWith("ui_kit_") || slot.name.StartsWith("ui_pal_")) && name.StartsWith("ui_kn_")) || (slot.name == "ui_kn_button_yellow" && name == "ui_kn_button_blue"));
                if (!replaceable) return;
                var found = Find(name);
                if (found != null) slot = found;
            }
            Fill(ref s.row, "ui_kn_button_grey");
            Fill(ref s.rowChosen, "ui_kn_button_blue");
            Fill(ref s.frame, "ui_kn_frame");
            Fill(ref s.frameGood, "ui_kn_frame_good");
            Fill(ref s.frameBad, "ui_kn_frame_bad");
            Fill(ref s.buttonMain, "ui_kn_button_blue");
            Fill(ref s.buttonSecondary, "ui_kn_button_blue");
            Fill(ref s.buttonGo, "ui_kn_button_green");
            Fill(ref s.arrowLeft, "ui_kn_arrow_left");
            Fill(ref s.arrowRight, "ui_kn_arrow_right");
            Fill(ref s.dotOn, "ui_kn_dot_on");
            Fill(ref s.dotOff, "ui_kn_dot_off");

            // One-time: switch an existing skin asset to the palette colours (its old colours were saved in the asset).
            if (s.paletteVersion < 1)
            {
                var fresh = ScriptableObject.CreateInstance<UiSkin>();
                s.backgroundColor = fresh.backgroundColor; s.panelColor = fresh.panelColor; s.chosenColor = fresh.chosenColor;
                s.mainColor = fresh.mainColor; s.secondaryColor = fresh.secondaryColor; s.goColor = fresh.goColor;
                s.textColor = fresh.textColor; s.correctTextColor = fresh.correctTextColor; s.wrongTextColor = fresh.wrongTextColor;
                s.paletteVersion = 1;
                Object.DestroyImmediate(fresh);
            }

            if (s.font == null) s.font = FindFont("Londrina", "Black", "Bold", "Regular");
            if (s.bodyFont == null) s.bodyFont = FindFont("Exo2", "SemiBold", "Medium", "Regular");

            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            if (missing.Count > 0)
                Debug.LogWarning("UI Skin: these sprites were not found in " + SpriteFolder + " (those parts use the plain built-in shapes): " + string.Join(", ", missing));
            Debug.Log("UI Skin: font = " + (s.font != null ? s.font.name : "none") + ", body font = " + (s.bodyFont != null ? s.bodyFont.name : "none"));
            return s;
        }

        /// <summary>Finds a TMP font asset whose name contains the family, preferring the first weight word that matches.</summary>
        private static TMP_FontAsset FindFont(string family, params string[] preferredWeights)
        {
            var found = new System.Collections.Generic.List<TMP_FontAsset>();
            foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name.Replace(" ", "").Replace("_", "").ToLowerInvariant().Contains(family.ToLowerInvariant())) found.Add(asset);
            }
            foreach (var weight in preferredWeights)
                foreach (var asset in found)
                    if (asset.name.ToLowerInvariant().Contains(weight.ToLowerInvariant())) return asset;
            return found.Count > 0 ? found[0] : null;
        }

        /// <summary>The tray of 5 slots under the title: the words with the most votes right now. Tap one to vote for it (or remove your vote).</summary>
        private static VoteTray AddTray(RectTransform vote)
        {
            var tray = RaceHudBuilder.MakeRect("Tray", vote);
            tray.anchorMin = new Vector2(0f, 1f); tray.anchorMax = new Vector2(1f, 1f); tray.pivot = new Vector2(0.5f, 1f);
            tray.offsetMin = new Vector2(60, 0); tray.offsetMax = new Vector2(-60, 0);
            tray.sizeDelta = new Vector2(-120f, 100f);
            tray.anchoredPosition = new Vector2(0, -235f);
            var layout = tray.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;

            var sprite = skin.rowChosen != null ? skin.rowChosen : skin.row;
            var slots = new Button[5];
            for (int i = 0; i < slots.Length; i++)
            {
                var rect = RaceHudBuilder.MakeRect("TraySlot" + (i + 1), tray);
                var image = rect.gameObject.AddComponent<Image>();
                image.sprite = sprite;
                image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                image.color = skin.RowChosenColor;
                slots[i] = rect.gameObject.AddComponent<Button>();
                slots[i].targetGraphic = image;

                var label = RaceHudBuilder.MakeText("Label", rect, "-", 36, TextAlignmentOptions.Center, Color.white);
                RaceHudBuilder.Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(20, 8); label.rectTransform.offsetMax = new Vector2(-20, -8);
                label.enableAutoSizing = true; label.fontSizeMax = 36; label.fontSizeMin = 18;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Truncate;
            }

            var trayView = tray.gameObject.AddComponent<VoteTray>();
            var trayObject = new SerializedObject(trayView);
            var slotProperty = trayObject.FindProperty("slots");
            slotProperty.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++) slotProperty.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            trayObject.ApplyModifiedPropertiesWithoutUndo();
            return trayView;
        }

        internal static Sprite Pick(Sprite custom, Sprite fallback) => custom != null ? custom : fallback;

        /// <summary>If the skin has an arrow icon, draw it on the button and hide the < or > text.</summary>
        internal static void AddArrowIcon(Button button, Sprite icon)
        {
            if (icon == null) return;
            var label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = "";
            var rect = RaceHudBuilder.MakeRect("Icon", button.transform);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(64, 64);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = icon; image.preserveAspect = true; image.raycastTarget = false;
            rect.sizeDelta = new Vector2(96, 96);

            // Arrow only: hide the button's own background and let the arrow itself react to presses / disabled.
            var background = button.GetComponent<Image>();
            if (background != null) background.color = new Color(1f, 1f, 1f, 0f); // still catches taps
            button.targetGraphic = image;
        }

        private static void BottomText(TMP_Text text, float y)
        {
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            text.rectTransform.pivot = new Vector2(0.5f, 0f);
            text.rectTransform.anchoredPosition = new Vector2(0, y);
            text.rectTransform.sizeDelta = new Vector2(960, 70);
        }

        private static Button MakeBottomButton(string name, RectTransform parent, Sprite sprite, Color color, string label)
        {
            var button = LobbyBuilder.MakeButton(name, parent, sprite, color, label, 54, new Vector2(700, 120));
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0, 60);
            return button;
        }
    }
}
