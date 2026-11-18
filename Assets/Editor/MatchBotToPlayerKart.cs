#if UNITY_EDITOR
using System.Linq;
using SignRacers.Kart;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Put this file in a folder named Editor.
/// Select the bot prefab (the "Dummy..." one) in the Project window, then run
///   Sign Racers > Match Selected Bot To Player Kart
/// It copies the player kart's Sphere Collider radius, Model Height Offset and Ground Ray Length
/// onto the bot, so both collide and sit on the road the same way. The bot keeps its own look.
/// Run "Add Physics To Selected Bot Prefab" on the bot first. No backup is made.
/// </summary>
public static class MatchBotToPlayerKart
{
    private const string PlayerPath = "Assets/Prefabs/Kart.prefab";

    [MenuItem("Sign Racers/Match Selected Bot To Player Kart")]
    public static void Match()
    {
        var botPrefab = Selection.activeObject as GameObject;
        string botPath = botPrefab != null ? AssetDatabase.GetAssetPath(botPrefab) : null;
        if (string.IsNullOrEmpty(botPath) || !botPath.EndsWith(".prefab"))
        {
            EditorUtility.DisplayDialog("Select the bot prefab", "Click the bot prefab (the Dummy... one) in the Project window, then run this again.", "OK");
            return;
        }

        // Read the numbers from the player kart.
        float radius, offset, rayLength;
        GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
        try
        {
            var sphere = player.GetComponents<SphereCollider>().FirstOrDefault();
            var controller = player.GetComponent<SphereKartController>();
            if (sphere == null || controller == null)
            {
                EditorUtility.DisplayDialog("Player kart not ready", "The Kart prefab has no Sphere Collider or Sphere Kart Controller. Run Add Physics To Kart Prefab first.", "OK");
                return;
            }
            var so = new SerializedObject(controller);
            radius = sphere.radius;
            offset = so.FindProperty("modelHeightOffset").floatValue;
            rayLength = so.FindProperty("groundRayLength").floatValue;
        }
        finally { PrefabUtility.UnloadPrefabContents(player); }

        GameObject bot = PrefabUtility.LoadPrefabContents(botPath);
        try
        {
            var controller = bot.GetComponent<SphereKartController>();
            var spheres = bot.GetComponents<SphereCollider>();
            if (controller == null || spheres.Length == 0)
            {
                EditorUtility.DisplayDialog("Bot has no physics yet", "Run Sign Racers > Add Physics To Selected Bot Prefab on this bot first, then run this again.", "OK");
                return;
            }

            // Keep exactly one sphere collider.
            for (int i = 1; i < spheres.Length; i++) Object.DestroyImmediate(spheres[i]);
            spheres[0].radius = radius;

            var so = new SerializedObject(controller);
            so.FindProperty("modelHeightOffset").floatValue = offset;
            so.FindProperty("groundRayLength").floatValue = rayLength;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(bot, botPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(bot); }

        AssetDatabase.SaveAssets();
        Debug.Log("[PhysicsKart] " + botPath + " now matches the player kart: radius " + radius + ", model offset " + offset + ", ray " + rayLength + ".");
    }
}
#endif
