using System;

namespace Colony.Economy
{
    /// <summary>
    /// Turns durations written in seconds in the data (a recipe's duration, a deposit's cycle
    /// time) into whole simulation ticks, and checks the tick length the economy systems are
    /// created with. One place, so production and mining round the same way.
    /// </summary>
    internal static class TickDuration
    {
        /// <summary>Fewest ticks anything timed takes, however short its duration in the data.</summary>
        public const int MIN_TICKS = 1;

        /// <summary>Throws unless the tick length is a positive, finite number of seconds.</summary>
        public static void RequireValidTickLength(double tickSeconds, string parameterName)
        {
            bool isValid = tickSeconds > 0.0 && !double.IsInfinity(tickSeconds);
            if (!isValid)
            {
                throw new ArgumentOutOfRangeException(parameterName, tickSeconds, "A tick must last a positive time.");
            }
        }

        /// <summary>
        /// The duration in whole ticks, rounded to the nearest tick: 10 s is 100 ticks of 0.1 s.
        /// A very short duration still takes one tick.
        /// </summary>
        public static int FromSeconds(double durationSeconds, double tickSeconds)
        {
            double ticks = Math.Round(durationSeconds / tickSeconds, MidpointRounding.AwayFromZero);
            return Math.Max(MIN_TICKS, (int)ticks);
        }
    }
}
