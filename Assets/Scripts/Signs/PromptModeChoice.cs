using System;

namespace SignRacers.Signs
{
    /// <summary>How a power-up prompt is answered. Sign: the word is shown and you sign it to the camera.
    /// Tap: a video of the sign plays, you tap the matching word (no camera). Hybrid: each prompt is one or the other, at random.</summary>
    public enum PromptMode { Sign, Tap, Hybrid }

    /// <summary>
    /// The mode chosen in the menu, carried into the race scene. Static on purpose: it must survive the scene change
    /// (the same way SoloTrackChoice carries the track). Sign is the default, so nothing changes until a player picks another.
    /// In an online room the host's choice arrives later, from the RaceManager: until then <see cref="Known"/> is false.
    /// </summary>
    public static class PromptModeChoice
    {
        /// <summary>The room tag a host's room carries, so the Browse list can say which kind of game it is.</summary>
        public const string SessionKey = "mode";

        public static PromptMode Mode = PromptMode.Sign;

        /// <summary>False only while an online room has not told this device its mode yet (nothing may start the camera or ask a prompt before that).</summary>
        public static bool Known = true;

        /// <summary>Raised when an online room's mode has arrived, so whatever depends on it (the camera) can follow.</summary>
        public static event Action Applied;

        /// <summary>The room's mode has arrived (the RaceManager calls this on every device).</summary>
        public static void Apply(PromptMode mode)
        {
            Mode = mode;
            Known = true;
            Applied?.Invoke();
        }

        /// <summary>False only for Tap, where the camera never starts.</summary>
        public static bool NeedsCamera => Mode != PromptMode.Tap;

        /// <summary>The name shown to players (cards, room list).</summary>
        public static string Label(PromptMode mode) => mode == PromptMode.Tap ? "Tap to Race" : mode == PromptMode.Hybrid ? "Hybrid" : "Sign to Race";
    }
}
