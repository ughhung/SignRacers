using SignRacers.Core;
using UnityEngine;

namespace SignRacers.Track
{
    /// <summary>
    /// Paints a white line across the road just in front of each starting slot, to show where each kart lines up.
    /// The line positions come from the GameBootstrap's Start grid settings (Column Offset, Row Spacing, Stagger, Setback),
    /// so changing those moves the boxes too. They are built when the game starts and again whenever a different track loads.
    /// Put this on the same object as GameBootstrap in the Game scene.
    /// </summary>
    public class StartGridMarkings : MonoBehaviour
    {
        [Tooltip("Optional. A material for the lines (create one with the Universal Render Pipeline/Unlit shader, white). If empty, one is made automatically.")]
        [SerializeField] private Material lineMaterial;

        [Header("Line")]
        [Tooltip("How wide each line is, across the road.")]
        [SerializeField] private float lineWidth = 3.2f;
        [Tooltip("How thick the painted line is, along the road.")]
        [SerializeField] private float lineThickness = 0.3f;
        [Tooltip("How far in front of the kart's middle the line is painted.")]
        [SerializeField] private float lineAhead = 2.5f;
        [Tooltip("Lift above the track curve. Keep it above the road's own lift (0.08) so they don't flicker.")]
        [SerializeField] private float heightAboveTrack = 0.12f;

        private const int Slots = 4;

        private GameBootstrap bootstrap;
        private Material madeMaterial;
        private int builtVersion = -1;
        private Transform holder;

        private void Update()
        {
            if (TrackLoader.LoadedName == null || TrackLoader.Version == builtVersion) return;

            if (bootstrap == null) bootstrap = GetComponent<GameBootstrap>();
            if (bootstrap == null) bootstrap = FindFirstObjectByType<GameBootstrap>();
            var track = FindFirstObjectByType<TrackPath>();
            if (bootstrap == null || track == null || !track.IsValid) return;

            Build(track);
            builtVersion = TrackLoader.Version;
        }

        private void OnDestroy()
        {
            if (madeMaterial != null) Destroy(madeMaterial);
        }

        private void Build(TrackPath track)
        {
            if (holder != null) Destroy(holder.gameObject);
            holder = new GameObject("StartGridMarkings").transform;
            holder.SetParent(transform, false);

            Material material = GetMaterial();
            for (int slot = 0; slot < Slots; slot++)
            {
                bootstrap.GridPosition(slot, out float lane, out float distance);

                Vector3 center = track.GetPosition(distance, out Vector3 forward);
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                Vector3 position = center + right * lane + forward * lineAhead + Vector3.up * heightAboveTrack;

                var box = new GameObject("GridLine" + slot, typeof(MeshFilter), typeof(MeshRenderer));
                box.transform.SetParent(holder, false);
                box.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));

                box.GetComponent<MeshFilter>().sharedMesh = BuildLine();
                var meshRenderer = box.GetComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = material;
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                meshRenderer.receiveShadows = false;
            }
        }

        private Material GetMaterial()
        {
            if (lineMaterial != null) return lineMaterial;
            if (madeMaterial != null) return madeMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) return null;

            madeMaterial = new Material(shader) { name = "GridLines", color = Color.white };
            return madeMaterial;
        }

        /// <summary>One flat strip (x runs across the road, z runs along it), centred on the object.</summary>
        private Mesh BuildLine()
        {
            float hw = lineWidth * 0.5f, hl = lineThickness * 0.5f;

            var mesh = new Mesh { name = "GridLine" };
            mesh.vertices = new[]
            {
                new Vector3(-hw, 0f, -hl), // back-left
                new Vector3( hw, 0f, -hl), // back-right
                new Vector3(-hw, 0f,  hl), // front-left
                new Vector3( hw, 0f,  hl), // front-right
            };
            mesh.triangles = new[] { 0, 2, 3, 0, 3, 1 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
