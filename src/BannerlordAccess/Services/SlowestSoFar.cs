namespace BannerlordAccess.Services
{
    /// <summary>
    /// When slow work is worth a line in the log: over a limit the first time, and after that
    /// only when it is slower than ever. So work that is slow every time cannot fill the log.
    /// The rule of the slow key presses (round 115), shared with <see cref="OutputCost"/>
    /// since round 121.
    /// </summary>
    internal sealed class SlowestSoFar
    {
        private double _milliseconds;

        public SlowestSoFar(double limitMilliseconds)
        {
            _milliseconds = limitMilliseconds;
        }

        /// <summary>True when this time is worth a line. It is then the one to beat.</summary>
        public bool TakeIfSlower(double milliseconds)
        {
            if (milliseconds <= _milliseconds)
            {
                return false;
            }

            _milliseconds = milliseconds;
            return true;
        }
    }
}
