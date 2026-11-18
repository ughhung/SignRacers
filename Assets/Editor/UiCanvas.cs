using UnityEngine;
using UnityEngine.UI;
using SignRacers.UI;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// How every full-screen UI prefab starts: a screen-space canvas scaled from 1080 x 1920, plus a SafeArea for the content.
    /// The sorting orders live here so the screens always stack the same way (higher is in front).
    /// </summary>
    internal static class UiCanvas
    {
        public const int Hud = 10, Lobby = 30, Screen = 31, Settings = 60, Loading = 100;

        /// <summary>A canvas object. withGroup adds a CanvasGroup (for screens that fade in and out).</summary>
        public static GameObject Create(string name, int sortingOrder, bool withGroup)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (withGroup) root.AddComponent<CanvasGroup>();
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return root;
        }

        /// <summary>A full-stretch child that keeps its content clear of the notch, rounded corners and home bar.</summary>
        public static RectTransform AddSafeArea(Transform parent)
        {
            var safe = RaceHudBuilder.MakeRect("SafeArea", parent);
            RaceHudBuilder.Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();
            return safe;
        }
    }
}
