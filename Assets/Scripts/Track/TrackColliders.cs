using UnityEngine;

namespace SignRacers.Track
{
    /// <summary>
    /// Makes the road SOLID for the physics kart: a floor to drive on, plus a wall down each side of the road.
    /// It follows the same track curve as TrackRoadGenerator, so it matches the visible road.
    /// Put it on an empty child object of the Track (next to the Road). In the editor it rebuilds by itself when you
    /// reshape the track or change a setting here. (Right-click the component > Generate Colliders to force a rebuild.)
    /// The walls are also drawn (untick Show Walls to hide them; they still block karts).
    /// </summary>
    [ExecuteAlways]
    public class TrackColliders : MonoBehaviour
    {
        private const string FloorName = "RoadFloor";
        private const string LeftName = "WallLeft";
        private const string RightName = "WallRight";

        [SerializeField] private SplineLine track;

        [Header("Road")]
        private float roadWidth => track != null ? track.RoadWidth : 16f;   // set on the track line (Road Width)
        [Tooltip("Match the Road's Height Above Track (0.08), so the floor sits under the painted road.")]
        [SerializeField] private float heightAboveTrack = 0.08f;
        [Tooltip("How thick the invisible floor is, so a fast kart cannot slip through.")]
        [SerializeField] private float floorThickness = 0.6f;
        [Tooltip("Distance between steps along the curve. Smaller is smoother but heavier.")]
        [SerializeField] private float stepLength = 2f;

        [Header("Walls")]
        [SerializeField] private float wallHeight = 3f;
        [SerializeField] private float wallThickness = 1f;
        [Tooltip("Space between the road's edge and the wall. 0 puts the wall right at the edge.")]
        [SerializeField] private float wallGap = 0f;
        [Tooltip("Only for a shortcut (an open road): no walls this close to either end, so karts can drive on and off.")]
        [SerializeField] private float wallTrim = 18f;
        [SerializeField] private bool showWalls = true;
        [Tooltip("Leave empty for a plain red wall.")]
        [SerializeField] private Material wallMaterial;

