using System.Collections.Generic;
using UnityEngine;

namespace SignRacers.Track
{
    /// <summary>
    /// The road itself, built by the line: the road picture, the solid floor and the two walls, as child objects named
    /// Road, RoadFloor, WallLeft and WallRight. Everything is set on this one component. It rebuilds itself in the editor
    /// whenever the line, a setting, a TrackGap or a TrackShortcut changes.
    /// </summary>
    public abstract partial class SplineLine
    {
        [Header("Road (built by this line)")]
        [Tooltip("Build the road picture, the solid floor and the walls from this line. Sign Racers > Merge Road Into Track turns this on and removes the old separate Road and RoadColliders objects.")]
        [SerializeField] private bool buildRoad;
        [Tooltip("Drag your own road material here. Empty: the road keeps whatever material it already has.")]
        [SerializeField] private Material roadMaterial;
        [Tooltip("How far along the road one repeat of the texture covers.")]
        [SerializeField] private float textureTileLength = 10f;
        [Tooltip("Lifts the road a little above the line so it doesn't flicker against the ground. A shortcut uses a bit more so it doesn't flicker against the main road.")]
        [SerializeField] private float heightAboveTrack = 0.08f;
        [Tooltip("Distance between steps along the curve. Smaller is smoother but heavier.")]
        [SerializeField] private float stepLength = 2f;

        [Header("Floor and walls")]
        [Tooltip("How thick the invisible floor is, so a fast kart cannot slip through.")]
        [SerializeField] private float floorThickness = 0.6f;
        [SerializeField] private float wallHeight = 3f;
        [SerializeField] private float wallThickness = 1f;
        [Tooltip("Space between the road's edge and the wall.")]
        [SerializeField] private float wallGap = 0f;
        [SerializeField] private bool showWalls = true;
        [Tooltip("Drag your own wall material here. Empty: the walls keep whatever material they already have.")]
        [SerializeField] private Material wallMaterial;

        private int roadHash = int.MinValue;

        /// <summary>Rebuilds every road in the open scene (used after a gap or shortcut is added or moved).</summary>
        public static void RebuildAll()
        {
            foreach (var line in FindObjectsByType<SplineLine>(FindObjectsSortMode.None)) line.BuildRoad();
        }

        private void RoadUpdate()
        {
            if (buildRoad && RoadHash() != roadHash) BuildRoad();
        }

        private int RoadHash()
        {
            unchecked
            {
                int h = ComputeShapeHash();
                h = h * 31 + TrackGap.GapHash() + TrackShortcut.Hash() * 7;
                h = h * 31 + stepLength.GetHashCode() + heightAboveTrack.GetHashCode() * 3 + textureTileLength.GetHashCode() * 5;
                h = h * 31 + floorThickness.GetHashCode() + wallHeight.GetHashCode() * 3 + wallThickness.GetHashCode() * 5 + wallGap.GetHashCode() * 7;
                h = h * 31 + (showWalls ? 1 : 0) + (roadMaterial != null ? roadMaterial.GetInstanceID() : 0) + (wallMaterial != null ? wallMaterial.GetInstanceID() * 3 : 0);
                return h;
            }
        }

        [ContextMenu("Build Road")]
        public void BuildRoad()
        {
            if (!buildRoad) return;
            EnsureBuilt();
            if (!IsValid) return;

            float length = TotalLength;
            int steps = Mathf.Max(8, Mathf.CeilToInt(length / Mathf.Max(0.5f, stepLength)));
            float half = roadWidth * 0.5f, inner = half + wallGap, outer = inner + wallThickness;
            const float sink = 0.5f;   // walls reach a little below the road so there is no gap at their foot

            var roadPoints = new Vector3[(steps + 1) * 2];
            var uvs = new Vector2[roadPoints.Length];
            var floor = new Vector3[(steps + 1) * 4];
            var left = new Vector3[(steps + 1) * 4];
            var right = new Vector3[(steps + 1) * 4];
            var main = IsClosed ? null : FindFirstObjectByType<TrackPath>();
            float wallMid = (inner + outer) * 0.5f;
            var noRoad = new bool[steps];
            var noLeft = new bool[steps];
            var noRight = new bool[steps];

            for (int i = 0; i <= steps; i++)
            {
                Vector3 position = GetPosition(length * i / steps, out Vector3 forward);
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
                Vector3 center = position + Vector3.up * heightAboveTrack;
                Vector3 up = Vector3.up;

                roadPoints[i * 2] = Local(center - side * half);
                roadPoints[i * 2 + 1] = Local(center + side * half);
                float v = length * i / steps / Mathf.Max(0.1f, textureTileLength);
                uvs[i * 2] = new Vector2(0f, v);
                uvs[i * 2 + 1] = new Vector2(1f, v);

                int k = i * 4;
                floor[k] = roadPoints[i * 2];
                floor[k + 1] = roadPoints[i * 2 + 1];
                floor[k + 2] = Local(center + side * half - up * floorThickness);
                floor[k + 3] = Local(center - side * half - up * floorThickness);

                right[k] = Local(center + side * inner - up * sink);
                right[k + 1] = Local(center + side * inner + up * wallHeight);
                right[k + 2] = Local(center + side * outer + up * wallHeight);
                right[k + 3] = Local(center + side * outer - up * sink);

                left[k] = Local(center - side * inner - up * sink);
                left[k + 1] = Local(center - side * inner + up * wallHeight);
                left[k + 2] = Local(center - side * outer + up * wallHeight);
                left[k + 3] = Local(center - side * outer - up * sink);

                if (i == steps) continue;
                float mid = length * (i + 0.5f) / steps;
                noRoad[i] = TrackGap.InGap(this, mid);

                // A wall is left out wherever another road crosses it, so karts can drive on and off. This follows the real
                // shapes and widths, so it still works if the road is made wider or the shortcut is moved.
                Vector3 middle = GetPosition(mid, out Vector3 dir);
                Vector3 sideDir = Vector3.Cross(Vector3.up, dir).normalized;
                noLeft[i] = CrossedByOtherRoad(middle - sideDir * wallMid, main);
                noRight[i] = CrossedByOtherRoad(middle + sideDir * wallMid, main);
            }

            // Road picture: a strip, left to right, step by step (none in a gap).
            var strip = new List<int>(steps * 6);
            for (int i = 0; i < steps; i++)
            {
                if (noRoad[i]) continue;
                int l0 = i * 2, r0 = l0 + 1, l1 = l0 + 2, r1 = l0 + 3;
                strip.AddRange(new[] { l0, l1, r1, l0, r1, r0 });
            }

            ShowPart("Road", Fill("Road", roadPoints, strip, uvs), true, true, false, roadMaterial, new Color(0.22f, 0.22f, 0.25f), "RoadDefault");
            ShowPart("RoadFloor", Fill("RoadFloor", floor, Tube(steps, noRoad), null), false, false, true, null, default, null);
            ShowPart("WallLeft", Fill("WallLeft", left, Tube(steps, noLeft), null), showWalls, false, true, wallMaterial, new Color(0.8f, 0.3f, 0.25f), "WallDefault");
            ShowPart("WallRight", Fill("WallRight", right, Tube(steps, noRight), null), showWalls, false, true, wallMaterial, new Color(0.8f, 0.3f, 0.25f), "WallDefault");

            roadHash = RoadHash();
        }

