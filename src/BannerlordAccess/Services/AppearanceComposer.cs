using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Pure formatting for appearance sliders. Continuous sliders speak as
    /// "percent, band" (user choice: precise AND quick to parse); discrete pickers
    /// (teeth, eyebrows, voice presets) speak as "option N of M".
    /// </summary>
    public static class AppearanceComposer
    {
        public static string DescribeSliderValue(
            float value, float min, float max, bool isDiscrete, bool includeBand = true)
        {
            if (isDiscrete)
            {
                int position = (int)Math.Round(value - min) + 1;
                int total = (int)Math.Round(max - min) + 1;
                return $"option {position} of {total}";
            }

            float range = max - min;
            int percent = range <= 0f
                ? 0
                : (int)Math.Round((value - min) / range * 100f, MidpointRounding.AwayFromZero);
            percent = Math.Max(0, Math.Min(100, percent));
            if (!includeBand)
            {
                // Gradient color sliders (eye color): a "medium" band on a color reads
                // like a size — the percent alone is the honest readout.
                return $"{percent} percent";
            }

            string band = percent < 34 ? "low" : (percent < 66 ? "medium" : "high");
            return $"{percent} percent, {band}";
        }
    }
}
