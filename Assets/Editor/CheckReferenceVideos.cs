#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using SignRacers.Core;
using SignRacers.Signs;
using UnityEditor;
using UnityEngine;

namespace SignRacers.EditorTools
{
    /// <summary>
    /// Sign Racers > Debug > Check Reference Videos. Press Play first, in a scene that has the SignToolkit prefab (MainMenu or Game).
    /// Tries to start the demo clip for every word in signs.txt, a few per frame, and prints the words that could not be played.
    /// Read-only: it changes nothing in your project. Put this file in a folder named Editor.
    /// Limit: it catches clips the toolkit refuses right away (missing clip, missing package). A clip that fails later while loading is not seen.
    /// </summary>
    public static class CheckReferenceVideos
    {
        private const int WordsPerFrame = 4;

        private static List<string> words;
        private static readonly List<string> missing = new List<string>();
        private static int next;

        [MenuItem("Sign Racers/Debug/Check Reference Videos")]
        public static void Run()
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Press Play first", "Press Play in a scene that has the SignToolkit prefab (MainMenu or Game), then run this again.", "OK");
                return;
            }
            var toolkit = SignToolkit.Instance;
            if (toolkit == null || toolkit.Video == null)
            {
                EditorUtility.DisplayDialog("No video player", "This scene has no SignToolkit with a reference video. Try the MainMenu scene.", "OK");
                return;
            }

            words = SignLibrary.Load();
            missing.Clear();
            next = 0;
            EditorApplication.update -= Step;
            EditorApplication.update += Step;
        }

        private static void Step()
        {
            var toolkit = SignToolkit.Instance;
            if (!Application.isPlaying || toolkit == null || toolkit.Video == null) { Finish("Stopped early: Play mode ended."); return; }

            for (int n = 0; n < WordsPerFrame && next < words.Count; n++, next++)
            {
                if (!toolkit.Video.Play(words[next])) missing.Add(words[next]);
                toolkit.Video.Stop();
            }
            EditorUtility.DisplayProgressBar("Checking reference videos", next + " / " + words.Count, (float)next / words.Count);
            if (next >= words.Count) Finish("Done.");
        }

        private static void Finish(string note)
        {
            EditorApplication.update -= Step;
            EditorUtility.ClearProgressBar();

            var text = new StringBuilder();
            text.Append("[RefVideos] ").Append(note).Append(" Checked ").Append(next).Append(" of ").Append(words != null ? words.Count : 0)
                .Append(" words. Without a clip: ").Append(missing.Count);
            if (missing.Count > 0) text.Append("\n").Append(string.Join(", ", missing));
            Debug.Log(text.ToString());
        }
    }
}
#endif
