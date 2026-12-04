using System;
using System.Collections.Generic;
using UnityEngine;
using SignRacers.Skins;

namespace SignRacers.Core
{
    /// <summary>
    /// Everything the player keeps between sessions: coins, owned skins, and the equipped skin.
    /// Stored on this device with PlayerPrefs. All reads and writes go through this class, so moving
    /// to a cloud or account save later only means changing this file.
    /// </summary>
    public static class PlayerSave
    {
        private const string CoinsKey = "save.coins";
        private const string EquippedKey = "save.equipped";
        private const string OwnedKey = "save.owned";
        private const char Separator = '|';

        /// <summary>Raised whenever the coin total changes (earned, spent, or reset), so screens can update without checking every frame.</summary>
        public static event Action CoinsChanged;

        public static int Coins
        {
            get => PlayerPrefs.GetInt(CoinsKey, 0);
            private set
            {
                PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
                CoinsChanged?.Invoke();
            }
        }

        public static string EquippedSkinId
        {
            get => PlayerPrefs.GetString(EquippedKey, "");
            set
            {
                PlayerPrefs.SetString(EquippedKey, value ?? "");
                PlayerPrefs.Save();
            }
        }

        /// <summary>Call once at launch. Grants the starting skins and equips the default if nothing is equipped yet.</summary>
        public static void EnsureDefaults(SkinCatalog catalog)
        {
            if (catalog == null) return;

            foreach (var skin in catalog.Skins)
            {
                if (skin.startsOwned) Grant(skin.id);
            }

            if (string.IsNullOrEmpty(EquippedSkinId) || !IsOwned(EquippedSkinId))
            {
                var fallback = catalog.DefaultSkin;
                if (fallback != null) EquippedSkinId = fallback.id;
            }
        }

        public static bool IsOwned(string skinId)
        {
            if (string.IsNullOrEmpty(skinId)) return false;
            return OwnedIds().Contains(skinId);
        }

        /// <summary>Adds coins, for example one per correct sign at the end of a race.</summary>
        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Coins = Coins + amount;
        }

        /// <summary>
        /// Buys a skin if the player has enough coins. Returns true if the skin is owned afterwards.
        /// Owning a skin already returns true without spending anything.
        /// </summary>
        public static bool TryBuy(SkinEntry skin)
        {
            if (skin == null) return false;
            if (IsOwned(skin.id)) return true;
            if (Coins < skin.price) return false;

            Coins = Coins - skin.price;
            Grant(skin.id);
            return true;
        }

        /// <summary>Marks a skin as owned, without spending coins.</summary>
        public static void Grant(string skinId)
        {
            if (string.IsNullOrEmpty(skinId) || skinId.Contains(Separator.ToString())) return;

            var owned = OwnedIds();
            if (owned.Contains(skinId)) return;

            owned.Add(skinId);
            PlayerPrefs.SetString(OwnedKey, string.Join(Separator.ToString(), owned));
            PlayerPrefs.Save();
        }

        /// <summary>Clears all saved data. Use it only while testing, from the Editor or a debug button.</summary>
        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(CoinsKey);
            PlayerPrefs.DeleteKey(EquippedKey);
            PlayerPrefs.DeleteKey(OwnedKey);
            PlayerPrefs.Save();
            CoinsChanged?.Invoke();
        }

        private static List<string> OwnedIds()
        {
            string raw = PlayerPrefs.GetString(OwnedKey, "");
            var list = new List<string>();
            if (string.IsNullOrEmpty(raw)) return list;

            foreach (var part in raw.Split(Separator))
            {
                if (!string.IsNullOrEmpty(part)) list.Add(part);
            }
            return list;
        }
    }
}
