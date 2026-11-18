using System.Collections.Generic;
using UnityEngine;

namespace SignRacers.Track
{
    /// <summary>
    /// A solid ramp on the road. Put it on an empty object. It places itself on the track by distance and builds its own mesh and collider.
    /// For a gap to jump over, add a TrackGap right after it.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class JumpRamp : MonoBehaviour
    {
        [SerializeField] private SplineLine track;
        [Tooltip("Where the foot of the ramp starts, in world units along the track.")]
        [SerializeField] private float distance = 60f;
        [Tooltip("How wide the ramp is. 0 = the whole road (just inside the walls).")]
        [SerializeField] private float width;
        [Tooltip("Slides the ramp across the road. Positive = right, negative = left. Only useful when the ramp is narrower than the road.")]
        [SerializeField] private float sideOffset;
        [Tooltip("Length of the ramp along the road.")]
        [SerializeField] private float length = 8f;
        [Tooltip("Height of the ramp's top edge. Higher flings the kart further.")]
        [SerializeField] private float height = 1.6f;
        [SerializeField] private float heightAboveTrack = 0.08f;
        [SerializeField] private Material material;

        private int builtHash;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (!Application.isPlaying) Apply();
        }

        private void Apply()
        {
            if (track == null) track = FindFirstObjectByType<TrackPath>();
            if (track == null) return;
            track.EnsureBuilt();
            if (!track.IsValid) return;

            Vector3 position = track.GetPosition(distance, out Vector3 forward);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            transform.SetPositionAndRotation(position + right * sideOffset + Vector3.up * heightAboveTrack, Quaternion.LookRotation(forward, Vector3.up));

            float rampWidth = width > 0f ? width : track.RoadWidth - 0.2f;
            int hash = (rampWidth.GetHashCode() * 31 + length.GetHashCode()) * 31 + height.GetHashCode();
            var filter = GetComponent<MeshFilter>();
            if (hash == builtHash && filter.sharedMesh != null) return;
            builtHash = hash;

            // Wedge: the foot is at the road, the top edge is `height` higher at the far end. Every face is wound to face outward.
            float w = rampWidth * 0.5f;
            Vector3[] p = { new(-w, 0, 0), new(w, 0, 0), new(-w, 0, length), new(w, 0, length), new(-w, height, length), new(w, height, length) };
            int[][] faces = { new[] { 0, 4, 5, 1 }, new[] { 2, 3, 5, 4 }, new[] { 0, 1, 3, 2 }, new[] { 0, 2, 4 }, new[] { 1, 5, 3 } };

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var face in faces)
            {
                int start = vertices.Count;
                foreach (int i in face) vertices.Add(p[i]);
                for (int i = 1; i < face.Length - 1; i++) { triangles.Add(start); triangles.Add(start + i); triangles.Add(start + i + 1); }
            }

            var mesh = new Mesh { name = "JumpRamp" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;

            var collider = GetComponent<MeshCollider>();
            collider.sharedMesh = null;
            collider.sharedMesh = mesh;

            var meshRenderer = GetComponent<MeshRenderer>();
            if (material != null) meshRenderer.sharedMaterial = material;   // empty: keep whatever is already on it
        }
    }
}
