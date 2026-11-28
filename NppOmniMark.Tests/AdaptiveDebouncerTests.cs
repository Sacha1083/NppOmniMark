using System;
using System.Threading;
using NppOmniMark.Core.Pipeline;
using Xunit;

namespace NppOmniMark.Tests
{
    public sealed class AdaptiveDebouncerTests
    {
        [Theory]
        [InlineData(0, 40)]
        [InlineData(1, 40)]
        [InlineData(999, 40)]
        [InlineData(1000, 120)]
        [InlineData(2500, 120)]
        [InlineData(5000, 120)]
        [InlineData(5001, 250)]
        [InlineData(50000, 250)]
        public void CalculatesAdaptiveLatencyThresholds(long lineCount, int expectedDelayMs)
        {
            Assert.Equal(expectedDelayMs, AdaptiveDebouncer.CalculateDelayMilliseconds(lineCount));
        }

        [Fact]
        public void CoalescesRapidEventBurstsIntoSingleExecution()
        {
            int invocationCount = 0;
            int lastObservedValue = -1;
            using (var completedSignal = new ManualResetEventSlim(false))
            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            {
                for (int i = 1; i <= 15; i++)
                {
                    int captured = i;
                    debouncer.Debounce(totalLines: 200, action: () =>
                    {
                        Interlocked.Increment(ref invocationCount);
                        Volatile.Write(ref lastObservedValue, captured);
                        completedSignal.Set();
                    });
                }

                Assert.True(completedSignal.Wait(TimeSpan.FromMilliseconds(1500)));
                Thread.Sleep(60);

                Assert.Equal(1, Volatile.Read(ref invocationCount));
                Assert.Equal(15, Volatile.Read(ref lastObservedValue));
            }
        }

        [Fact]
        public void CancelPreventsPendingExecution()
        {
            int invocationCount = 0;
            using (var debouncer = new AdaptiveDebouncer(syncContext: null))
            {
                debouncer.Debounce(totalLines: 100, action: () =>
                {
                    Interlocked.Increment(ref invocationCount);
                });

                debouncer.Cancel();
                Thread.Sleep(100);

                Assert.Equal(0, Volatile.Read(ref invocationCount));
            }
        }
    }
}
