using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Minigames
{
    /// <summary>
    /// Owns the state of a fishing-rhythm session. It allocates a pot of the player's dirty money, plays a
    /// fixed sequence of Fast/Normal/Slow notes (optionally repeated for several cycles), and scores how close
    /// the player's button press lands to each note's target moment. When the sequence ends it converts a
    /// proportion of the pot equal to the final accuracy via <see cref="GameManager.WashMoney"/> and raises
    /// <see cref="SessionFinished"/> once the summary is dismissed so the launcher can hide the panel.
    ///
    /// Input is read straight from the new Input System (<see cref="Keyboard"/> / <see cref="Mouse"/>), never
    /// from the shared input asset, so project bindings are left untouched. All timing uses unscaled time, like
    /// the other minigames, so it keeps working if the game is paused.
    /// </summary>
    public class FishingRhythmMinigameController : MonoBehaviour
    {
        [Header("Scene References")]
        [Tooltip("Container holding the live play UI. Shown during play, hidden on the summary.")]
        [SerializeField] private GameObject playArea;

        [Tooltip("Panel shown when the session ends.")]
        [SerializeField] private GameObject summaryPanel;

        [Tooltip("Text that receives the end-of-session summary.")]
        [SerializeField] private TextMeshProUGUI summaryText;

        [Tooltip("Optional radial/filled Image that fills toward the hit moment as a note approaches (0..1).")]
        [SerializeField] private Image noteRing;

        [Tooltip("Optional big prompt label, e.g. \"PRESS!\". Shows the hit cue and the recent grade.")]
        [SerializeField] private TextMeshProUGUI promptText;

        [Tooltip("Optional line showing progress through the sequence, e.g. \"Note 3 / 16\".")]
        [SerializeField] private TextMeshProUGUI progressText;

        [Tooltip("Optional status line describing what to do and the running accuracy.")]
        [SerializeField] private TextMeshProUGUI statusText;

        [Tooltip("Optional fish image shown on the summary (cosmetic).")]
        [SerializeField] private Image fishImage;

        [Tooltip("Optional fish name label shown on the summary (cosmetic).")]
        [SerializeField] private TextMeshProUGUI fishLabel;

        [Tooltip("Optional button on the summary panel that closes the minigame immediately.")]
        [SerializeField] private Button closeButton;

        [Tooltip("Optional button shown during play that abandons the session early and returns to the shop.")]
        [SerializeField] private Button quitButton;

        [Header("Sequence (designer friendly)")]
        [Tooltip("One or more note sequences in F/N/S notation, e.g. \"N, F, S, F, N, F, S, F\". Letters are " +
                 "case-insensitive; commas and spaces are ignored. One is chosen per session.")]
        [TextArea]
        [SerializeField]
        private string[] noteSequences =
        {
            "N, N, N, N, N, N, N, N",
            "S, S, N, N, F, F, F, S",
            "N, N, S, S, F, S, S, N",
            "N, F, S, F, N, F, S, F",
            "F, F, F, F, F, N, N, S",
            "F, F, S, S, N, N, N, F"
        };

        [Tooltip("If true a random sequence is picked from the list each session; if false the first is always used.")]
        [SerializeField] private bool randomizeSequence = true;

        [Tooltip("How many times the chosen sequence repeats in one session. Design references 1-2 cycles of 8 notes.")]
        [SerializeField] private int cycles = 1;

        [Header("Timing (unscaled seconds)")]
        [Tooltip("How long a note is visible/approaching before its target moment. The ring fills over this time.")]
        [SerializeField] private float approachTime = 0.9f;

        [Tooltip("Gap after a Fast note before the next note appears. Quarter-note feel.")]
        [SerializeField] private float fastGap = 0.25f;

        [Tooltip("Gap after a Normal note before the next note appears. Half-note feel.")]
        [SerializeField] private float normalGap = 0.5f;

        [Tooltip("Gap after a Slow note before the next note appears. Full-note feel.")]
        [SerializeField] private float slowGap = 1f;

        [Tooltip("Countdown shown before the first note, so the player can get ready.")]
        [SerializeField] private float startDelay = 1.2f;

        [Header("Hit Windows (unscaled seconds, distance from the target moment)")]
        [Tooltip("Outer tolerance. A press further than this from the target is a Miss. This is the Okay window.")]
        [SerializeField] private float hitWindow = 0.22f;

        [Tooltip("A press within this distance of the target scores Good.")]
        [SerializeField] private float goodThreshold = 0.13f;

        [Tooltip("A press within this distance of the target scores Perfect.")]
        [SerializeField] private float perfectThreshold = 0.06f;

        [Header("Scoring")]
        [Tooltip("Score awarded for a Perfect hit. Also the per-note maximum used to compute accuracy.")]
        [SerializeField] private float perfectScore = 1f;

        [Tooltip("Score awarded for a Good hit.")]
        [SerializeField] private float goodScore = 0.7f;

        [Tooltip("Score awarded for an Okay hit.")]
        [SerializeField] private float okayScore = 0.4f;

        [Header("Input")]
        [Tooltip("Accept the Space key as a hit.")]
        [SerializeField] private bool acceptSpace = true;

        [Tooltip("Accept a left mouse click as a hit. Clicks over UI buttons (e.g. Leave) are ignored so they " +
                 "do not double as note hits - keep play-area images' Raycast Target off for this to work cleanly.")]
        [SerializeField] private bool acceptMouseClick = true;

        [Header("Money & Suspicion")]
        [Tooltip("Most dirty money a single session can process. Final accuracy scales how much of this is washed. " +
                 "0 means the whole dirty pile is eligible. Money beyond the cap stays dirty for the next visit.")]
        [SerializeField] private int maxMoneyPerSession = 500;

        [Tooltip("If true, each missed note adds suspicion, consistent with the other minigames botching a bill.")]
        [SerializeField] private bool addSuspicionForMisses = true;

        [Tooltip("Suspicion added per missed note when the above is enabled.")]
        [SerializeField] private int suspicionPerMiss = 2;

        [Header("Fish (cosmetic data hooks)")]
        [Tooltip("Optional fish definitions. The earned rarity selects a matching variant to show on the summary.")]
        [SerializeField] private FishVariant[] fishVariants;

        [Tooltip("Accuracy at or above this earns a Legendary fish.")]
        [Range(0f, 1f)] [SerializeField] private float legendaryAccuracy = 0.95f;

        [Tooltip("Accuracy at or above this earns a Rare fish.")]
        [Range(0f, 1f)] [SerializeField] private float rareAccuracy = 0.8f;

        [Tooltip("Accuracy at or above this earns an Uncommon fish; below it is Common.")]
        [Range(0f, 1f)] [SerializeField] private float uncommonAccuracy = 0.55f;

        [Header("Flow")]
        [Tooltip("Auto-close delay for the summary. 0 disables auto-close (use the close button).")]
        [SerializeField] private float autoCloseDelay = 5f;

        [Header("Feedback Colours")]
        [SerializeField] private Color approachColor = new Color(0.6f, 0.8f, 1f, 0.85f);
        [SerializeField] private Color readyColor = new Color(1f, 0.95f, 0.4f, 1f);
        [SerializeField] private Color perfectColor = new Color(0.3f, 1f, 0.4f, 1f);
        [SerializeField] private Color goodColor = new Color(0.5f, 0.9f, 0.5f, 1f);
        [SerializeField] private Color okayColor = new Color(0.9f, 0.85f, 0.4f, 1f);
        [SerializeField] private Color missColor = new Color(1f, 0.4f, 0.4f, 1f);

        private static readonly char[] SequenceSeparators = { ',', ' ', '\t', '\n', '\r' };

        private readonly List<NoteSpeed> _notes = new List<NoteSpeed>();

        private int _noteIndex;
        private int _notesHit;
        private int _notesMissed;
        private float _totalScore;
        private float _maxScore;
        private int _moneyPot;
        private int _moneyLaundered;
        private int _suspicionAdded;

        private float _noteStartTime;
        private float _noteTargetTime;
        private bool _noteAcceptingInput;

        private bool _sessionActive;
        private bool _sessionFinishedRaised;

        private FishingRhythmResult _lastResult;
        private Coroutine _sequenceRoutine;
        private Coroutine _autoCloseRoutine;

        /// <summary>Raised once the session is fully over and the summary dismissed. Carries the totals.</summary>
        public event Action<FishingRhythmResult> SessionFinished;

        /// <summary>Wires the optional buttons and hides the summary panel.</summary>
        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseSession);
            if (quitButton != null)
                quitButton.onClick.AddListener(CancelSession);
            if (summaryPanel != null)
                summaryPanel.SetActive(false);
        }

        /// <summary>Reads input each frame and resolves the active note on a press or when its window passes.</summary>
        private void Update()
        {
            if (!_sessionActive || !_noteAcceptingInput)
                return;

            float now = Time.unscaledTime;
            UpdateRingVisual(now);

            if (HitPressedThisFrame())
            {
                GradeNote(Mathf.Abs(now - _noteTargetTime), now < _noteTargetTime);
                return;
            }

            // No press and the late edge has passed: a clean miss.
            if (now > _noteTargetTime + hitWindow)
                GradeMiss("Miss!");
        }

        /// <summary>
        /// Starts a new session for the given amount of dirty money. Allocates the pot, builds the note
        /// sequence and plays it. Aborts gracefully (still raising <see cref="SessionFinished"/>) when there is
        /// nothing to launder, so the launcher always hides the panel and unfreezes the player.
        /// </summary>
        public void BeginSession(int dirtyMoneyAvailable)
        {
            StopPendingRoutines();
            _sessionFinishedRaised = false;

            _notesHit = 0;
            _notesMissed = 0;
            _totalScore = 0f;
            _moneyLaundered = 0;
            _suspicionAdded = 0;
            _noteIndex = 0;
            _noteAcceptingInput = false;

            _moneyPot = maxMoneyPerSession > 0
                ? Mathf.Min(Mathf.Max(0, dirtyMoneyAvailable), maxMoneyPerSession)
                : Mathf.Max(0, dirtyMoneyAvailable);

            BuildNotes();

            if (summaryPanel != null)
                summaryPanel.SetActive(false);
            if (playArea != null)
                playArea.SetActive(true);

            // Nothing to play or nothing to launder: finish immediately with an empty result.
            if (_notes.Count == 0 || _moneyPot <= 0)
            {
                _sessionActive = false;
                FinishSession();
                return;
            }

            _sessionActive = true;
            _sequenceRoutine = StartCoroutine(RunSequence());
        }

        /// <summary>Plays the start countdown, then each note in turn with its trailing gap.</summary>
        private IEnumerator RunSequence()
        {
            if (startDelay > 0f)
            {
                UpdateProgress();
                SetPrompt("Get ready...", approachColor);
                UpdateStatus("Press Space (or click) right as the ring fills. Reel in the rhythm!");
                yield return new WaitForSecondsRealtime(startDelay);
            }

            for (_noteIndex = 0; _noteIndex < _notes.Count; _noteIndex++)
            {
                NoteSpeed speed = _notes[_noteIndex];
                StartNote();

                // Wait for Update to resolve the note (a press or the window passing) before the gap.
                while (_noteAcceptingInput)
                    yield return null;

                yield return new WaitForSecondsRealtime(GapFor(speed));
            }

            FinishSession();
        }

        /// <summary>Arms a fresh note: records its target moment and opens the input window.</summary>
        private void StartNote()
        {
            _noteStartTime = Time.unscaledTime;
            _noteTargetTime = _noteStartTime + Mathf.Max(0.01f, approachTime);
            _noteAcceptingInput = true;

            UpdateProgress();
            SetPrompt("PRESS!", approachColor);
            UpdateStatus(BuildRunningStatus());

            if (noteRing != null)
            {
                noteRing.color = approachColor;
                noteRing.fillAmount = 0f;
            }
        }

        /// <summary>Grades a press by how far it landed from the note's target moment.</summary>
        private void GradeNote(float offset, bool early)
        {
            if (offset <= perfectThreshold)
                ResolveHit("Perfect!", perfectScore, perfectColor);
            else if (offset <= goodThreshold)
                ResolveHit("Good!", goodScore, goodColor);
            else if (offset <= hitWindow)
                ResolveHit("Okay", okayScore, okayColor);
            else
                GradeMiss(early ? "Too early!" : "Too late!");
        }

        /// <summary>Records a landed note, adds its score and shows the grade.</summary>
        private void ResolveHit(string label, float score, Color color)
        {
            _noteAcceptingInput = false;
            _totalScore += score;
            _notesHit++;

            SetPrompt(label, color);
            if (noteRing != null)
            {
                noteRing.color = color;
                noteRing.fillAmount = 1f;
            }

            UpdateStatus(BuildRunningStatus());
        }

        /// <summary>Records a missed note, optionally adds suspicion and shows the miss.</summary>
        private void GradeMiss(string reason)
        {
            _noteAcceptingInput = false;
            _notesMissed++;

            if (addSuspicionForMisses && suspicionPerMiss > 0)
            {
                GameManager game = GameManager.Instance;
                if (game != null)
                    game.AddSuspicion(suspicionPerMiss);
                _suspicionAdded += suspicionPerMiss;
            }

            SetPrompt(reason, missColor);
            if (noteRing != null)
            {
                noteRing.color = missColor;
                noteRing.fillAmount = 1f;
            }

            UpdateStatus(BuildRunningStatus());
        }

        /// <summary>
        /// Ends the session, converts the accuracy-scaled share of the pot via <see cref="GameManager.WashMoney"/>,
        /// resolves the cosmetic fish and shows the summary (with optional auto-close).
        /// </summary>
        private void FinishSession()
        {
            _sessionActive = false;
            _noteAcceptingInput = false;
            StopSequenceRoutine();

            float accuracy = _maxScore > 0f ? Mathf.Clamp01(_totalScore / _maxScore) : 0f;

            // Convert a proportion of the allocated pot equal to the accuracy. WashMoney already clamps to the
            // dirty money actually available, so we read the delta back to report the true amount laundered.
            int washTarget = Mathf.RoundToInt(_moneyPot * accuracy);
            GameManager game = GameManager.Instance;
            if (game != null && washTarget > 0)
            {
                int before = game.dirtyMoney;
                game.WashMoney(washTarget);
                _moneyLaundered = before - game.dirtyMoney;
            }
            else
            {
                _moneyLaundered = 0;
            }

            FishRarity rarity = RarityFor(accuracy);
            string fishName = ResolveFishVisual(rarity);

            _lastResult = new FishingRhythmResult(
                _notesHit, _notesMissed, accuracy, _moneyLaundered, _suspicionAdded, rarity, fishName);

            if (playArea != null)
                playArea.SetActive(false);
            if (summaryPanel != null)
                summaryPanel.SetActive(true);
            if (summaryText != null)
                summaryText.text = _lastResult.ToSummaryString();

            if (autoCloseDelay > 0f)
                _autoCloseRoutine = StartCoroutine(AutoCloseAfterDelay());
        }

        /// <summary>Waits the auto-close delay, then closes the session.</summary>
        private IEnumerator AutoCloseAfterDelay()
        {
            yield return new WaitForSecondsRealtime(autoCloseDelay);
            _autoCloseRoutine = null;
            CloseSession();
        }

        /// <summary>Hides the summary and notifies listeners that the session is over.</summary>
        public void CloseSession()
        {
            if (_autoCloseRoutine != null)
            {
                StopCoroutine(_autoCloseRoutine);
                _autoCloseRoutine = null;
            }

            if (summaryPanel != null)
                summaryPanel.SetActive(false);

            RaiseSessionFinished();
        }

        /// <summary>
        /// Aborts an in-progress session, crediting whatever accuracy was earned so far. The money is converted
        /// here so leaving early still launders the share the player has played up to this point.
        /// </summary>
        public void CancelSession()
        {
            if (!_sessionActive)
            {
                // Already on the summary (or never started): just dismiss.
                CloseSession();
                return;
            }

            FinishSession();
        }

        /// <summary>
        /// Raises <see cref="SessionFinished"/> at most once per session. Both the close (button/auto-close) and
        /// cancel paths route through here so a double close, a cancel-then-close, or an auto-close racing the
        /// close button can never fire the event twice for the same session.
        /// </summary>
        private void RaiseSessionFinished()
        {
            if (_sessionFinishedRaised)
                return;

            _sessionFinishedRaised = true;
            SessionFinished?.Invoke(_lastResult);
        }

        /// <summary>True this frame if a configured hit input was pressed. Clicks over UI buttons are ignored.</summary>
        private bool HitPressedThisFrame()
        {
            if (acceptSpace)
            {
                Keyboard keyboard = Keyboard.current;
                if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                    return true;
            }

            if (acceptMouseClick)
            {
                Mouse mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOverUi())
                    return true;
            }

            return false;
        }

        /// <summary>True when the pointer is over an interactive UI element (so a click should not count as a hit).</summary>
        private static bool PointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        /// <summary>Builds the expanded note list from the chosen sequence and cycle count.</summary>
        private void BuildNotes()
        {
            _notes.Clear();

            List<NoteSpeed> baseSequence = ParseSequence(PickSequenceString());
            if (baseSequence.Count == 0)
            {
                // A half-configured prefab should still be playable rather than trap the player.
                Debug.LogWarning(
                    $"{nameof(FishingRhythmMinigameController)}: no valid notes parsed; falling back to 8 Normal notes.",
                    this);
                for (int i = 0; i < 8; i++)
                    baseSequence.Add(NoteSpeed.Normal);
            }

            int repeat = Mathf.Max(1, cycles);
            for (int c = 0; c < repeat; c++)
                _notes.AddRange(baseSequence);

            _maxScore = _notes.Count * Mathf.Max(0.0001f, perfectScore);
        }

        /// <summary>Chooses which sequence string to play this session.</summary>
        private string PickSequenceString()
        {
            if (noteSequences == null || noteSequences.Length == 0)
                return "N, N, N, N, N, N, N, N";

            if (!randomizeSequence || noteSequences.Length == 1)
                return noteSequences[0];

            return noteSequences[UnityEngine.Random.Range(0, noteSequences.Length)];
        }

        /// <summary>Parses an "N, F, S, ..." string into note speeds, skipping unknown tokens with a warning.</summary>
        private List<NoteSpeed> ParseSequence(string text)
        {
            var result = new List<NoteSpeed>();
            if (string.IsNullOrWhiteSpace(text))
                return result;

            string[] tokens = text.Split(SequenceSeparators, StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
            {
                switch (char.ToUpperInvariant(token[0]))
                {
                    case 'F':
                        result.Add(NoteSpeed.Fast);
                        break;
                    case 'N':
                        result.Add(NoteSpeed.Normal);
                        break;
                    case 'S':
                        result.Add(NoteSpeed.Slow);
                        break;
                    default:
                        Debug.LogWarning(
                            $"{nameof(FishingRhythmMinigameController)}: ignoring unknown note token '{token}'. " +
                            "Use F (fast), N (normal) or S (slow).",
                            this);
                        break;
                }
            }

            return result;
        }

        /// <summary>Trailing gap before the next note for the given speed.</summary>
        private float GapFor(NoteSpeed speed)
        {
            switch (speed)
            {
                case NoteSpeed.Fast:
                    return Mathf.Max(0f, fastGap);
                case NoteSpeed.Slow:
                    return Mathf.Max(0f, slowGap);
                default:
                    return Mathf.Max(0f, normalGap);
            }
        }

        /// <summary>Maps a final accuracy to a fish rarity using the configured thresholds.</summary>
        private FishRarity RarityFor(float accuracy)
        {
            if (accuracy >= legendaryAccuracy)
                return FishRarity.Legendary;
            if (accuracy >= rareAccuracy)
                return FishRarity.Rare;
            if (accuracy >= uncommonAccuracy)
                return FishRarity.Uncommon;
            return FishRarity.Common;
        }

        /// <summary>
        /// Picks a cosmetic fish variant for the earned rarity and shows it on the optional summary image/label.
        /// Returns the chosen display name, or an empty string when no variants are configured.
        /// </summary>
        private string ResolveFishVisual(FishRarity rarity)
        {
            FishVariant chosen = null;
            if (fishVariants != null)
            {
                foreach (FishVariant variant in fishVariants)
                {
                    if (variant != null && variant.rarity == rarity)
                    {
                        chosen = variant;
                        break;
                    }
                }
            }

            if (fishImage != null)
            {
                bool hasSprite = chosen != null && chosen.sprite != null;
                fishImage.enabled = hasSprite;
                if (hasSprite)
                {
                    fishImage.sprite = chosen.sprite;
                    fishImage.color = chosen.tint;
                }
            }

            string fishName = chosen != null ? chosen.displayName : string.Empty;
            if (fishLabel != null)
                fishLabel.text = string.IsNullOrEmpty(fishName) ? $"{rarity} fish" : $"{fishName} ({rarity})";

            return fishName;
        }

        /// <summary>Drives the approach ring fill and switches it to the "ready" colour inside the hit window.</summary>
        private void UpdateRingVisual(float now)
        {
            if (noteRing == null)
                return;

            float fill = Mathf.Clamp01((now - _noteStartTime) / Mathf.Max(0.01f, approachTime));
            noteRing.fillAmount = fill;

            bool inWindow = Mathf.Abs(now - _noteTargetTime) <= hitWindow;
            noteRing.color = inWindow ? readyColor : approachColor;
        }

        /// <summary>Updates the optional progress line if one is assigned.</summary>
        private void UpdateProgress()
        {
            if (progressText == null)
                return;

            int shown = Mathf.Clamp(_noteIndex + 1, 1, Mathf.Max(1, _notes.Count));
            progressText.text = $"Note {shown} / {_notes.Count}";
        }

        /// <summary>Builds the running status line with the live accuracy and hit/miss tally.</summary>
        private string BuildRunningStatus()
        {
            int resolved = _notesHit + _notesMissed;
            float running = _maxScore > 0f && resolved > 0
                ? Mathf.Clamp01(_totalScore / (resolved * Mathf.Max(0.0001f, perfectScore)))
                : 0f;
            return $"Hits: {_notesHit}   Misses: {_notesMissed}   Accuracy: {running:P0}";
        }

        /// <summary>Sets the optional prompt label and its colour.</summary>
        private void SetPrompt(string message, Color color)
        {
            if (promptText == null)
                return;

            promptText.text = message;
            promptText.color = color;
        }

        /// <summary>Updates the optional status line if one is assigned.</summary>
        private void UpdateStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
        }

        /// <summary>Stops the sequence and auto-close coroutines if running.</summary>
        private void StopPendingRoutines()
        {
            StopSequenceRoutine();

            if (_autoCloseRoutine != null)
            {
                StopCoroutine(_autoCloseRoutine);
                _autoCloseRoutine = null;
            }
        }

        /// <summary>Stops the note-sequence coroutine if running.</summary>
        private void StopSequenceRoutine()
        {
            if (_sequenceRoutine != null)
            {
                StopCoroutine(_sequenceRoutine);
                _sequenceRoutine = null;
            }
        }
    }
}
