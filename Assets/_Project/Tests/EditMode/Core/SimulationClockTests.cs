using System;
using Colony.Core;
using NUnit.Framework;

namespace Colony.Tests.Core
{
    /// <summary>
    /// Checks that the clock turns frame time into whole ticks: partial ticks carry over, long
    /// frames are capped, and pause and speed change how many ticks a frame gives.
    /// </summary>
    public sealed class SimulationClockTests
    {
        private const double TICK_SECONDS = 0.1;
        private const double HALF_TICK_SECONDS = 0.05;
        private const double TOLERANCE_SECONDS = 0.000001;
        private const double DOUBLE_SPEED = 2.0;
        private const double HALF_SPEED = 0.5;

        // Far longer than SimulationClock.MAX_FRAME_SECONDS (0.25 s), so only the cap is counted:
        // two whole ticks and half a tick left over, or five whole ticks at double speed.
        private const double FRAME_LONGER_THAN_THE_CAP_SECONDS = 5.0;
        private const int WHOLE_TICKS_IN_A_CAPPED_FRAME = 2;
        private const int WHOLE_TICKS_IN_A_CAPPED_FRAME_AT_DOUBLE_SPEED = 5;

        private const int TICKS_PER_SECOND = 10;
        private const long SAVED_TICK_COUNT = 28800;

        private SimulationClock _clock;

        [SetUp]
        public void CreateClock()
        {
            _clock = new SimulationClock(TICK_SECONDS);
        }

        [TestCase(0.0)]
        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Constructor_WithInvalidTickLength_Throws(double tickSeconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationClock(tickSeconds));
        }

        [Test]
        public void Constructor_WithValidTickLength_StartsAtTickZeroRunningAtNormalSpeed()
        {
            Assert.That(_clock.TickCount, Is.EqualTo(0));
            Assert.That(_clock.IsPaused, Is.False);
            Assert.That(_clock.Speed, Is.EqualTo(SimulationClock.NORMAL_SPEED));
        }

        [Test]
        public void Advance_ByLessThanATick_CountsNoTick()
        {
            _clock.Advance(HALF_TICK_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(0));
        }

        [Test]
        public void Advance_ByTwoHalfTicks_CountsOneTick()
        {
            _clock.Advance(HALF_TICK_SECONDS);
            _clock.Advance(HALF_TICK_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(1));
        }

        [Test]
        public void Advance_ByExactlyOneTick_CountsOneTick()
        {
            _clock.Advance(TICK_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(1));
        }

        [Test]
        public void Advance_ByZero_CountsNoTick()
        {
            _clock.Advance(0.0);

            Assert.That(_clock.TickCount, Is.EqualTo(0));
        }

        [Test]
        public void Advance_ByAFrameLongerThanTheCap_CountsOnlyTheCap()
        {
            _clock.Advance(FRAME_LONGER_THAN_THE_CAP_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(WHOLE_TICKS_IN_A_CAPPED_FRAME));
        }

        [Test]
        public void Advance_AfterACappedFrame_KeepsTheHalfTickLeftOver()
        {
            _clock.Advance(SimulationClock.MAX_FRAME_SECONDS);

            _clock.Advance(HALF_TICK_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(WHOLE_TICKS_IN_A_CAPPED_FRAME + 1));
        }

        [Test]
        public void Advance_AtDoubleSpeed_CountsTwiceTheTicks()
        {
            _clock.SetSpeed(DOUBLE_SPEED);

            _clock.Advance(TICK_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(2));
        }

        [Test]
        public void Advance_AtHalfSpeed_CountsHalfTheTicks()
        {
            _clock.SetSpeed(HALF_SPEED);

            _clock.Advance(TICK_SECONDS + TICK_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(1));
        }

        [Test]
        public void Advance_AtDoubleSpeedByALongFrame_AppliesTheCapBeforeTheSpeed()
        {
            _clock.SetSpeed(DOUBLE_SPEED);

            _clock.Advance(FRAME_LONGER_THAN_THE_CAP_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(WHOLE_TICKS_IN_A_CAPPED_FRAME_AT_DOUBLE_SPEED));
        }

        [Test]
        public void Advance_WhilePaused_CountsNoTick()
        {
            _clock.Pause();

            _clock.Advance(TICK_SECONDS + TICK_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(0));
        }

        [Test]
        public void Advance_AfterResume_ContinuesFromThePartialTickBeforeThePause()
        {
            _clock.Advance(HALF_TICK_SECONDS);
            _clock.Pause();
            _clock.Advance(TICK_SECONDS);
            _clock.Resume();

            _clock.Advance(HALF_TICK_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(1));
        }

        [TestCase(-0.01)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Advance_ByAnInvalidFrameTime_Throws(double frameSeconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _clock.Advance(frameSeconds));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void SetSpeed_ToAnInvalidValue_Throws(double speed)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _clock.SetSpeed(speed));
        }

        [Test]
        public void Pause_WhenRunning_SetsIsPaused()
        {
            _clock.Pause();

            Assert.That(_clock.IsPaused, Is.True);
        }

        [Test]
        public void Resume_WhenPaused_ClearsIsPaused()
        {
            _clock.Pause();

            _clock.Resume();

            Assert.That(_clock.IsPaused, Is.False);
        }

        [Test]
        public void ElapsedSeconds_AfterASecondOfTicks_IsOneSecond()
        {
            _clock.AddTicks(TICKS_PER_SECOND);

            Assert.That(_clock.ElapsedSeconds, Is.EqualTo(1.0).Within(TOLERANCE_SECONDS));
        }

        [Test]
        public void AddTicks_WhilePaused_StillCountsTheTicks()
        {
            _clock.Pause();

            _clock.AddTicks(7);

            Assert.That(_clock.TickCount, Is.EqualTo(7));
        }

        [Test]
        public void AddTicks_WithANegativeCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _clock.AddTicks(-1));
        }

        [Test]
        public void Restore_ToASavedTickCount_SetsTheCount()
        {
            _clock.Restore(SAVED_TICK_COUNT);

            Assert.That(_clock.TickCount, Is.EqualTo(SAVED_TICK_COUNT));
        }

        [Test]
        public void Restore_WithAPartialTickPending_ForgetsThePartialTick()
        {
            _clock.Advance(HALF_TICK_SECONDS);
            _clock.Restore(SAVED_TICK_COUNT);

            _clock.Advance(HALF_TICK_SECONDS);

            Assert.That(_clock.TickCount, Is.EqualTo(SAVED_TICK_COUNT));
        }

        [Test]
        public void Restore_ToANegativeTickCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _clock.Restore(-1));
        }
    }
}
