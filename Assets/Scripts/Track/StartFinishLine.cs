using UnityEngine;

namespace SignRacers.Track
{
    /// <summary>
    /// A black-and-white checkered strip across the road at the start/finish line.
    /// Karts start at distance 0 and each race ends when a kart returns there, so this one
    /// strip is both the start and the finish. In the editor it follows the track as you
    /// reshape it. Put it on an empty top-level object (the script positions it).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class StartFinishLine : MonoBehaviour
    {
        private const string MeshName = "StartFinishLine";
        private const string MaterialName = "StartFinishLine";

        [SerializeField] private TrackPath track;

        [Header("Placement")]
        [Tooltip("Distance along the track. 0 is the start and finish line.")]
        [SerializeField] private float distance = 0f;
        [Tooltip("Across the road. Match the road's width.")]
        [SerializeField] private float width = 16f;
        [Tooltip("Along the road: how thick the strip is.")]
        [SerializeField] private float depth = 2f;
        [Tooltip("Lift above the track curve. Keep it above the road's own lift so they don't flicker.")]
        [SerializeField] private float heightAboveTrack = 0.15f;

        [Header("Look")]
        [SerializeField] private int tilesAcross = 8;
        [SerializeField] private int tilesAlong = 2;
        [Tooltip("Leave empty for a black and white checkered strip.")]
        [SerializeField] private Material customMaterial;

        [Header("Editor")]
        [SerializeField] private bool autoUpdateInEditor = true;
        [Tooltip("Tick this if the strip is invisible from above.")]
        [SerializeField] private bool flipFaces;

        private int lastHash = int.MinValue;

        private void OnEnable() => Generate();

        private void Update()
        {
            if (Application.isPlaying || !autoUpdateInEditor) return;
            if (track == null) track = FindFirstObjectByType<TrackPath>();
            if (track == null) return;

            if (CurrentHash() != lastHash) Generate();
        }

        private int CurrentHash()
        {
            unchecked
            {
                int hash = track.ComputeShapeHash();
                hash = hash * 31 + distance.GetHashCode();
                hash = hash * 31 + width.GetHashCode();
                hash = hash * 31 + depth.GetHashCode();
                hash = hash * 31 + heightAboveTrack.GetHashCode();
                hash = hash * 31 + tilesAcross;
                hash = hash * 31 + tilesAlong;
                hash = hash * 31 + (flipFaces ? 1 : 0);
                hash = hash * 31 + (customMaterial != null ? customMaterial.GetInstanceID() : 0);
                return hash;
            }
        }

        [ContextMenu("Generate Start Line")]
        public void Generate()
        {
            if (track == null) track = FindFirstObjectByType<TrackPath>();
            if (track == null)
            {
                Debug.LogWarning("[StartFinishLine] No TrackPath found in the scene.", this);
                return;
            }

            track.EnsureBuilt();
            if (!track.IsValid) return;

            // Sit on the track, turned to face along it. The mesh below is built at full size,
            // so the object's own scale must stay 1.
            Vector3 position = track.GetPosition(distance, out Vector3 forward);
            transform.SetPositionAndRotation(position + Vector3.up * heightAboveTrack, Quaternion.LookRotation(forward, Vector3.up));
            transform.localScale = Vector3.one;

            BuildMesh();
            ApplyMaterial();
            lastHash = CurrentHash();
        }

        private void BuildMesh()
        {
            float halfWidth = width * 0.5f;
            float halfDepth = depth * 0.5f;

            // A flat rectangle: x runs across the road, z runs along it.
            var vertices = new[]
            {
                new Vector3(-halfWidth, 0f, -halfDepth), // 0 back-left
                new Vector3( halfWidth, 0f, -halfDepth), // 1 back-right
                new Vector3(-halfWidth, 0f,  halfDepth), // 2 front-left
                new Vector3( halfWidth, 0f,  halfDepth), // 3 front-right
            };
            var uvs = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            int[] triangles = flipFaces
                ? new[] { 0, 3, 2, 0, 1, 3 }
                : new[] { 0, 2, 3, 0, 3, 1 };

            var filter = GetComponent<MeshFilter>();
            Mesh mesh = filter.sharedMesh;
            if (mesh == null || mesh.name != MeshName)
            {
                mesh = new Mesh { name = MeshName };
                filter.sharedMesh = mesh;
            }
            else
            {
                mesh.Clear();
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void ApplyMaterial()
        {
            var meshRenderer = GetComponent<MeshRenderer>();

            if (customMaterial != null)
            {
                meshRenderer.sharedMaterial = customMaterial;
                return;
            }

            // Reuse the material saved in the scene if there is one. Only look the shader up when
            // creating it, so a built game never needs to find it by name.
            Material material = meshRenderer.sharedMaterial;
            if (material == null || material.name != MaterialName)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null) return;

                material = new Material(shader) { name = MaterialName };
                meshRenderer.sharedMaterial = material;
            }

            material.color = Color.white;
            material.SetFloat("_Smoothness", 0f);
            material.mainTexture = BuildCheckerTexture();
        }

        // One pixel per tile, drawn with point filtering, so each tile is a crisp square.
        private Texture2D BuildCheckerTexture()
        {
            int w = Mathf.Max(1, tilesAcross);
            int h = Mathf.Max(1, tilesAlong);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Checker",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    texture.SetPixel(x, y, (x + y) % 2 == 0 ? Color.white : new Color(0.08f, 0.08f, 0.08f));

            texture.Apply();
            return texture;
        }
    }
}
