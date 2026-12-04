using SignRacers.Skins;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SignRacers.Core;

namespace SignRacers.UI
{
    /// <summary>
    /// The kart picture on the main menu's home screen (KartShowcase, made by Sign Racers > Add Home Showcase).
    /// It places a copy of the KartStage prefab (turntable, plinth, light, camera) far from the menu, with your equipped skin on it. The stage
    /// camera draws into a Render Texture instead of the screen. That texture is shown by the Raw Image this sits on, so the kart is part of the UI:
    /// it sits over the menu background and can be tapped. Tapping it opens the Locker.
    /// The camera only runs while the home screen is showing. Coming back from the Locker reloads the menu, so the newly equipped skin shows.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class HomeKartShowcase : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private SkinCatalog catalog;
        [Tooltip("The photo studio (Assets/Prefabs/KartStage.prefab). Open it to change the camera, light or plinth.")]
        [SerializeField] private KartStage stagePrefab;
        [SerializeField] private string lockerScene = "Locker";
        [Tooltip("Degrees per second the kart turns.")]
        [SerializeField] private float spinSpeed = 20f;
        [Tooltip("Size of the picture in pixels. Keep the same shape as the Aspect Ratio Fitter on this object (800 x 700).")]
        [SerializeField] private Vector2Int textureSize = new Vector2Int(800, 700);
        [Tooltip("Where the hidden stage is. Anywhere the menu camera never looks.")]
        [SerializeField] private Vector3 stagePosition = new Vector3(0f, -500f, 0f);

        private RenderTexture texture;
        private KartStage stage;
        private Transform turntable;
        private Camera studioCamera;

        private void Awake()
        {
            if (catalog == null || stagePrefab == null)
            {
                Debug.LogError("[Home] The SkinCatalog or the Stage Prefab is not set on the home kart picture.", this);
                return;
            }

            PlayerSave.EnsureDefaults(catalog);
            BuildStage();
            SkinPreview.Spawn(catalog.Equipped?.prefab, turntable);
        }

        private void BuildStage()
        {
            texture = new RenderTexture(textureSize.x, textureSize.y, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "HomeKartShowcase" };
            var raw = GetComponent<RawImage>();
            raw.texture = texture;
            raw.color = Color.white; // the tool tints it faintly in the editor, so you can see where it is

            stage = Instantiate(stagePrefab, stagePosition, Quaternion.identity);
            turntable = stage.Turntable;
            studioCamera = stage.StudioCamera;
            studioCamera.targetTexture = texture;
            studioCamera.enabled = isActiveAndEnabled;
        }

        // The camera only runs while the home screen is showing.
        private void OnEnable()
        {
            if (studioCamera != null) studioCamera.enabled = true;
        }

        private void OnDisable()
        {
            if (studioCamera != null) studioCamera.enabled = false;
        }

        private void OnDestroy()
        {
            if (texture != null)
            {
                texture.Release();
                Destroy(texture);
            }
            if (stage != null) Destroy(stage.gameObject);
        }

        private void Update()
        {
            if (turntable != null) turntable.Rotate(0f, spinSpeed * Time.deltaTime, 0f);
        }

        public void OnPointerClick(PointerEventData eventData) => SceneManager.LoadScene(lockerScene);
    }
}
