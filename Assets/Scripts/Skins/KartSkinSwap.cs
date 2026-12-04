using System.Reflection;
using Fusion;
using SignRacers.Kart;
using UnityEngine;
using SignRacers.Core;

namespace SignRacers.Skins
{
    /// <summary>
    /// Shows each kart's own skin, on every player's screen. Add it to the Kart prefab's root (next to the NetworkObject).
    /// The player who drives a kart writes the ID of their equipped skin into a value Fusion shares (SkinId). Every device then looks
    /// that ID up in the SkinCatalog and shows the matching model, so only a short ID travels over the network, and players who join
    /// mid-race get it too. Bots have no player, so they keep the default skin.
    /// The kart root keeps the sphere collider and controller, so physics never changes. Only the visible model is swapped under Model Slot.
    /// </summary>
    public class KartSkinSwap : NetworkBehaviour
    {
        [Tooltip("The list of skins. Same asset for every kart.")]
        [SerializeField] private SkinCatalog catalog;

        [Tooltip("An empty child of this kart, at local Y = -0.5. The skin is spawned here.")]
        [SerializeField] private Transform modelSlot;

        /// <summary>The ID of the skin this kart wears, shared with every player. Empty means the default skin.</summary>
        [Networked] private NetworkString<_32> SkinId { get; set; }

        private ChangeDetector changes;
        private GameObject current;
        private string currentId;

        private void Awake()
        {
            // The default skin first, so the kart always has a model before the controller's Start uses it.
            // The real skin replaces it as soon as the kart is spawned (Spawned below).
            Apply(null);
        }

        public override void Spawned()
        {
            changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            if (HasStateAuthority) SkinId = OwnSkinId();
            Apply(SkinId.ToString());
        }

        public override void Render()
        {
            if (changes == null) return;
            foreach (var change in changes.DetectChanges(this))
                if (change == nameof(SkinId)) Apply(SkinId.ToString());
        }

        /// <summary>The skin ID this device writes for the kart it controls: the player's equipped skin, or none (default) for a bot.</summary>
        private string OwnSkinId()
        {
            if (catalog == null) return "";
            var follower = GetComponent<KartPathFollower>();
            if (follower != null && follower.IsBot) return "";

            PlayerSave.EnsureDefaults(catalog);
            var equipped = catalog.Equipped;
            return equipped != null ? equipped.id : "";
        }

        /// <summary>Swaps the visible model to the skin with this ID. Falls back to the default skin if the ID is empty or unknown.</summary>
        public void Apply(string skinId)
        {
            if (catalog == null || modelSlot == null)
            {
                Debug.LogWarning("[KartSkinSwap] Catalog or Model Slot is not set on " + name, this);
                return;
            }

            SkinEntry skin = catalog.Find(skinId) ?? catalog.DefaultSkin;
            if (skin == null || skin.prefab == null)
            {
                Debug.LogWarning("[KartSkinSwap] No prefab for skin " + skinId, this);
                return;
            }

            if (current != null && currentId == skin.id) return; // already wearing it
            if (current != null) Destroy(current);

            current = Instantiate(skin.prefab, modelSlot);
            currentId = skin.id;
            current.name = skin.id;
            current.transform.localPosition = Vector3.zero;
            current.transform.localRotation = Quaternion.identity;

            // Visual only: the kart's sphere is the only thing that collides.
            foreach (var col in current.GetComponentsInChildren<Collider>(true)) Destroy(col);

            SetControllerModel(current.transform);
        }

        /// <summary>
        /// Sets the kart controller's Model field so the kart drives and draws the new skin.
        /// The field is read by reflection, because it's stored on SphereKartController.
        /// </summary>
        private void SetControllerModel(Transform model)
        {
            var controller = GetComponent<SphereKartController>();
            if (controller == null)
            {
                Debug.LogWarning("[KartSkinSwap] No SphereKartController on " + name, this);
                return;
            }

            var field = typeof(SphereKartController).GetField("model",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null)
            {
                Debug.LogWarning("[KartSkinSwap] SphereKartController has no 'model' field.", this);
                return;
            }

            field.SetValue(controller, model);
        }
    }
}
