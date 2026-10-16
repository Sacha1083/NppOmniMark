using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace NppOmniMark.Tests
{
    /// <summary>
    /// Self-contained console test runner for <c>NppOmniMark.Tests</c>.
    /// Executes all host unit tests and returns exit code 0 on 100% pass, or 1 on failure.
    /// </summary>
    internal static class Program
    {
        private sealed class TestCase
        {
            public TestCase(string suite, string name, Action execute)
            {
                Suite = suite;
                Name = name;
                Execute = execute;
            }

            public string Suite { get; }
            public string Name { get; }
            public Action Execute { get; }
        }

        private static int Main()
        {
            var tests = new List<TestCase>
            {
                // 1. FastJsonSerializerTests
                new TestCase(nameof(FastJsonSerializerTests), nameof(FastJsonSerializerTests.RoundTripAllIpcContracts), FastJsonSerializerTests.RoundTripAllIpcContracts),
                new TestCase(nameof(FastJsonSerializerTests), nameof(FastJsonSerializerTests.ExtremeCharacterEscapingRoundTrip), FastJsonSerializerTests.ExtremeCharacterEscapingRoundTrip),
                new TestCase(nameof(FastJsonSerializerTests), nameof(FastJsonSerializerTests.MassiveMarkdownPayloadOverOneMegabyte), FastJsonSerializerTests.MassiveMarkdownPayloadOverOneMegabyte),
                new TestCase(nameof(FastJsonSerializerTests), nameof(FastJsonSerializerTests.RejectsMalformedJsonSafely), FastJsonSerializerTests.RejectsMalformedJsonSafely),

                // 2. RgbColorAndThemeTests
                new TestCase(nameof(RgbColorAndThemeTests), nameof(RgbColorAndThemeTests.ConvertsWin32ColorRefToRgbAndHex), RgbColorAndThemeTests.ConvertsWin32ColorRefToRgbAndHex),
                new TestCase(nameof(RgbColorAndThemeTests), nameof(RgbColorAndThemeTests.ComputesRelativeLuminanceAndEquality), RgbColorAndThemeTests.ComputesRelativeLuminanceAndEquality),
                new TestCase(nameof(RgbColorAndThemeTests), nameof(RgbColorAndThemeTests.PersistsAndRestoresPluginSettings), RgbColorAndThemeTests.PersistsAndRestoresPluginSettings),

                // 3. AdaptiveDebouncerTests
                new TestCase(nameof(AdaptiveDebouncerTests), nameof(AdaptiveDebouncerTests.CalculatesAdaptiveLatencyThresholds), AdaptiveDebouncerTests.CalculatesAdaptiveLatencyThresholds),
                new TestCase(nameof(AdaptiveDebouncerTests), nameof(AdaptiveDebouncerTests.CoalescesRapidEventBurstsIntoSingleExecution), AdaptiveDebouncerTests.CoalescesRapidEventBurstsIntoSingleExecution),
                new TestCase(nameof(AdaptiveDebouncerTests), nameof(AdaptiveDebouncerTests.CancelPreventsPendingExecution), AdaptiveDebouncerTests.CancelPreventsPendingExecution),

                // 4. PreviewCoordinatorTests
                new TestCase(nameof(PreviewCoordinatorTests), nameof(PreviewCoordinatorTests.ZeroCpuGuaranteeWhenPreviewIsHidden), PreviewCoordinatorTests.ZeroCpuGuaranteeWhenPreviewIsHidden),
                new TestCase(nameof(PreviewCoordinatorTests), nameof(PreviewCoordinatorTests.DispatchesMarkdownRenderWhenVisibleAndReady), PreviewCoordinatorTests.DispatchesMarkdownRenderWhenVisibleAndReady),
                new TestCase(nameof(PreviewCoordinatorTests), nameof(PreviewCoordinatorTests.AntiReboundGuardPreventsBidirectionalScrollLoops), PreviewCoordinatorTests.AntiReboundGuardPreventsBidirectionalScrollLoops)
            };

            Console.WriteLine("========================================================================");
            Console.WriteLine(" NppOmniMark Host Unit Test Suite (.NET Framework 4.8)");
            Console.WriteLine("========================================================================");

            int passed = 0;
            int failed = 0;
            var totalStopwatch = Stopwatch.StartNew();

            foreach (TestCase test in tests)
            {
                var sw = Stopwatch.StartNew();
                try
                {
                    test.Execute();
                    sw.Stop();
                    passed++;
                    Console.WriteLine(" [PASS] {0}.{1} ({2} ms)", test.Suite, test.Name, sw.ElapsedMilliseconds);
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    failed++;
                    Console.WriteLine(" [FAIL] {0}.{1} ({2} ms)", test.Suite, test.Name, sw.ElapsedMilliseconds);
                    Console.WriteLine("        Reason: {0}", ex.Message);
                }
            }

            totalStopwatch.Stop();
            Console.WriteLine("------------------------------------------------------------------------");
            Console.WriteLine(" Summary: {0} passed, {1} failed, {2} total ({3} ms)",
                passed, failed, tests.Count, totalStopwatch.ElapsedMilliseconds);
            Console.WriteLine("========================================================================");

            return failed == 0 ? 0 : 1;
        }
    }
}
