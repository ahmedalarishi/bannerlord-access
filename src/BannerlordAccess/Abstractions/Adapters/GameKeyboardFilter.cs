using System;
using System.Diagnostics;
using System.Reflection;
using TaleWorlds.InputSystem;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Puts the mod's filter in front of the game's keyboard, and takes it away again (round
    /// 148). Read from the game's code, v1.5.7: every question about a key, wherever the
    /// game's managed code asks it, ends at one object, and a private static field of the
    /// game's input holds that object. The filter goes into that field. The game sets the
    /// field itself only once, at its start, in a method that begins the whole input anew;
    /// so that method is no way in.
    /// </summary>
    public sealed class GameKeyboardFilter : IKeyboardFilter
    {
        private const int Batches = 5;
        private const int QuestionsInABatch = 1000;

        private readonly GameInputSource _keyboard;
        private FilteredInputManager? _filter;

        /// <param name="keyboard">The mod's own reading of the keyboard, which goes on beneath the filter.</param>
        public GameKeyboardFilter(GameInputSource keyboard)
        {
            _keyboard = keyboard ?? throw new ArgumentNullException(nameof(keyboard));
        }

        private static FieldInfo Place =>
            typeof(TaleWorlds.InputSystem.Input).GetField("_inputManager", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingFieldException("The game's input has no field for its keyboard any more.");

        public string StandingThere => Place.GetValue(null)?.GetType().FullName ?? "nothing";

        public void PutIn(IKeyJudge judge)
        {
            FieldInfo place = Place;
            IInputManager beneath = (IInputManager?)place.GetValue(null)
                ?? throw new InvalidOperationException("The game has no keyboard yet.");
            var filter = new FilteredInputManager(beneath, judge);
            _keyboard.ReadBeneath(beneath);
            place.SetValue(null, filter);
            _filter = filter;
        }

        public void TakeOut()
        {
            FilteredInputManager? filter = _filter;
            if (filter == null)
            {
                return;
            }

            // From here on the filter hands everything on as it is, wherever it stands.
            _filter = null;
            filter.Judge = null;
            _keyboard.ReadBeneath(null);
            FieldInfo place = Place;
            if (ReferenceEquals(place.GetValue(null), filter))
            {
                place.SetValue(null, filter.Beneath);
            }
        }

        public (double Without, double With) TimeOfAQuestion()
        {
            FilteredInputManager filter = _filter ?? throw new InvalidOperationException("The filter is not in its place, so there is nothing to measure.");
            return (Microseconds(filter.Beneath), Microseconds(filter));
        }

        /// <summary>What one question takes in the quickest of a few batches: the first one also pays for the code being made.</summary>
        private static double Microseconds(IInputManager keyboard)
        {
            long quickest = long.MaxValue;
            for (int batch = 0; batch < Batches; batch++)
            {
                long started = Stopwatch.GetTimestamp();
                for (int question = 0; question < QuestionsInABatch; question++)
                {
                    keyboard.IsKeyPressed(InputKey.W);
                }

                quickest = Math.Min(quickest, Stopwatch.GetTimestamp() - started);
            }

            return quickest * 1_000_000d / Stopwatch.Frequency / QuestionsInABatch;
        }
    }
}
