using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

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
    /// Round 94 (the user's design): F acts on the latest choice from EITHER list. Using
    /// the bracket list (YieldToTarget) drops the choice made here and lets the bracket
    /// target act once it is within reach; a step here takes F back. TakeForInteractKey
    /// is the one place that decides what the F press acts on.
    /// Round 95 (the user's ask): seated, the list offers the player's own seat with the
    /// game's "Get Up"; horses are offered to mount and dismount; a listed thing F
    /// cannot act on right now says why instead.
    /// </summary>
    public sealed class NearbyInteractableRing
    {
        public const string NothingNearby = "Nothing to interact with nearby.";

        private readonly Func<IReadOnlyList<NearbyInteractable>> _gather;
        private string? _chosenId;
        private bool _targetClaims;

        /// <summary>How close a bracket target and a nearby thing must stand to be the same thing, in meters.</summary>
        private const float SamePlaceMeters = 0.6f;

        /// <summary>The height difference that still counts as the same thing (floors apart do not).</summary>
        private const float SamePlaceHeightMeters = 1.5f;

        private readonly Func<NavPlayerState?>? _pose;

        /// <param name="pose">
        /// Where the player stands and faces, for telling apart entries that would read
        /// the same; without it they read as they are.
        /// </param>
        public NearbyInteractableRing(Func<IReadOnlyList<NearbyInteractable>> gather, Func<NavPlayerState?>? pose = null)
        {
            _gather = gather;
            _pose = pose;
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

        /// <summary>Drops the choice when it is this entry (the seat the player just left by other means).</summary>
        public void Forget(string id)
        {
            if (_chosenId == id)
            {
                Clear();
            }
        }

        /// <summary>The line for a choice that left reach before F was pressed.</summary>
        public static string NoLongerInReach(string name) => $"{name} is no longer in reach.";

        /// <summary>True while the bracket list spoke last: its target is what F acts on once in reach.</summary>
        public bool TargetClaims => _targetClaims;

        /// <summary>
        /// The bracket list was used (a target chosen, read or turned to): the choice made
        /// here is dropped, and the bracket target is what F acts on once it is within
        /// reach (round 94).
        /// </summary>
        public void YieldToTarget()
        {
            Clear();
            _targetClaims = true;
        }

        /// <summary>
        /// What the F press acts on, taken once: the choice made here when this list
        /// spoke last, else the bracket target when that list spoke last and the target
        /// is within reach right now. Null leaves F to the game. A choice made here that
        /// has left reach is gone, and the explanation says so; a bracket target out of
        /// reach keeps its claim for when the player arrives. Seated, only a person or
        /// the seat itself is handed over (the game talks from a chair, or stands the
        /// player up; rounds 89 and 95); anything else stays as it is and the press is
        /// the game's own stand-up. A thing F cannot act on right now hands nothing
        /// over: its reason is the explanation, and it stays chosen for when it can.
        /// </summary>
        public NearbyInteractable? TakeForInteractKey(
            bool seated, NavTarget? selectedTarget, out string? explanation)
        {
            explanation = null;
            if (_chosenId != null)
            {
                string? name = ChosenName;
                NearbyInteractable? choice = Selected;
                if (choice == null)
                {
                    Clear();
                    explanation = name == null ? null : NoLongerInReach(name);
                    return null;
                }

                if (seated && !choice.IsPerson && !choice.IsCurrentUse)
                {
                    return null;
                }

                if (choice.Refusal != null)
                {
                    explanation = choice.Refusal;
                    return null;
                }

                Clear();
                return choice;
            }

            if (!_targetClaims || selectedTarget == null)
            {
                return null;
            }

            NearbyInteractable? match = Find(selectedTarget, _gather());
            if (match == null || (seated && !match.IsPerson && !match.IsCurrentUse))
            {
                return null;
            }

            if (match.Refusal != null)
            {
                explanation = match.Refusal;
                return null;
            }

            _targetClaims = false;
            return match;
        }

        /// <summary>The nearby thing that is this bracket target: the same id (a person), else the same place.</summary>
        private static NearbyInteractable? Find(NavTarget target, IReadOnlyList<NearbyInteractable> nearby)
        {
            NearbyInteractable? best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < nearby.Count; i++)
            {
                NearbyInteractable candidate = nearby[i];
                if (candidate.Id == target.Id)
                {
                    return candidate;
                }

                if (candidate.X == null || candidate.Y == null || candidate.Z == null
                    || Math.Abs(candidate.Z.Value - target.Z) > SamePlaceHeightMeters)
                {
                    continue;
                }

                float dx = candidate.X.Value - target.X;
                float dy = candidate.Y.Value - target.Y;
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                if (distance <= SamePlaceMeters && distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private string Step(int direction)
        {
            _targetClaims = false; // this list speaks last now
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
            return $"{Line(nearby, next)}, {next + 1} of {nearby.Count}";
        }

        /// <summary>
        /// The entry's line. Two entries that would read the same (two horses of one kind
        /// side by side, both "Rouncey, Mount"; round 98, from the field) each say where
        /// they are, in the bracket list's words: "Rouncey, Mount, left, 79 degrees, 1
        /// meter". An entry that reads like no other stays as short as it is.
        /// </summary>
        private string Line(IReadOnlyList<NearbyInteractable> nearby, int index)
        {
            NearbyInteractable entry = nearby[index];
            string line = FocusPromptComposer.BrowsingLine(entry);
            bool hasTwin = false;
            for (int i = 0; i < nearby.Count && !hasTwin; i++)
            {
                hasTwin = i != index && string.Equals(FocusPromptComposer.BrowsingLine(nearby[i]), line, StringComparison.Ordinal);
            }

            NavPlayerState? pose = hasTwin && entry.X != null && entry.Y != null ? _pose?.Invoke() : null;
            if (pose == null)
            {
                return line;
            }

            NavPlayerState player = pose.Value;
            float dx = entry.X!.Value - player.X;
            float dy = entry.Y!.Value - player.Y;
            int degrees = (int)Math.Round(
                NavBearingComposer.SignedAngleDegrees(player.HeadingX, player.HeadingY, dx, dy), MidpointRounding.AwayFromZero);
            float meters = (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
            return $"{line}, {NavBearingComposer.DescribeDirection(degrees)}, {NavBearingComposer.DescribeDistance(meters)}";
        }
    }
}
