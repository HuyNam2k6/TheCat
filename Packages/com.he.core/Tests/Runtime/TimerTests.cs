using He.Core.Timers;
using NUnit.Framework;

namespace He.Core.Tests
{
    public class TimerTests
    {
        [SetUp]
        public void SetUp() => TimerManager.ClearAll();

        [TearDown]
        public void TearDown() => TimerManager.ClearAll();

        [Test]
        public void CountdownTimer_CompletesAndFiresStopEvent()
        {
            int starts = 0;
            int stops = 0;
            using var timer = new CountdownTimer(2f);
            timer.OnTimerStart += () => starts++;
            timer.OnTimerStop += () => stops++;

            timer.Start();
            TimerManager.UpdateTimers(0.5f, 0.5f);
            Assert.That(timer.CurrentTime, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(timer.ElapsedProgress, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(timer.IsRunning, Is.True);

            TimerManager.UpdateTimers(2.0f, 2.0f);
            Assert.That(timer.IsFinished, Is.True);
            Assert.That(timer.IsRunning, Is.False);
            Assert.That(starts, Is.EqualTo(1));
            Assert.That(stops, Is.EqualTo(1));
            Assert.That(TimerManager.ActiveTimerCount, Is.EqualTo(0));
        }

        [Test]
        public void StopwatchTimer_RespectsUnscaledTimeAndPause()
        {
            using var timer = new StopwatchTimer(useUnscaledTime: true);
            timer.Start();

            TimerManager.UpdateTimers(deltaTime: 0f, unscaledDeltaTime: 1.25f);
            Assert.That(timer.CurrentTime, Is.EqualTo(1.25f).Within(0.001f));

            timer.Pause();
            TimerManager.UpdateTimers(deltaTime: 1f, unscaledDeltaTime: 1f);
            Assert.That(timer.CurrentTime, Is.EqualTo(1.25f).Within(0.001f));

            timer.Resume();
            TimerManager.UpdateTimers(deltaTime: 0f, unscaledDeltaTime: 0.75f);
            Assert.That(timer.CurrentTime, Is.EqualTo(2.0f).Within(0.001f));
        }

        [Test]
        public void FrequencyTimer_CompensatesDriftAcrossLargeDelta()
        {
            int ticks = 0;
            using var timer = new FrequencyTimer(ticksPerSecond: 4f); // every 0.25s
            timer.OnTick += () => ticks++;
            timer.Start();

            TimerManager.UpdateTimers(0.80f, 0.80f); // 3 ticks + 0.05s remainder
            Assert.That(ticks, Is.EqualTo(3));

            TimerManager.UpdateTimers(0.20f, 0.20f); // 0.05 + 0.20 = 0.25 -> 4th tick
            Assert.That(ticks, Is.EqualTo(4));
        }

        [Test]
        public void TimerManager_RegisteringNewTimerDuringCallback_IsMutationSafe()
        {
            using var first = new CountdownTimer(0.5f);
            using var chained = new CountdownTimer(1.0f);
            first.OnTimerStop += () => chained.Start();

            first.Start();
            TimerManager.UpdateTimers(0.5f, 0.5f);

            Assert.That(chained.IsRunning, Is.True);
            Assert.That(TimerManager.ActiveTimerCount, Is.EqualTo(1));

            TimerManager.UpdateTimers(0.5f, 0.5f);
            Assert.That(chained.CurrentTime, Is.EqualTo(0.5f).Within(0.001f));
        }
    }
}
