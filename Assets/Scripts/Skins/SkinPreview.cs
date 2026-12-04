using UnityEngine;

namespace SignRacers.Skins
{
    /// <summary>
    /// Shows a skin for display only (the Locker's turntable, the home screen's kart picture).
    /// Skin prefabs have their origin at floor level, so the skin sits where the parent sits.
    /// </summary>
    public static class SkinPreview
    {
        /// <summary>Spawns the skin under parent, upright at its origin, with its colliders removed. Returns null if there is nothing to show.</summary>
        public static GameObject Spawn(GameObject prefab, Transform parent)
        {
            if (prefab == null || parent == null) return null;

            var instance = Object.Instantiate(prefab, parent);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;

            // Visual only, so a preview never collides with anything.
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) Object.Destroy(collider);
            return instance;
        }
    }
}
