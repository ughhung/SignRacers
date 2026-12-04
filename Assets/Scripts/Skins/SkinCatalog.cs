using System;
using System.Collections.Generic;
using UnityEngine;
using SignRacers.Core;

namespace SignRacers.Skins
{
    /// <summary>One kart skin in the catalog. The prefab is visual only: no colliders and no kart scripts.</summary>
    [Serializable]
    public class SkinEntry
    {
        [Tooltip("Unique and permanent once released, for example cat_cab. Saves refer to this ID, so never rename it.")]
        public string id = "new_skin";

        [Tooltip("Name shown in the Locker, for example Cat Cab.")]
        public string displayName = "New Skin";

        [Tooltip("Model prefab, with its base at floor level (wheels touching y = 0).")]
        public GameObject prefab;

        [Tooltip("Coins needed to unlock. Ignored when Starts Owned is ticked.")]
        public int price = 0;

        [Tooltip("Owned from the first launch. Use this for the default skin, which is free.")]
        public bool startsOwned = false;
    }

    /// <summary>
    /// The list of every kart skin. Create it once with Assets > Create > Sign Racers > Skin Catalog,
    /// then add an entry for each skin. Adding a skin means adding one entry here.
    /// </summary>
    [CreateAssetMenu(menuName = "Sign Racers/Skin Catalog", fileName = "SkinCatalog")]
    public class SkinCatalog : ScriptableObject
    {
        [SerializeField] private List<SkinEntry> skins = new List<SkinEntry>();

        public IReadOnlyList<SkinEntry> Skins => skins;

        /// <summary>The skin marked Starts Owned, or the first skin if none is marked.</summary>
        public SkinEntry DefaultSkin
        {
            get
            {
                foreach (var s in skins) if (s.startsOwned) return s;
                return skins.Count > 0 ? skins[0] : null;
            }
        }

        /// <summary>The skin the player has equipped, or the default skin if none is saved (or the saved one is no longer in the catalog).</summary>
        public SkinEntry Equipped => Find(PlayerSave.EquippedSkinId) ?? DefaultSkin;

        public SkinEntry Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var s in skins) if (s.id == id) return s;
            return null;
        }

        private void OnValidate()
        {
            var seen = new HashSet<string>();
            foreach (var s in skins)
            {
                if (string.IsNullOrEmpty(s.id)) { Debug.LogWarning("[SkinCatalog] A skin has no ID.", this); continue; }
                if (!seen.Add(s.id)) Debug.LogError("[SkinCatalog] Duplicate skin ID: " + s.id, this);
                if (s.prefab == null) Debug.LogWarning("[SkinCatalog] " + s.id + " has no prefab yet.", this);
            }
        }
    }
}
