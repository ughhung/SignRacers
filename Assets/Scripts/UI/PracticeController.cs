using System.Collections.Generic;
using SignRacers.Core;
using SignRacers.Signs;
using UnityEngine;
using UnityEngine.UI;

namespace SignRacers.UI
{
    /// <summary>
    /// Runs LEARN (reference video) and REVIEW (camera check) for any PracticeCard, on any screen.
    /// Bind(card, word) once, then the card's buttons just work. One card is active at a time.
    /// Gets the recognizer and video from SignToolkit.Instance (every scene that uses practice needs the SignToolkit prefab).
    /// Used by the Settings menu and by VotingView (the review minute).
    /// </summary>
    public class PracticeController : MonoBehaviour
    {
        private const float ReviewSeconds = 3f, ResultSeconds = 1.5f, StartTimeout = 8f;

        private enum Mode { Idle, Learning, Starting, Reviewing, Checking, Result }

        private readonly Dictionary<PracticeCard, string> words = new Dictionary<PracticeCard, string>();
        private SignToolkit toolkit;
        private AslRecognizer recognizer;
        private ReferenceVideo video;
        private Transform videoHome;

        /// <summary>The signs the camera check may recognise. Leave null to keep whatever the scene set (a race's powerups own it).</summary>
        public string[] Vocabulary { get; set; }

        /// <summary>True while a camera review is starting, running or being checked (screens use it to lock swiping).</summary>
        public bool IsBusy => mode == Mode.Starting || mode == Mode.Reviewing || mode == Mode.Checking;

        private PracticeCard card;
        private Mode mode;
        private int token, lastSeconds;
        private float endsAt;
        private Texture shownTexture;

        public void Bind(PracticeCard c, string word)
        {
            bool first = !words.TryGetValue(c, out string old);
            if (!first && old == word) return; // callers may Bind every frame
            words[c] = word;
            c.SetWord(SignLibrary.Display(word));
            if (card != c) c.ShowIdle();
            if (!first) return;
            if (c.LearnButton != null) c.LearnButton.onClick.AddListener(() => Learn(c));
            if (c.ReviewButton != null) c.ReviewButton.onClick.AddListener(() => Review(c));
        }

        /// <summary>Stop any clip or review, switch the camera off, put the card back to normal.</summary>
        public void Stop()
        {
            token++; // an answer still on its way is ignored
            mode = Mode.Idle;
            if (video != null)
            {
                if (video.gameObject.activeSelf) { video.Stop(); video.gameObject.SetActive(false); }
                // Hand the shared video player back, so it never gets stuck inside this menu.
                if (videoHome != null && video.transform.parent != videoHome) video.transform.SetParent(videoHome, false);
            }
            if (toolkit != null) toolkit.CameraOn = false;
            if (card != null) card.ShowIdle();
            card = null;
        }

        private void OnDisable() => Stop();

        private void Resolve()
        {
            if (toolkit != null) return;
            toolkit = SignToolkit.Instance;
            if (toolkit == null) { Debug.LogError("PracticeController: no SignToolkit in this scene. Drag Assets/Prefabs/SignToolkit into it."); return; }
            recognizer = toolkit.Recognizer;
            video = toolkit.Video;
            videoHome = null;
        }

        // ---------------- LEARN ----------------

        private void Learn(PracticeCard c)
        {
            if (IsBusy) return;
            Resolve();
            Stop();
            card = c;
            if (video == null) { c.SetStatus("No demo video here."); return; }

            var rect = (RectTransform)video.transform;
            if (videoHome == null) videoHome = rect.parent;
            rect.SetParent(c.MediaSlot, false);
            rect.SetAsFirstSibling();
            SignToolkit.FitVideoInto(rect, c.MediaSlot);
            video.gameObject.SetActive(true);

            c.ShowVideoMode();
            c.SetStatus(video.Play(words[c]) ? "" : video.LastProblem);
            mode = Mode.Learning;
        }

        // ---------------- REVIEW ----------------

        private void Review(PracticeCard c)
        {
            if (IsBusy) return;
            Resolve();
            if (recognizer == null) { c.SetStatus("Camera practice isn't available here."); return; }

            Stop();
            card = c;
            mode = Mode.Starting;
            endsAt = Time.time + StartTimeout;
            c.SetButtons(false);
            c.SetStatus("Starting the camera...");
            if (toolkit != null) toolkit.CameraOn = true; // the menu's camera is off until now
        }

        private void BeginReview()
        {
            if (Vocabulary != null) recognizer.SetVocabulary(Vocabulary);
            recognizer.BeginCapture();
            lastSeconds = -1;
            endsAt = Time.time + ReviewSeconds;
            mode = Mode.Reviewing;
            shownTexture = recognizer.View.texture;
            card.ShowCamera(shownTexture, recognizer.View.uvRect);
        }

        private void Update()
        {
            if (card == null) return;
            switch (mode)
            {
                case Mode.Starting:
                    if (recognizer != null && recognizer.IsReady) BeginReview();
                    else if (Time.time >= endsAt) { card.SetStatus("The camera isn't ready. Check camera access."); Stop(); }
                    break;

                case Mode.Reviewing:
                    var view = recognizer.View;
                    if (view.texture != shownTexture) { shownTexture = view.texture; card.ShowCamera(shownTexture, view.uvRect); }
                    card.FitCamera(view.texture); // the camera size can settle a few frames after it starts
                    int left = Mathf.CeilToInt(Mathf.Max(0f, endsAt - Time.time));
                    if (left != lastSeconds)
                    {
                        lastSeconds = left;
                        card.SetStatus($"Sign {SignLibrary.Display(words[card])} now...  {left}");
                    }
                    if (Time.time >= endsAt) FinishReview();
                    break;

                case Mode.Result:
                    if (Time.time >= endsAt) Stop();
                    break;
            }
        }

        private void FinishReview()
        {
            if (!recognizer.IsReady) { Stop(); return; }

            mode = Mode.Checking;
            card.SetStatus("Checking...");
            string word = words[card];
            var shown = card;
            int mine = ++token;
            recognizer.Recognize(result =>
            {
                if (this == null || mine != token || mode != Mode.Checking) return; // closed or switched meanwhile
                bool correct = result.HasLabel && string.Equals(result.Label, word, System.StringComparison.OrdinalIgnoreCase);
                shown.ShowResult(correct, correct
                    ? $"You got {SignLibrary.Display(word)}!"
                    : $"Saw: {(result.HasLabel ? SignLibrary.Display(result.Label) : "nothing")}. Try again.");
                shown.SetButtons(true);
                mode = Mode.Result;
                endsAt = Time.time + ResultSeconds;
            });
        }
    }
}