        [Header("Editor")]
        [SerializeField] private bool autoUpdateInEditor = true;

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
                hash = hash * 31 + roadWidth.GetHashCode();
                hash = hash * 31 + heightAboveTrack.GetHashCode();
                hash = hash * 31 + floorThickness.GetHashCode();
                hash = hash * 31 + stepLength.GetHashCode();
                hash = hash * 31 + wallHeight.GetHashCode();
                hash = hash * 31 + wallThickness.GetHashCode();
                hash = hash * 31 + wallGap.GetHashCode();
                hash = hash * 31 + TrackGap.GapHash() + TrackShortcut.Hash() * 7;
                hash = hash * 31 + wallTrim.GetHashCode();
                hash = hash * 31 + (showWalls ? 1 : 0);
                hash = hash * 31 + (wallMaterial != null ? wallMaterial.GetInstanceID() : 0);
                hash = hash * 31 + transform.localToWorldMatrix.GetHashCode();
                return hash;
            }
        }

        [ContextMenu("Generate Colliders")]
        public void Generate()
        {
            if (track == null) track = FindFirstObjectByType<TrackPath>();
            if (track == null)
            {
                Debug.LogWarning("[TrackColliders] No TrackPath found in the scene.", this);
                return;
            }

            track.EnsureBuilt();
            if (!track.IsValid) return;

            float length = track.TotalLength;
            int steps = Mathf.Max(8, Mathf.CeilToInt(length / Mathf.Max(0.5f, stepLength)));
            float halfWidth = roadWidth * 0.5f;
            float wallInner = halfWidth + wallGap;
            float wallOuter = wallInner + wallThickness;
            const float wallSink = 0.5f; // the wall reaches a little below the road so there is no gap at its foot

            // Each step along the track has a ring of 4 points (a cross-section). Joining neighbouring rings makes a solid tube.
            var floor = new Vector3[(steps + 1) * 4];
            var left = new Vector3[(steps + 1) * 4];
            var right = new Vector3[(steps + 1) * 4];

            for (int i = 0; i <= steps; i++)
            {
                float distance = length * i / steps; // the last step lands exactly back on the start
                Vector3 position = track.GetPosition(distance, out Vector3 forward);
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
                Vector3 center = position + Vector3.up * heightAboveTrack;
                int k = i * 4;

                floor[k] = Local(center - side * halfWidth);
                floor[k + 1] = Local(center + side * halfWidth);
                floor[k + 2] = Local(center + side * halfWidth - Vector3.up * floorThickness);
                floor[k + 3] = Local(center - side * halfWidth - Vector3.up * floorThickness);

                right[k] = Local(center + side * wallInner - Vector3.up * wallSink);
                right[k + 1] = Local(center + side * wallInner + Vector3.up * wallHeight);
                right[k + 2] = Local(center + side * wallOuter + Vector3.up * wallHeight);
                right[k + 3] = Local(center + side * wallOuter - Vector3.up * wallSink);

                left[k] = Local(center - side * wallInner - Vector3.up * wallSink);
                left[k + 1] = Local(center - side * wallInner + Vector3.up * wallHeight);
                left[k + 2] = Local(center - side * wallOuter + Vector3.up * wallHeight);
                left[k + 3] = Local(center - side * wallOuter - Vector3.up * wallSink);
            }

            // Steps inside a gap get no floor (the walls stay).
            // Walls: the main loop has openings where a shortcut joins it; a shortcut has none near its two ends.
            var gap = new bool[steps];
            var noLeft = new bool[steps];
            var noRight = new bool[steps];
            for (int i = 0; i < steps; i++)
            {
                float mid = length * (i + 0.5f) / steps;
                gap[i] = TrackGap.InGap(track, mid);
                if (track.IsClosed) { noLeft[i] = TrackShortcut.WallOpen(mid, false); noRight[i] = TrackShortcut.WallOpen(mid, true); }
                else noLeft[i] = noRight[i] = mid < wallTrim || mid > length - wallTrim;
            }

            Apply(FloorName, "TrackFloorCollider", floor, steps, false, gap);
            Apply(LeftName, "TrackWallLeft", left, steps, true, noLeft);
            Apply(RightName, "TrackWallRight", right, steps, true, noRight);

            lastHash = CurrentHash();
        }

        private Vector3 Local(Vector3 world) => transform.InverseTransformPoint(world);

        private void Apply(string childName, string meshName, Vector3[] ring, int steps, bool visible, bool[] gap)
        {
            Transform child = transform.Find(childName);
            if (child == null)
            {
                var created = new GameObject(childName);
                created.transform.SetParent(transform, false);
                child = created.transform;
            }
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;

            var collider = child.GetComponent<MeshCollider>();
            if (collider == null) collider = child.gameObject.AddComponent<MeshCollider>();

            MeshFilter filter = child.GetComponent<MeshFilter>();
            MeshRenderer meshRenderer = child.GetComponent<MeshRenderer>();
            if (visible)
            {
                if (filter == null) filter = child.gameObject.AddComponent<MeshFilter>();
                if (meshRenderer == null) meshRenderer = child.gameObject.AddComponent<MeshRenderer>();
            }

            Mesh mesh = visible ? (filter != null ? filter.sharedMesh : null) : collider.sharedMesh;
            if (mesh == null || mesh.name != meshName) mesh = new Mesh { name = meshName };
            else mesh.Clear();

            BuildTube(mesh, ring, steps, gap);

            collider.sharedMesh = null; // forces the physics shape to be rebuilt
            collider.sharedMesh = mesh;

            if (visible)
            {
                filter.sharedMesh = mesh;
                meshRenderer.enabled = showWalls;
                meshRenderer.sharedMaterial = GetWallMaterial(meshRenderer.sharedMaterial);
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Joins rings of 4 points into a closed tube. Every face is added facing both ways, so it is solid from either side.</summary>
        private static void BuildTube(Mesh mesh, Vector3[] ring, int steps, bool[] gap)
        {
            var triangles = new System.Collections.Generic.List<int>(steps * 48);
            for (int i = 0; i < steps; i++)
            {
                if (gap != null && gap[i]) continue;
                for (int j = 0; j < 4; j++)
                {
                    int a = i * 4 + j;
                    int b = i * 4 + (j + 1) % 4;
                    int c = (i + 1) * 4 + (j + 1) % 4;
                    int d = (i + 1) * 4 + j;
                    triangles.AddRange(new[] { a, b, c, a, c, d, a, c, b, a, d, c });
                }
            }

            // One lighting direction for every point (up). Working the normals out from the doubled faces cancels them to nothing, which was the dark stripes.
            var normals = new Vector3[ring.Length];
            System.Array.Fill(normals, Vector3.up);

            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = ring;
            mesh.SetTriangles(triangles, 0);
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        private Material GetWallMaterial(Material current)
        {
            if (wallMaterial != null) return wallMaterial;
            if (current != null && current.name == "WallDefault") return current;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) return current;

            var material = new Material(shader) { name = "WallDefault" };
            material.color = new Color(0.8f, 0.3f, 0.25f);
            return material;
        }
    }
}
