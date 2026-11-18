#if UNITY_EDITOR
using SignRacers.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the Solo "Choose a track" screen as a real panel in the MainMenu scene: Sign Racers > Add Track Panel To Menu.
/// Open the MainMenu scene first. It copies your Solo, Back and word-counter text so the screen matches your menu,
/// then connects it to MenuController. Afterwards it is an ordinary panel (called TrackPanel, next to HomePanel and
/// PickerPanel) that you can move, resize and restyle. Put this file in a folder named Editor.
/// </summary>
public static class AddTrackPanelToMenu
{
    [MenuItem("Sign Racers/Add Track Panel To Menu")]
    public static void Build()
    {
        var menu = Object.FindFirstObjectByType<MenuController>();
        if (menu == null)
        {
            EditorUtility.DisplayDialog("Open the menu scene", "Open the MainMenu scene first (the one with the MenuController), then run this again.", "OK");
            return;
        }

        var serialized = new SerializedObject(menu);
        var homePanel = serialized.FindProperty("homePanel")?.objectReferenceValue as GameObject;
        var pickerPanel = serialized.FindProperty("pickerPanel")?.objectReferenceValue as GameObject;
        var soloButton = serialized.FindProperty("soloButton")?.objectReferenceValue as Button;
        var backButton = serialized.FindProperty("backButton")?.objectReferenceValue as Button;
        var counterText = serialized.FindProperty("counterText")?.objectReferenceValue as TMP_Text;
        var trackProperty = serialized.FindProperty("trackPanel");

        if (trackProperty == null)
        {
            EditorUtility.DisplayDialog("Update MenuController first",
                "MenuController has no Track Panel slot yet. Paste the new MenuController.cs over the old one, wait for Unity to compile, then run this again.", "OK");
            return;
        }
        if (homePanel == null || pickerPanel == null || soloButton == null || backButton == null)
        {
            EditorUtility.DisplayDialog("Menu not connected", "MenuController is missing its Home panel, Picker panel, Solo button or Back button.", "OK");
            return;
        }
        if (trackProperty.objectReferenceValue != null)
        {
            EditorUtility.DisplayDialog("Already built", "The menu already has a Track Panel. Delete it (and clear the slot) first if you want to build it again.", "OK");
            return;
        }

        Transform parent = pickerPanel.transform.parent;
        float buttonWidth = Mathf.Max(600f, ((RectTransform)soloButton.transform).rect.width);
        float buttonHeight = Mathf.Max(120f, ((RectTransform)soloButton.transform).rect.height);

        // The panel
        var panel = new GameObject("TrackPanel", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(panel, "Add Track Panel");
        panel.transform.SetParent(parent, false);
        var panelRect = (RectTransform)panel.transform;
        Stretch(panelRect);

        // Title (copied from the word picker's counter text, so it has the menu's font and colour)
        if (counterText != null)
        {
            var title = Object.Instantiate(counterText.gameObject, panel.transform);
            title.name = "Title";
            var titleText = title.GetComponent<TMP_Text>();
            titleText.text = "Choose a track";
            titleText.alignment = TextAlignmentOptions.Center;
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -60f);
            titleRect.sizeDelta = new Vector2(0f, 140f);
        }

        // The list the track buttons go into
        var list = new GameObject("TrackList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        list.transform.SetParent(panel.transform, false);
        var listRect = (RectTransform)list.transform;
        listRect.anchorMin = new Vector2(0f, 0.2f);
        listRect.anchorMax = new Vector2(1f, 0.8f);
        listRect.offsetMin = Vector2.zero;
        listRect.offsetMax = Vector2.zero;
        var layout = list.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.spacing = 24f;
        layout.padding = new RectOffset(48, 48, 0, 0);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // A hidden button that MenuController copies once per track (copied from the Solo button)
        var template = Object.Instantiate(soloButton.gameObject, list.transform);
        template.name = "TrackButtonTemplate";
        var templateButton = template.GetComponent<Button>();
        templateButton.onClick.RemoveAllListeners();
        var element = template.GetComponent<LayoutElement>();
        if (element == null) element = template.AddComponent<LayoutElement>();
        element.preferredHeight = buttonHeight;
        element.minHeight = buttonHeight;
        var templateText = template.GetComponentInChildren<TMP_Text>(true);
        if (templateText != null) templateText.text = "Track";
        template.SetActive(false);

        // Back (copied from the word picker's Back button)
        var back = Object.Instantiate(backButton.gameObject, panel.transform);
        back.name = "BackButton";
        var backButtonCopy = back.GetComponent<Button>();
        backButtonCopy.onClick.RemoveAllListeners();
        var backRect = (RectTransform)back.transform;
        backRect.anchorMin = new Vector2(0.5f, 0f);
        backRect.anchorMax = new Vector2(0.5f, 0f);
        backRect.pivot = new Vector2(0.5f, 0f);
        backRect.anchoredPosition = new Vector2(0f, 60f);
        backRect.sizeDelta = new Vector2(buttonWidth, buttonHeight);

        // Connect it to MenuController
        serialized.Update();
        trackProperty.objectReferenceValue = panel;
        serialized.FindProperty("trackListContent").objectReferenceValue = listRect;
        serialized.FindProperty("trackButtonTemplate").objectReferenceValue = templateButton;
        serialized.FindProperty("trackBackButton").objectReferenceValue = backButtonCopy;
        serialized.ApplyModifiedProperties();

        // Hidden like the other panels (the menu turns the right one on). Tick it on in the Inspector to edit it.
        panel.SetActive(false);

        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        EditorSceneManager.SaveScene(menu.gameObject.scene);
        Selection.activeGameObject = panel;
        Debug.Log("[TrackPanel] Added TrackPanel to the menu and saved the scene. Tick the box next to its name in the Inspector to see and edit it.");
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
#endif