        /// <summary>True if a wall point lies on a shortcut (when this is the main loop) or on the main road (when this is a shortcut).</summary>
        private bool CrossedByOtherRoad(Vector3 point, TrackPath main)
        {
            const float margin = 1.5f;
            if (main != null)
            {
                main.Nearest(point, out float mainSq);
                float reach = main.RoadWidth * 0.5f + margin;
                return mainSq < reach * reach;
            }
            foreach (var shortcut in TrackShortcut.All)
            {
                shortcut.Nearest(point, out float sq);
                float reach = shortcut.RoadWidth * 0.5f + margin;
                if (sq < reach * reach) return true;
            }
            return false;
        }

        private Vector3 Local(Vector3 world) => transform.InverseTransformPoint(world);

        /// <summary>Joins rings of 4 points into a closed tube, every face both ways so it is solid from either side. Skips steps marked true.</summary>
        private static List<int> Tube(int steps, bool[] skip)
        {
            var triangles = new List<int>(steps * 48);
            for (int i = 0; i < steps; i++)
            {
                if (skip[i]) continue;
                for (int j = 0; j < 4; j++)
                {
                    int a = i * 4 + j, b = i * 4 + (j + 1) % 4, c = (i + 1) * 4 + (j + 1) % 4, d = (i + 1) * 4 + j;
                    triangles.AddRange(new[] { a, b, c, a, c, d, a, c, b, a, d, c });
                }
            }
            return triangles;
        }

        private readonly Dictionary<string, Mesh> meshes = new();

        private Mesh Fill(string name, Vector3[] points, List<int> triangles, Vector2[] uvs)
        {
            if (!meshes.TryGetValue(name, out Mesh mesh) || mesh == null) meshes[name] = mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = points;
            if (uvs != null) mesh.uv = uvs;
            mesh.SetTriangles(triangles, 0);
            // Every point lights as "up": working the lighting out from faces that go both ways cancels it to nothing (dark stripes).
            var normals = new Vector3[points.Length];
            System.Array.Fill(normals, Vector3.up);
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void ShowPart(string name, Mesh mesh, bool visible, bool flatRoad, bool solid, Material material, Color fallback, string fallbackName)
        {
            Transform child = transform.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(transform, false);
            }
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;

            if (solid)
            {
                var collider = child.GetComponent<MeshCollider>();
                if (collider == null) collider = child.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = null;   // forces the physics shape to be rebuilt
                collider.sharedMesh = mesh;
            }

            var filter = child.GetComponent<MeshFilter>();
            var meshRenderer = child.GetComponent<MeshRenderer>();
            if (!visible && !flatRoad)
            {
                if (meshRenderer != null) meshRenderer.enabled = false;
                return;
            }
            if (filter == null) filter = child.gameObject.AddComponent<MeshFilter>();
            if (meshRenderer == null) meshRenderer = child.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh = mesh;
            meshRenderer.enabled = true;
            meshRenderer.shadowCastingMode = flatRoad ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;

            if (material != null) { meshRenderer.sharedMaterial = material; return; }
            // Slot empty: no default is made. Whatever material is on this part stays, and a new part stays empty until you add one.
        }
    }
}
