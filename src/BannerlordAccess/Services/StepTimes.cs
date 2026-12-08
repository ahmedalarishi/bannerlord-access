using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What each step of a piece of work took, from the readings of one stopwatch (round 124).
    /// A whole time names no cause: "opened in four seconds" may be a wait for something
    /// else, a file on a slow drive, or the device itself. Each step is the time since the
    /// step before it, so the steps can never be more than the whole they are read from,
    /// and a wait is never counted to the work that follows it.
    /// </summary>
    internal sealed class StepTimes
    {
        private readonly List<string> _steps = new List<string>();
        private long _last;

        /// <summary>A step has ended, at this reading of the stopwatch that runs over all of them.</summary>
        public void Done(string step, long elapsedMilliseconds)
        {
            _steps.Add((elapsedMilliseconds - _last).ToString(CultureInfo.InvariantCulture) + " ms " + step);
            _last = elapsedMilliseconds;
        }

        /// <summary>The steps in their order, for the log. Empty when there was none.</summary>
        public string Describe()
        {
            return string.Join(", ", _steps);
        }
    }
}
