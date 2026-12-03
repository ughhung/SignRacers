using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SignRacers.Track
{
    /// <summary>
    /// Loads a track scene on top of the Game scene (which stays the active scene). Switching track loads the new one first and removes the old one
    /// only when the new one is ready, so the screen never shows an empty gap between two tracks. Every device does this itself.
    /// Leaving to the menu loads MainMenu normally, which removes the track scene too.
    /// </summary>
    public static class TrackLoader
    {
        /// <summary>Name of the track scene that is loaded right now (null when none).</summary>
        public static string LoadedName { get; private set; }

        /// <summary>Goes up by one every time a track finishes loading. Lets other scripts notice a new track.</summary>
        public static int Version { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { LoadedName = null; Version = 0; }

        /// <summary>Loads the track. Returns true when a TrackPath is ready to use.</summary>
        public static async Task<bool> Load(string sceneName)
        {
            if (LoadedName == sceneName && SceneManager.GetSceneByName(sceneName).isLoaded) return true;

            Scene scene = SceneManager.GetSceneByName(sceneName);
            if (!scene.isLoaded)
            {
                AsyncOperation op;
                try { op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive); }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[Track] Could not load '{sceneName}': {ex.Message}");
                    return false;
                }
                if (op == null)
                {
                    Debug.LogError($"[Track] Scene '{sceneName}' is not in the Build Profiles scene list.");
                    return false;
                }
                while (!op.isDone) await Task.Yield();
                scene = SceneManager.GetSceneByName(sceneName);
            }

            // The Game scene stays the active scene: Fusion spawns the karts and the race manager into the
            // active scene, so they must not live in a track scene that gets unloaded when the track changes.

            // Both tracks exist for a moment, so the path is taken from the new scene, not the first one found.
            TrackPath path = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                path = root.GetComponentInChildren<TrackPath>(true);
                if (path != null) break;
            }
            if (path == null)
            {
                Debug.LogError($"[Track] '{sceneName}' has no TrackPath.");
                await Unload(scene);
                return false;
            }
            path.EnsureBuilt();
            if (!path.IsValid)
            {
                await Unload(scene);
                return false;
            }

            // The new track is ready: now the old one goes.
            string previous = LoadedName;
            if (!string.IsNullOrEmpty(previous) && previous != sceneName) await Unload(SceneManager.GetSceneByName(previous));

            LoadedName = sceneName;
            Version++;
            return true;
        }

        private static async Task Unload(Scene scene)
        {
            if (!scene.isLoaded) return;
            AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
            while (unload != null && !unload.isDone) await Task.Yield();
        }
    }
}
