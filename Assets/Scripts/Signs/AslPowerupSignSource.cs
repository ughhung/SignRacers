using System.Collections.Generic;
using SignRacers.Audio;
using SignRacers.Core;
using SignRacers.Events;
using SignRacers.Kart;
using SignRacers.Race;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SignRacers.Signs
{
    public enum PromptResult { None, Correct, Wrong }
    public enum PowerupAction { None, Boost, Item }
    /// <summary>How the current prompt is answered: signed to the camera, or picked from the word buttons after watching a video.</summary>
    public enum PromptKind { Sign, Tap }

    /// <summary>
    /// The game's signing rules, driven by the real recognizer. It is a SignEventSource, so
    /// the kart listens to it exactly as it listened to the keyboard source.
    ///
    ///   1. The player taps BOOST, ITEM 1 or ITEM 2.
    ///   2. A random word from the equipped sign pool is chosen. The prompt is either
    ///        Sign: the word appears, a clean capture starts, and the player signs it. After the signing window (or a second tap on the
    ///              same button) the recognizer says which word it saw.
    ///        Tap : a video of the sign plays (the word stays hidden) and the player taps the matching word among the pool's words.
    ///              No camera is used. Running out of time counts as a wrong answer.
    ///      Which one is asked comes from the mode picked in the menu (PromptModeChoice): Sign, Tap, or Hybrid (random each time).
    ///   3. Right word -> the effect happens (boost, or that item is used).
    ///      Anything else -> penalty. A failed item attempt does NOT use up the item.
    /// Only the kart this device owns runs this, so remote karts never use the camera.
    /// </summary>
    [RequireComponent(typeof(KartPathFollower))]
    public class AslPowerupSignSource : SignEventSource
    {
        [Header("Sign pool (must exist in the recognizer's gallery)")]
        [SerializeField] private string[] equippedSigns = { "yellow", "duck", "clown" };

        [Header("Timing (seconds)")]
        [Tooltip("How long the player has to sign before the game checks automatically.")]
        [SerializeField] private float signingWindow = 3f;
        [Tooltip("How long the player has to tap an answer after the video starts (Tap prompts).")]
        [SerializeField] private float tapWindow = 6f;
        [Tooltip("Minimum wait between boost attempts, so boosting can't be spammed.")]
        [SerializeField] private float boostCooldown = 1.5f;
        [Tooltip("Short pause after any result, so a double tap can't start another attempt.")]
        [SerializeField] private float lockoutAfterResult = 0.5f;

        [Header("Magnet")]
        [Tooltip("How many words in a row you must sign correctly to use a Magnet. A wrong one loses the item.")]
        [SerializeField] private int magnetSigns = 3;

        [Header("Testing")]
        [Tooltip("Keyboard shortcuts for testing without a camera: Q = boost, W = item 1, E = item 2, Space = check now, 1-5 = answer with a pool word. Off for normal play.")]
        [SerializeField] private bool enableDebugKeys = false;

        private enum Hotkey { Boost, Item1, Item2, CheckNow, Answer1, Answer2, Answer3, Answer4, Answer5 }

        private KartPathFollower kart;
        private AslRecognizer recognizer;
        private bool setupDone;
        private bool warnedNoRecognizer;
        private bool awaitingAnswer;
        private float windowEndsAt;
        private float windowLength;
        private float nextBoostAllowedAt;
        private float lockUntil;
        private string lastWord;
        private int appliedSignsVersion;

        // ---- Read by the HUD ----
        public bool IsSigning { get; private set; }
        public string Word { get; private set; }
        /// <summary>How the current prompt is answered. Only meaningful while IsSigning.</summary>
        public PromptKind Kind { get; private set; }
        /// <summary>Goes up every time a new word is asked (also for each step of a Magnet), so the HUD knows to restart its video.</summary>
        public int PromptCount { get; private set; }
        /// <summary>The answer that ended the last prompt (the tapped or recognized word), or null if time ran out. Cleared when the next prompt starts.</summary>
        public string PickedAnswer { get; private set; }
        /// <summary>The word of the last prompt, kept after it ends so the HUD can show what the right answer was.</summary>
        public string LastWord => lastWord;
        public PowerupAction PendingAction { get; private set; }
        public int PendingSlot { get; private set; }
        /// <summary>Correct signs so far, and how many this item needs in a row (1 for everything except the Magnet).</summary>
        public int StreakDone { get; private set; }
        public int StreakNeeded { get; private set; } = 1;
        public PromptResult LastResult { get; private set; }
        public float LastResultTime { get; private set; } = -100f;
        /// <summary>Correct signs this race (every boost, item and Magnet step). RaceCoinAward turns it into coins at the finish.</summary>
        public int CorrectSigns { get; private set; }
        public void ResetCorrectSigns() => CorrectSigns = 0;

        public bool CameraReady => recognizer != null && recognizer.IsReady;
        public bool DebugKeys => enableDebugKeys;
        public IReadOnlyList<string> EquippedSigns => equippedSigns;
        public float TimeLeft01 => IsSigning ? Mathf.Clamp01((windowEndsAt - Time.time) / windowLength) : 0f;
        public float BoostCooldownLeft => Mathf.Max(0f, nextBoostAllowedAt - Time.time);

        private bool IsActiveKart =>
            kart.Object != null && kart.Object.IsValid && kart.HasStateAuthority && !kart.IsBot;

        private bool Ready => IsActiveKart && !IsSigning && Time.time >= lockUntil
                            && RaceManager.AllowsDriving && !kart.IsFinished;
        public bool CanStartBoost => Ready && Time.time >= nextBoostAllowedAt;
        public bool CanStartItem(int slot) => Ready && slot >= 0 && slot < kart.ItemCount;

        private void Awake() => kart = GetComponent<KartPathFollower>();

        // ---- Actions (called by the HUD buttons and the debug keys) ----

        public void StartBoost()
        {
            if (CanStartBoost) BeginAttempt(PowerupAction.Boost, 0);
        }

        public void StartItem(int slot)
        {
            if (CanStartItem(slot)) BeginAttempt(PowerupAction.Item, slot);
        }

        /// <summary>Check right now instead of waiting for the signing window to end (Sign prompts only).</summary>
        public void CheckNow()
        {
            if (IsSigning && Kind == PromptKind.Sign && !awaitingAnswer) RecognizeNow();
        }

        /// <summary>The player tapped answer button #index (a Tap prompt). The words are EquippedSigns, in order.</summary>
        public void Answer(int index)
        {
            if (!IsSigning || Kind != PromptKind.Tap || index < 0 || index >= equippedSigns.Length) return;
            Finish(equippedSigns[index]);
        }

        private void BeginAttempt(PowerupAction action, int slot)
        {
            IsSigning = true;
            PendingAction = action;
            PendingSlot = slot;
            StreakDone = 0;
            StreakNeeded = action == PowerupAction.Item && kart.GetItem(slot) == ItemType.Magnet ? Mathf.Max(1, magnetSigns) : 1;
            Kind = ChooseKind();   // decided once per attempt: all the steps of one Magnet are the same kind (Hybrid re-rolls on the next Magnet)
            NextPrompt();
        }

        /// <summary>Chooses the next word and starts its timer (and a clean camera capture for Sign prompts). The kind was set by BeginAttempt.</summary>
        private void NextPrompt()
        {
            Word = Pick();
            windowLength = Kind == PromptKind.Tap ? tapWindow : signingWindow;
            windowEndsAt = Time.time + windowLength;
            PickedAnswer = null;
            PromptCount++;
            if (Kind == PromptKind.Sign && CameraReady) recognizer.BeginCapture();
        }

        private PromptKind ChooseKind()
        {
            var mode = PromptModeChoice.Mode;
            // Hybrid: random, but with no camera there is nothing to sign to.
            if (mode == PromptMode.Hybrid) mode = CameraReady && UnityEngine.Random.value < 0.5f ? PromptMode.Sign : PromptMode.Tap;
            return mode == PromptMode.Tap ? PromptKind.Tap : PromptKind.Sign;
        }

        // ---- Per-frame ----

        private void Update()
        {
            if (!IsActiveKart) return;
            if (!setupDone) Setup();

            // Tell the race this player's camera is up. With no recognizer in the scene
            // (debug keys only) there is nothing to wait for.
            var raceManager = RaceManager.Instance;
            bool trackReady = raceManager == null || raceManager.TrackReady;
            kart.SetSignReady(trackReady && (recognizer == null || recognizer.IsReady));

            // A room finished voting: switch to the winning words.
            if (appliedSignsVersion != GameSession.SignsVersion && GameSession.HasSelection)
            {
                equippedSigns = GameSession.SelectedSigns;
                appliedSignsVersion = GameSession.SignsVersion;
                if (recognizer != null) recognizer.SetVocabulary(equippedSigns);
            }

            if (enableDebugKeys)
            {
                if (!IsSigning)
                {
                    if (Pressed(Hotkey.Boost)) StartBoost();
                    if (Pressed(Hotkey.Item1)) StartItem(0);
                    if (Pressed(Hotkey.Item2)) StartItem(1);
                }
                else
                {
                    if (Pressed(Hotkey.CheckNow)) CheckNow();
                    for (int i = 0; i < equippedSigns.Length && i < 5 && IsSigning; i++)
                    {
                        if (Pressed(Hotkey.Answer1 + i)) Finish(equippedSigns[i]);
                    }
                }
            }

            if (IsSigning && !awaitingAnswer && Time.time >= windowEndsAt)
            {
                if (Kind == PromptKind.Tap) Finish(null); // out of time
                else RecognizeNow();
            }
        }

        private void Setup()
        {
            setupDone = true;
            if (GameSession.HasSelection) equippedSigns = GameSession.SelectedSigns;
            appliedSignsVersion = GameSession.SignsVersion;

            recognizer = FindFirstObjectByType<AslRecognizer>();
            if (recognizer != null) recognizer.SetVocabulary(equippedSigns);
            else if (!warnedNoRecognizer && PromptModeChoice.Mode != PromptMode.Tap)
            {
                warnedNoRecognizer = true;
                Debug.LogWarning("[Powerups] No AslRecognizer in the scene. Only the debug keys will work.");
            }
        }

        private void RecognizeNow()
        {
            if (!CameraReady)
            {
                // Not the player's fault, so cancel the attempt without a penalty.
                Debug.LogWarning("[Powerups] The camera isn't ready, attempt cancelled.");
                IsSigning = false;
                Word = null;
                return;
            }

            // The toolkit answers a few frames later. Wait for it, and don't ask twice.
            if (awaitingAnswer) return;
            awaitingAnswer = true;
            recognizer.Recognize(result =>
            {
                awaitingAnswer = false;
                if (this == null || !IsSigning) return; // destroyed, or already finished another way
                Finish(result.HasLabel ? result.Label : null);
            });
        }

        private void Finish(string answer)
        {
            PickedAnswer = answer;
            bool correct = answer != null &&
                           string.Equals(answer, Word, System.StringComparison.OrdinalIgnoreCase);
            PowerupAction action = PendingAction;
            int slot = PendingSlot;
            if (correct) CorrectSigns++; // before the Magnet branch below, so each Magnet step counts too
            AudioManager.Sfx(correct ? AudioManager.Bank.correct : AudioManager.Bank.wrong);

            if (correct && action == PowerupAction.Item && StreakDone + 1 < StreakNeeded)
            {
                // The Magnet needs several correct signs in a row: next word, fresh timer, the attempt carries on.
                StreakDone++;
                lastWord = Word;
                NextPrompt();
                return;
            }

            IsSigning = false;
            StreakNeeded = 1;
            lastWord = Word;
            Word = null;
            lockUntil = Time.time + lockoutAfterResult;
            if (action == PowerupAction.Boost) nextBoostAllowedAt = Time.time + boostCooldown;

            LastResult = correct ? PromptResult.Correct : PromptResult.Wrong;
            LastResultTime = Time.time;

            if (!correct)
            {
                // A wrong sign on an item attempt costs the item as well as the usual penalty.
                if (action != PowerupAction.Boost) kart.DiscardItem(slot);
                RaisePenalty();
                return;
            }

            if (action == PowerupAction.Boost)
            {
                AudioManager.Sfx(AudioManager.Bank.boost);
                RaiseBoost();
            }
            else
            {
                AudioManager.ItemUsed(kart.GetItem(slot)); // before the kart removes it from its slot
                RaiseItemUse(slot);
            }
        }

        /// <summary>A random word from the pool, avoiding the previous one when possible.</summary>
        private string Pick()
        {
            var candidates = new List<string>();
            foreach (var s in equippedSigns) if (s != lastWord) candidates.Add(s);
            if (candidates.Count == 0) candidates.AddRange(equippedSigns);
            return candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

#if ENABLE_INPUT_SYSTEM
        private static bool Pressed(Hotkey key)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (key)
            {
                case Hotkey.Boost: return kb.qKey.wasPressedThisFrame;
                case Hotkey.Item1: return kb.wKey.wasPressedThisFrame;
                case Hotkey.Item2: return kb.eKey.wasPressedThisFrame;
                case Hotkey.CheckNow: return kb.spaceKey.wasPressedThisFrame;
                case Hotkey.Answer1: return kb.digit1Key.wasPressedThisFrame;
                case Hotkey.Answer2: return kb.digit2Key.wasPressedThisFrame;
                case Hotkey.Answer3: return kb.digit3Key.wasPressedThisFrame;
                case Hotkey.Answer4: return kb.digit4Key.wasPressedThisFrame;
                case Hotkey.Answer5: return kb.digit5Key.wasPressedThisFrame;
                default: return false;
            }
        }
#else
        private static bool Pressed(Hotkey key)
        {
            switch (key)
            {
                case Hotkey.Boost: return Input.GetKeyDown(KeyCode.Q);
                case Hotkey.Item1: return Input.GetKeyDown(KeyCode.W);
                case Hotkey.Item2: return Input.GetKeyDown(KeyCode.E);
                case Hotkey.CheckNow: return Input.GetKeyDown(KeyCode.Space);
                case Hotkey.Answer1: return Input.GetKeyDown(KeyCode.Alpha1);
                case Hotkey.Answer2: return Input.GetKeyDown(KeyCode.Alpha2);
                case Hotkey.Answer3: return Input.GetKeyDown(KeyCode.Alpha3);
                case Hotkey.Answer4: return Input.GetKeyDown(KeyCode.Alpha4);
                case Hotkey.Answer5: return Input.GetKeyDown(KeyCode.Alpha5);
                default: return false;
            }
        }
#endif
    }
}
