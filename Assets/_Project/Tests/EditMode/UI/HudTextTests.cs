using System;
using Colony.UI;
using NUnit.Framework;

namespace Colony.Tests.UI
{
    /// <summary>
    /// Checks the wording and the clock arithmetic of the HUD: day, time of day, stored amounts,
    /// the power line, colonists, speeds and the save and load messages.
    /// </summary>
    public sealed class HudTextTests
    {
        private const int NOON_MINUTE = 720;
        private const int LAST_MINUTE_OF_DAY = 1439;

        [Test]
        public void FormatDay_FirstDay_IsDayOne()
        {
            Assert.That(HudText.FormatDay(0), Is.EqualTo("Day 1"));
        }

        [Test]
        public void FormatDay_LaterDay_AddsOneToTheIndex()
        {
            Assert.That(HudText.FormatDay(41), Is.EqualTo("Day 42"));
        }

        [Test]
        public void FormatDay_NegativeIndex_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudText.FormatDay(-1));
        }

        [Test]
        public void GetMinuteOfDay_StartOfDay_IsMidnight()
        {
            Assert.That(HudText.GetMinuteOfDay(0.0), Is.EqualTo(0));
        }

        [Test]
        public void GetMinuteOfDay_HalfOfTheDay_IsNoon()
        {
            Assert.That(HudText.GetMinuteOfDay(0.5), Is.EqualTo(NOON_MINUTE));
        }

        [Test]
        public void GetMinuteOfDay_JustBeforeTheEndOfTheDay_IsTheLastMinute()
        {
            double justBelowOne = 1.0 - 1e-9;

            Assert.That(HudText.GetMinuteOfDay(justBelowOne), Is.EqualTo(LAST_MINUTE_OF_DAY));
        }

        [Test]
        public void GetMinuteOfDay_PartWayThroughAMinute_RoundsDown()
        {
            // A quarter of the day is 06:00; half a minute later is still 06:00.
            double halfAMinuteAfterSix = 0.25 + 0.5 / HudText.MINUTES_PER_DAY;

            Assert.That(HudText.GetMinuteOfDay(halfAMinuteAfterSix), Is.EqualTo(6 * HudText.MINUTES_PER_HOUR));
        }

        [TestCase(-0.1)]
        [TestCase(1.0)]
        [TestCase(double.NaN)]
        public void GetMinuteOfDay_ProgressOutsideTheDay_Throws(double dayProgress)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudText.GetMinuteOfDay(dayProgress));
        }

        [Test]
        public void FormatTimeOfDay_Midnight_IsAllZeros()
        {
            Assert.That(HudText.FormatTimeOfDay(0), Is.EqualTo("00:00"));
        }

        [Test]
        public void FormatTimeOfDay_SingleDigitHourAndMinute_AddsLeadingZeros()
        {
            Assert.That(HudText.FormatTimeOfDay(6 * HudText.MINUTES_PER_HOUR + 5), Is.EqualTo("06:05"));
        }

        [Test]
        public void FormatTimeOfDay_LastMinuteOfTheDay_IsOneMinuteToMidnight()
        {
            Assert.That(HudText.FormatTimeOfDay(LAST_MINUTE_OF_DAY), Is.EqualTo("23:59"));
        }

        [TestCase(-1)]
        [TestCase(HudText.MINUTES_PER_DAY)]
        public void FormatTimeOfDay_MinuteOutsideTheDay_Throws(int minuteOfDay)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudText.FormatTimeOfDay(minuteOfDay));
        }

        [Test]
        public void FormatStoredAmount_BelowCapacity_ShowsAmountOutOfCapacity()
        {
            Assert.That(HudText.FormatStoredAmount(100, 500), Is.EqualTo("100 / 500"));
        }

        [Test]
        public void FormatStoredAmount_Empty_ShowsZero()
        {
            Assert.That(HudText.FormatStoredAmount(0, 1000), Is.EqualTo("0 / 1000"));
        }

        [Test]
        public void FormatStoredAmount_AboveCapacityAfterLoading_ShowsTheRealAmount()
        {
            Assert.That(HudText.FormatStoredAmount(600, 500), Is.EqualTo("600 / 500"));
        }

        [Test]
        public void FormatPowerBalance_WholeProduction_ShowsOneDecimalAndTheUse()
        {
            Assert.That(HudText.FormatPowerBalance(5f, 3), Is.EqualTo("Power +5.0/s · use 3/s"));
        }

        [Test]
        public void FormatPowerBalance_HalfUnitFromWind_ShowsTheFraction()
        {
            Assert.That(HudText.FormatPowerBalance(1.5f, 0), Is.EqualTo("Power +1.5/s · use 0/s"));
        }

        [Test]
        public void FormatPowerBalance_NothingProducedOrUsed_ShowsZeros()
        {
            Assert.That(HudText.FormatPowerBalance(0f, 0), Is.EqualTo("Power +0.0/s · use 0/s"));
        }

        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void FormatPowerBalance_ProductionNegativeOrNotFinite_Throws(float productionPerSecond)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudText.FormatPowerBalance(productionPerSecond, 0));
        }

        [Test]
        public void FormatPowerBalance_NegativeUse_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudText.FormatPowerBalance(0f, -1));
        }

        [TestCase(10, "Colonists 10")]
        [TestCase(1, "Colonists 1")]
        [TestCase(0, "Colonists 0")]
        public void FormatColonists_Count_ShowsTheCount(int colonistCount, string expectedText)
        {
            Assert.That(HudText.FormatColonists(colonistCount), Is.EqualTo(expectedText));
        }

        [Test]
        public void FormatColonists_NegativeCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudText.FormatColonists(-1));
        }

        [TestCase(1.0, "1×")]
        [TestCase(3.0, "3×")]
        [TestCase(1.5, "1.5×")]
        public void FormatSpeed_Speed_ShowsTheNumberAndTimesSign(double speed, string expectedText)
        {
            Assert.That(HudText.FormatSpeed(speed), Is.EqualTo(expectedText));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NaN)]
        public void FormatSpeed_SpeedThatIsNotPositive_Throws(double speed)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudText.FormatSpeed(speed));
        }

        [Test]
        public void FormatSaveFailed_Reason_ShowsTheReason()
        {
            Assert.That(HudText.FormatSaveFailed("disk full"), Is.EqualTo("Could not save: disk full"));
        }

        [Test]
        public void FormatLoadFailed_Reason_ShowsTheReason()
        {
            Assert.That(HudText.FormatLoadFailed("no saved game"), Is.EqualTo("Could not load: no saved game"));
        }

        [Test]
        public void FormatSaveFailed_NullReason_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => HudText.FormatSaveFailed(null));
        }

        [Test]
        public void FormatLoadFailed_NullReason_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => HudText.FormatLoadFailed(null));
        }
    }
}
