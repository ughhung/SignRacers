using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.Signs
{
    /// <summary>
    /// The shared sign toolkit prefab (Assets/Prefabs/SignToolkit.prefab): the reference Video player plus CameraRoot
    /// (our ASL object + the toolkit's Sign Recognizer). One copy per scene.
    /// Menu: camera stays OFF until a screen asks for it.
    /// Race: tick Always On and set Dock Slot to the HUD's CameraArea; the camera preview is moved into that slot and never switches off.
    /// (Except in Tap mode, where the player never signs, and in an online room whose mode is not known yet: the camera stays off, see ApplyMode.)
    /// The reference video can be borrowed by a screen: PlayVideoIn puts it into a slot (filling it, cropping the sides or top and bottom), StopVideo gives it back.
    /// </summary>
    public class SignToolkit : MonoBehaviour
    {
        [Tooltip("The object holding ASL and Sign Recognizer. Inactive until the camera is needed.")]
        [SerializeField] private GameObject cameraRoot;
        [Tooltip("Race scene: keep the camera on and ignore requests to switch it off.")]
        [SerializeField] private bool alwaysOn;
        [Tooltip("Race scene: the HUD camera box (RaceHudCanvas > SafeArea > CameraArea). The camera preview moves into it.")]
        [SerializeField] private RectTransform dockSlot;
        /// <summary>Where the Tap video is cropped around: X 0 = left edge, 1 = right edge; Y 0 = bottom, 1 = top. 0.5, 0.5 is the middle. Change the numbers here.</summary>
        private static readonly Vector2 CropCenter = new Vector2(0.5f, 0.5f);

        /// <summary>The toolkit of the current scene (one per scene).</summary>
        public static SignToolkit Instance { get; private set; }
        public AslRecognizer Recognizer { get; private set; }
        public ReferenceVideo Video { get; private set; }

        private Transform videoHome;
        private Vector3 fitKey;   // slot width, slot height and clip width the video was last fitted for

        private bool docked;

        private void Awake()
        {
            Instance = this;
            PromptModeChoice.Applied += ApplyMode;
            Video = GetComponentInChildren<ReferenceVideo>(true);
            if (Video != null) videoHome = Video.transform.parent;
            if (cameraRoot == null) return;
            Recognizer = cameraRoot.GetComponentInChildren<AslRecognizer>(true);
            ApplyMode();
        }

        /// <summary>
        /// Race scene (Always On): switches the camera to match the prompt mode: on for Sign and Hybrid, off for Tap, and off while an online room
        /// has not told this device its mode yet. Runs when the scene starts and again when the room's mode arrives (PromptModeChoice.Applied).
        /// The first time the camera comes on, its picture moves into the HUD's camera box.
        /// </summary>
        private void ApplyMode()
        {
            if (!alwaysOn || cameraRoot == null) return;
            bool on = PromptModeChoice.Known && PromptModeChoice.NeedsCamera;
            if (cameraRoot.activeSelf != on) cameraRoot.SetActive(on);
            if (on && !docked) Dock();
        }

        private void Dock()
        {
            docked = true;
            if (dockSlot == null || Recognizer == null || Recognizer.View == null) return;
            var view = (RectTransform)Recognizer.View.transform;
            view.SetParent(dockSlot, false);
            view.SetAsFirstSibling();
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = view.offsetMax = Vector2.zero;
            view.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            PromptModeChoice.Applied -= ApplyMode;
            if (Instance == this) Instance = null;
        }

        /// <summary>Shows the clip for this word inside a slot (over whatever is there) and starts it. Returns false if it can't be played.</summary>
        public bool PlayVideoIn(RectTransform slot, string word)
        {
            if (Video == null || slot == null) return false;
            var rect = (RectTransform)Video.transform;
            rect.SetParent(slot, false);
            rect.SetAsLastSibling();
            Video.gameObject.SetActive(true);
            fitKey = Vector3.zero;
            RefitVideo(slot);
            return Video.Play(word);
        }

        /// <summary>Re-fits the borrowed video to its slot when the slot grew or shrank or the clip's size became known. Cheap: does nothing otherwise.</summary>
        public void RefitVideo(RectTransform slot)
        {
            if (Video == null) return;
            var rect = (RectTransform)Video.transform;
            var image = rect.GetComponent<RawImage>();
            var key = new Vector3(slot.rect.width, slot.rect.height, image != null && image.texture != null ? image.texture.width : 0f);
            if (key == fitKey) return;
            fitKey = key;
            FillVideoInto(image, slot);
        }

        /// <summary>Stretches the clip over the whole box and crops the picture to the box's shape, around CropCenter: never squashed, no bars.</summary>
        private void FillVideoInto(RawImage image, RectTransform box)
        {
            var clip = (RectTransform)image.transform;
            var fitter = clip.GetComponent<AspectRatioFitter>();
            if (fitter != null) fitter.enabled = false;

            clip.anchorMin = Vector2.zero;
            clip.anchorMax = Vector2.one;
            clip.offsetMin = clip.offsetMax = Vector2.zero;
            clip.localScale = Vector3.one;

            float clipAspect = 16f / 9f;
            if (image.texture != null && image.texture.height > 0) clipAspect = (float)image.texture.width / image.texture.height;
            float boxAspect = box.rect.width / box.rect.height;

            float keepX = Mathf.Min(1f, boxAspect / clipAspect);   // the share of the clip's width that stays visible
            float keepY = Mathf.Min(1f, clipAspect / boxAspect);   // the share of its height that stays visible
            image.uvRect = new Rect(Mathf.Clamp(CropCenter.x - keepX * 0.5f, 0f, 1f - keepX), Mathf.Clamp(CropCenter.y - keepY * 0.5f, 0f, 1f - keepY), keepX, keepY);
        }

        /// <summary>Stops the clip and hands the player back to the toolkit, if this slot still holds it.</summary>
        public void StopVideo(RectTransform slot)
        {
            if (Video == null) return;
            if (Video.gameObject.activeSelf) { Video.Stop(); Video.gameObject.SetActive(false); }
            Video.GetComponent<RawImage>().uvRect = new Rect(0f, 0f, 1f, 1f);   // the other screens show the whole picture
            if (videoHome != null && Video.transform.parent == slot) Video.transform.SetParent(videoHome, false);
        }

        /// <summary>Centres a clip in a box at its own shape: never bigger than the box, never squashed.</summary>
        public static void FitVideoInto(RectTransform clip, RectTransform box)
        {
            var fitter = clip.GetComponent<AspectRatioFitter>();
            if (fitter != null) fitter.enabled = false;

            float aspect = 16f / 9f;
            var image = clip.GetComponent<RawImage>();
            if (image != null && image.texture != null && image.texture.height > 0) aspect = (float)image.texture.width / image.texture.height;

            Vector2 size = box.rect.size;
            float width = size.x, height = size.x / aspect;
            if (height > size.y) { height = size.y; width = size.y * aspect; }

            clip.anchorMin = clip.anchorMax = clip.pivot = new Vector2(0.5f, 0.5f);
            clip.anchoredPosition = Vector2.zero;
            clip.localScale = Vector3.one;
            clip.sizeDelta = new Vector2(width, height);
        }

        public bool CameraOn
        {
            get => cameraRoot != null && cameraRoot.activeSelf;
            set
            {
                if (cameraRoot == null || (!value && alwaysOn)) return;
                if (cameraRoot.activeSelf != value) cameraRoot.SetActive(value);
            }
        }
    }
}
