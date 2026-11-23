using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The nearby-interactables ring (round 87, user design): Apostrophe and SemiColon
    /// cycle through everything within the game's own interaction reach — people,
    /// seats, doors — nearest first, so F can act on a chosen one instead of whatever
    /// the crosshair happens to hit. The surroundings are re-gathered live on every
    /// step and every read, never cached; the choice is tracked by id, so it survives
    /// reordering as things move, and lapses on its own when the chosen thing leaves
    /// reach (ChosenName keeps the last name for the spoken explanation).
    /// </summary>
    public sealed class NearbyInteractableRing
    {
        public const string NothingNearby = "Nothing to interact with nearby.";

        private readonly Func<IReadOnlyList<NearbyInteractable>> _gather;
        private string? _chosenId;

        public NearbyInteractableRing(Func<IReadOnlyList<NearbyInteractable>> gather)
        {
            _gather = gather;
        }

        public bool HasChoice => _chosenId != null;

        /// <summary>The name last chosen, kept after the choice lapses so the lapse can be explained.</summary>
        public string? ChosenName { get; private set; }

        public string Next() => Step(1);

        public string Previous() => Step(-1);

        /// <summary>The choice re-validated against the live surroundings; null once it is gone (the choice lapses).</summary>
        public NearbyInteractable? Selected
        {
            get
            {
                if (_chosenId == null)
                {
                    return null;
                }

                IReadOnlyList<NearbyInteractable> nearby = _gather();
                for (int i = 0; i < nearby.Count; i++)
                {
                    if (nearby[i].Id == _chosenId)
                    {
                        return nearby[i];
                    }
                }

                _chosenId = null;
                return null;
            }
        }

        public void Clear()
        {
            _chosenId = null;
            ChosenName = null;
        }

        private string Step(int direction)
        {
            IReadOnlyList<NearbyInteractable> nearby = _gather();
            if (nearby.Count == 0)
            {
                _chosenId = null;
                ChosenName = null;
                return NothingNearby;
            }

            int current = -1;
            for (int i = 0; i < nearby.Count; i++)
            {
                if (nearby[i].Id == _chosenId)
                {
                    current = i;
                    break;
                }
            }

            int next = current < 0
                ? (direction > 0 ? 0 : nearby.Count - 1)
                : ((current + direction) % nearby.Count + nearby.Count) % nearby.Count;
            _chosenId = nearby[next].Id;
            ChosenName = nearby[next].Name;
            return $"{nearby[next].DisplayName}, {next + 1} of {nearby.Count}";
        }
    }
}
