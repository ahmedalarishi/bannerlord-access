using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the main hand holds, said as it changes (round 149). The game has one event for both
    /// hands, so a shield taken up had the sword named a second time. This looks at the main
    /// hand itself, in every frame, and compares it with what was said of it last.
    ///
    /// While one weapon goes and the next one comes the hand is empty for a moment, and so it is
    /// before a body's first weapon. Only hands that stay empty are said to be so. While the
    /// player uses an object of the scene its empty hand is not counted: the game takes the
    /// weapon out of the hand at the training field's weapon rack, and "Hands empty." came in
    /// the middle of the swap (round 150).
    /// </summary>
    public sealed class MainHandNotice
    {
        /// <summary>How long the hand has to be empty before it is said, in seconds. From one weapon to the next a session's log has 0.10 and 0.13.</summary>
        public const double EmptyForGood = 0.3;

        private object? _body;

        /// <summary>What was said of this body's hand last: a weapon, and which one, or else that it is empty, or nothing yet.</summary>
        private bool _saidAWeapon;
        private int _slot;
        private object? _item;

        /// <summary>How long the hand has been empty since it held that weapon, in seconds.</summary>
        private double _emptyFor;

        /// <summary>One look at the main hand.</summary>
        /// <param name="seconds">How long ago the last look was.</param>
        /// <param name="body">Whose hand it is. An arena gives the player another body for every round; after a talk the game hands them the one they had.</param>
        /// <param name="hasWeapon">Whether it holds something.</param>
        /// <param name="slot">The weapon's slot: two bundles of the same javelins are two weapons.</param>
        /// <param name="item">Its item.</param>
        /// <param name="name">Its name, asked for only when there is something to say.</param>
        /// <param name="usesAnObject">Whether the player uses an object of the scene, such as a weapon rack.</param>
        /// <returns>The line, or null where nothing changed.</returns>
        public string? Look(double seconds, object body, bool hasWeapon, int slot, object? item, Func<string?> name, bool usesAnObject = false)
        {
            if (!ReferenceEquals(body, _body))
            {
                _body = body;
                _saidAWeapon = false;
            }

            if (hasWeapon)
            {
                bool isTheSame = _saidAWeapon && slot == _slot && ReferenceEquals(item, _item);
                _saidAWeapon = true;
                _slot = slot;
                _item = item;
                _emptyFor = 0;
                return isTheSame ? null : PlayerBodyWords.Wielding(name());
            }

            if (usesAnObject)
            {
                _emptyFor = 0;
                return null;
            }

            _emptyFor += seconds;
            if (!_saidAWeapon || _emptyFor < EmptyForGood)
            {
                return null;
            }

            _saidAWeapon = false;
            return PlayerBodyWords.HandsEmpty;
        }
    }
}
