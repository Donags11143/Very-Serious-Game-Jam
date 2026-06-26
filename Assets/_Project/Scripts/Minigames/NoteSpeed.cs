namespace Minigames
{
    /// <summary>
    /// Timing tag for a single rhythm note in the fishing minigame. A note's speed sets the gap before the
    /// next prompt, so the sequence's mix of speeds gives the round its rhythm. The designer notation is the
    /// first letter of each value: <c>F</c>, <c>N</c>, <c>S</c> (see
    /// <see cref="FishingRhythmMinigameController"/> for sequence parsing).
    /// </summary>
    public enum NoteSpeed
    {
        /// <summary>Fast note. Feels like a quarter note - the shortest gap before the next prompt.</summary>
        Fast = 0,

        /// <summary>Normal note. Feels like a half note - the medium gap before the next prompt.</summary>
        Normal = 1,

        /// <summary>Slow note. Feels like a full note - the longest gap before the next prompt.</summary>
        Slow = 2
    }
}
