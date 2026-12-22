using System;
using System.Globalization;

namespace Colony.UI
{
    /// <summary>
    /// Turns the numbers the HUD shows into text. Kept apart from <see cref="HudView"/> so the
    /// wording and the clock arithmetic can be checked by Edit Mode tests without a scene.
    /// </summary>
    public static class HudText
    {
        public const int MINUTES_PER_HOUR = 60;
        public const int MINUTES_PER_DAY = HOURS_PER_DAY * MINUTES_PER_HOUR;
        public const string GAME_SAVED_MESSAGE = "Game saved";
        public const string GAME_LOADED_MESSAGE = "Game loaded";
        public const string NO_SAVED_GAME_MESSAGE = "No saved game yet";
        public const string PAUSE_BUTTON_TEXT = "Pause";

        private const int HOURS_PER_DAY = 24;
        private const string DAY_FORMAT = "Day {0}";
        private const string TIME_FORMAT = "{0:00}:{1:00}";
        private const string STORED_AMOUNT_FORMAT = "{0} / {1}";
        private const string POWER_BALANCE_FORMAT = "Power +{0:0.0}/s \u00b7 use {1}/s";
        private const string COLONISTS_FORMAT = "Colonists {0}";
        private const string SAVE_FAILED_FORMAT = "Could not save: {0}";
        private const string LOAD_FAILED_FORMAT = "Could not load: {0}";
        private const string SPEED_FORMAT = "{0}×";

        /// <summary>
        /// The day as players count it: "Day 1" during the first day. The calendar counts
        /// days from 0, so one is added here.
        /// </summary>
        public static string FormatDay(int dayIndex)
        {
            if (dayIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(dayIndex), dayIndex, "A day index cannot be negative.");
            }

            return string.Format(CultureInfo.InvariantCulture, DAY_FORMAT, dayIndex + 1);
        }

        /// <summary>
        /// The whole minute of a 24-hour game day that the progress falls in, rounded down:
        /// 0 at midnight, 720 at noon, 1439 in the last minute.
        /// </summary>
        /// <param name="dayProgress">From 0 at the start of the day up to, but not including, 1.</param>
        public static int GetMinuteOfDay(double dayProgress)
        {
            // Written so that not-a-number also fails: every comparison with NaN is false.
            if (!(dayProgress >= 0.0 && dayProgress < 1.0))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(dayProgress),
                    dayProgress,
                    "Day progress must be at least 0 and less than 1.");
            }

            return (int)Math.Floor(dayProgress * MINUTES_PER_DAY);
        }

        /// <summary>The minute of the day as a 24-hour clock, for example "06:05".</summary>
        public static string FormatTimeOfDay(int minuteOfDay)
        {
            if (minuteOfDay < 0 || minuteOfDay >= MINUTES_PER_DAY)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(minuteOfDay),
                    minuteOfDay,
                    $"The minute of the day must be from 0 to {MINUTES_PER_DAY - 1}.");
            }

            int hour = minuteOfDay / MINUTES_PER_HOUR;
            int minuteOfHour = minuteOfDay % MINUTES_PER_HOUR;
            return string.Format(CultureInfo.InvariantCulture, TIME_FORMAT, hour, minuteOfHour);
        }

        /// <summary>
        /// How much of a resource is stored out of how much fits, for example "100 / 500".
        /// The amount may be above the capacity after loading a game; it is shown as it is.
        /// </summary>
        public static string FormatStoredAmount(int amount, int capacity)
        {
            return string.Format(CultureInfo.InvariantCulture, STORED_AMOUNT_FORMAT, amount, capacity);
        }

        /// <summary>
        /// Energy produced and used each second, for example "Power +1.5/s · use 3/s".
        /// Production is shown with one decimal, because wind gives fractions.
        /// </summary>
        public static string FormatPowerBalance(float productionPerSecond, int usePerSecond)
        {
            // Written so that not-a-number also fails: every comparison with NaN is false.
            if (!(productionPerSecond >= 0f) || float.IsInfinity(productionPerSecond))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(productionPerSecond),
                    productionPerSecond,
                    "Energy production must be a number of at least 0.");
            }

            if (usePerSecond < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(usePerSecond), usePerSecond, "Energy use cannot be negative.");
            }

            return string.Format(CultureInfo.InvariantCulture, POWER_BALANCE_FORMAT, productionPerSecond, usePerSecond);
        }

        /// <summary>How many colonists are alive, for example "Colonists 10".</summary>
        public static string FormatColonists(int colonistCount)
        {
            if (colonistCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(colonistCount), colonistCount, "A colonist count cannot be negative.");
            }

            return string.Format(CultureInfo.InvariantCulture, COLONISTS_FORMAT, colonistCount);
        }

        /// <summary>A game speed as its button shows it, for example "2×" or "1.5×".</summary>
        public static string FormatSpeed(double speed)
        {
            if (!(speed > 0.0) || double.IsInfinity(speed))
            {
                throw new ArgumentOutOfRangeException(nameof(speed), speed, "A game speed must be a positive number.");
            }

            return string.Format(CultureInfo.InvariantCulture, SPEED_FORMAT, speed);
        }

        /// <summary>Why a quick save failed, for example "Could not save: the disk is full".</summary>
        public static string FormatSaveFailed(string reason)
        {
            return FormatFailure(SAVE_FAILED_FORMAT, reason);
        }

        /// <summary>Why a quick load failed; the game that was running goes on.</summary>
        public static string FormatLoadFailed(string reason)
        {
            return FormatFailure(LOAD_FAILED_FORMAT, reason);
        }

        private static string FormatFailure(string format, string reason)
        {
            if (reason == null)
            {
                throw new ArgumentNullException(nameof(reason));
            }

            return string.Format(CultureInfo.InvariantCulture, format, reason);
        }
    }
}
