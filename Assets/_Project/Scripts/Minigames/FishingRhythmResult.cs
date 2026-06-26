namespace Minigames
{
    /// <summary>
    /// Immutable summary of a single fishing-rhythm session. Produced by the
    /// <see cref="FishingRhythmMinigameController"/> and handed to the launcher so the result can be displayed
    /// and relayed back to the shop. Mirrors the result structs of the other laundering minigames.
    /// </summary>
    public readonly struct FishingRhythmResult
    {
        /// <summary>Number of notes the player landed (Perfect, Good or Okay).</summary>
        public int NotesHit { get; }

        /// <summary>Number of notes the player missed (no input, or input outside the hit window).</summary>
        public int NotesMissed { get; }

        /// <summary>Final accuracy in the range 0..1: total timing score over the maximum possible score.</summary>
        public float Accuracy { get; }

        /// <summary>Total dirty money converted to clean money this session.</summary>
        public int MoneyLaundered { get; }

        /// <summary>Total suspicion added by missed notes this session.</summary>
        public int SuspicionAdded { get; }

        /// <summary>Cosmetic rarity of the fish reeled in, derived from <see cref="Accuracy"/>.</summary>
        public FishRarity Rarity { get; }

        /// <summary>Cosmetic display name of the fish reeled in (may be empty if no variants are configured).</summary>
        public string FishName { get; }

        /// <summary>Creates a result snapshot.</summary>
        public FishingRhythmResult(
            int notesHit,
            int notesMissed,
            float accuracy,
            int moneyLaundered,
            int suspicionAdded,
            FishRarity rarity,
            string fishName)
        {
            NotesHit = notesHit;
            NotesMissed = notesMissed;
            Accuracy = accuracy;
            MoneyLaundered = moneyLaundered;
            SuspicionAdded = suspicionAdded;
            Rarity = rarity;
            FishName = fishName;
        }

        /// <summary>Multi-line summary suitable for the in-minigame end-of-session panel.</summary>
        public string ToSummaryString()
        {
            string catchLine = string.IsNullOrEmpty(FishName)
                ? $"Caught: {Rarity} fish\n"
                : $"Caught: {FishName} ({Rarity})\n";

            return catchLine +
                   $"Accuracy: {Accuracy:P0}\n" +
                   $"Notes hit: {NotesHit}\n" +
                   $"Notes missed: {NotesMissed}\n" +
                   $"Money laundered: ${MoneyLaundered}\n" +
                   $"Suspicion added: {SuspicionAdded}";
        }

        /// <summary>Single-line summary suitable for the shop's transient feedback line.</summary>
        public string ToShopFeedbackString()
        {
            return $"Reeled in ${MoneyLaundered} clean ({Accuracy:P0} accuracy, {NotesHit} hits / {NotesMissed} misses).";
        }
    }
}
