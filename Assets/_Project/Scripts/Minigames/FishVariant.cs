using System;
using UnityEngine;

namespace Minigames
{
    /// <summary>
    /// Rarity of the fish reeled in at the end of a fishing-rhythm round. Purely cosmetic flavour derived from
    /// the player's final accuracy - the laundering result is unaffected by which fish is caught. Exposed so the
    /// designer sketch's common / uncommon / rare / legendary fish can be surfaced as a data hook.
    /// </summary>
    public enum FishRarity
    {
        /// <summary>Caught on a low-accuracy round.</summary>
        Common = 0,

        /// <summary>Caught on a middling round.</summary>
        Uncommon = 1,

        /// <summary>Caught on a strong round.</summary>
        Rare = 2,

        /// <summary>Caught on a near-perfect round.</summary>
        Legendary = 3
    }

    /// <summary>
    /// Optional cosmetic fish definition. Fill an array of these on the controller to give each rarity a name,
    /// sprite and tint; the controller picks one matching the rarity earned by the round and shows it on the
    /// summary if a fish image/label is wired. Leaving the array empty falls back to showing the rarity name
    /// only - the fish are flavour, never gameplay.
    /// </summary>
    [Serializable]
    public class FishVariant
    {
        [Tooltip("Display name shown on the summary, e.g. \"Old Boot\", \"Golden Koi\".")]
        public string displayName = "Fish";

        [Tooltip("Rarity bucket this variant belongs to. The earned rarity selects from the matching variants.")]
        public FishRarity rarity = FishRarity.Common;

        [Tooltip("Optional sprite shown on the summary fish image, if one is assigned on the controller.")]
        public Sprite sprite;

        [Tooltip("Optional tint applied to the summary fish image.")]
        public Color tint = Color.white;
    }
}
