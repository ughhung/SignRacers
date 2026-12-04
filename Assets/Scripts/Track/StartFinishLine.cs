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

        [SerializeField] private TrackPath track;

        [Header("Placement")]
        [Tooltip("Distance along the track. 0 is the start and finish line.")]
        [SerializeField] private float distance = 0f;
        private float width => track != null ? track.RoadWidth : 16f;   // set on the track line (Road Width)
        [Tooltip("Along the road: how thick the strip is.")]
        [SerializeField] private float depth = 2f;
        [Tooltip("Lift above the track curve. Keep it above the road's own lift so they don't flicker.")]
        [SerializeField] private float heightAboveTrack = 0.15f;

        [Header("Look")]
        [Tooltip("Drag your own material here (a checkered one, for example).")]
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

            // Custom Material empty: nothing is made. Whatever material is on the strip stays.
        }
    }
}
