using SignRacers.UI;
using UnityEditor;
using UnityEngine;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// The shared CoinBox prefab (Assets/Prefabs/UI/CoinBox.prefab, built by Sign Racers > Add Coins To HUD And Results).
    /// The home screen and the Locker place an instance of it, so restyling the prefab updates every screen.
    /// </summary>
    internal static class CoinBoxPrefab
    {
        internal const string Path = "Assets/Prefabs/UI/CoinBox.prefab";

        internal static GameObject Load() => AssetDatabase.LoadAssetAtPath<GameObject>(Path);

        /// <summary>True if the prefab exists. Shows a message if not.</summary>
        internal static bool EnsureExists()
        {
            if (Load() != null) return true;
            EditorUtility.DisplayDialog("No coin box prefab",
                "Run Sign Racers > Add Coins To HUD And Results first, so this screen can use the CoinBox prefab. Nothing was changed.", "OK");
            return false;
        }

        /// <summary>Places an instance of the prefab (top left, as the prefab is set up) under the parent.</summary>
        internal static GameObject AddTo(RectTransform parent) => (GameObject)PrefabUtility.InstantiatePrefab(Load(), parent);
    }
}
