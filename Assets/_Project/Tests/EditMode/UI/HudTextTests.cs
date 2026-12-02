using System;
using Colony.UI;
using NUnit.Framework;

namespace Colony.Tests.UI
{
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
        [TestCase(1440)]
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
    }
}
