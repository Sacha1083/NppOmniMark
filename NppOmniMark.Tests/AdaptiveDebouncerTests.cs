using System;
using System.Threading;
using NppOmniMark.Core.Pipeline;

namespace NppOmniMark.Tests
{
    /// <summary>
    /// Unit tests verifying <see cref="AdaptiveDebouncer"/> latency tier calculation (40ms / 120ms / 250ms),
    /// high-frequency keystroke burst coalescing, and deterministic cancellation.
    /// </summary>
    public static class AdaptiveDebouncerTests
    {
        /// <summary>
        /// Verifies the adaptive delay thresholds (40 ms, 120 ms, 250 ms) based on document line count.
        /// </summary>
        public static void CalculatesAdaptiveLatencyThresholds()
        {
            // < 1,000 lines -> 40 ms
            TestAssert.AreEqual(40, AdaptiveDebouncer.CalculateDelayMilliseconds(0), "0 lines");
            TestAssert.AreEqual(40, AdaptiveDebouncer.CalculateDelayMilliseconds(1), "1 line");
            TestAssert.AreEqual(40, AdaptiveDebouncer.CalculateDelayMilliseconds(999), "999 lines");

            // 1,000 - 5,000 lines -> 120 ms
            TestAssert.AreEqual(120, AdaptiveDebouncer.CalculateDelayMilliseconds(1000), "1,000 lines");
            TestAssert.AreEqual(120, AdaptiveDebouncer.CalculateDelayMilliseconds(2500), "2,500 lines");
            TestAssert.AreEqual(120, AdaptiveDebouncer.CalculateDelayMilliseconds(5000), "5,000 lines");

            // > 5,000 lines -> 250 ms
            TestAssert.AreEqual(250, AdaptiveDebouncer.CalculateDelayMilliseconds(5001), "5,001 lines");
            TestAssert.AreEqual(250, AdaptiveDebouncer.CalculateDelayMilliseconds(50000), "50,000 lines");
        }

        /// <summary>
        /// Verifies that a rapid burst of Debounce calls coalesces into a single invocation of the latest action.
        /// </summary>
        public static void CoalescesRapidEventBurstsIntoSingleExecution()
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

                bool signaled = completedSignal.Wait(TimeSpan.FromMilliseconds(1500));
                TestAssert.IsTrue(signaled, "Debounced callback should execute within timeout");

                // Allow brief margin to ensure no trailing callbacks fire
                Thread.Sleep(60);

                TestAssert.AreEqual(1, Volatile.Read(ref invocationCount), "Burst of 15 calls must coalesce into 1 execution");
                TestAssert.AreEqual(15, Volatile.Read(ref lastObservedValue), "Only the final scheduled callback should run");
            }
        }

        /// <summary>
        /// Verifies that Cancel() prevents a pending debounced callback from firing.
        /// </summary>
        public static void CancelPreventsPendingExecution()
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

                TestAssert.AreEqual(0, Volatile.Read(ref invocationCount), "Cancelled debounce must not execute");
            }
        }
    }
}
