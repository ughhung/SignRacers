using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// Slides a repeating picture sideways forever, like the splash screen's road.
    /// Put it on a Raw Image that fills the screen. The texture's Wrap Mode must be Repeat.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class ScrollingImage : MonoBehaviour
    {
        [Tooltip("Screen widths per second. Positive slides right, negative slides left.")]
        [SerializeField] private float speed = 0.25f;

        private RawImage image;

        private void Awake() => image = GetComponent<RawImage>();

        private void Update()
        {
            // Unscaled time, so it keeps moving even if the game is paused while loading.
            Rect view = image.uvRect;
            view.x = Mathf.Repeat(view.x - speed * Time.unscaledDeltaTime, 1f);
            image.uvRect = view;
        }
    }
}
