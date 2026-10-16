using System;
using System.Collections.Generic;

namespace NppOmniMark.Tests
{
    /// <summary>
    /// Exception thrown when a unit test assertion fails.
    /// </summary>
    public sealed class TestAssertionException : Exception
    {
        /// <summary>Initializes a new instance of <see cref="TestAssertionException"/>.</summary>
        public TestAssertionException(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// Lightweight, dependency-free assertion helper for the <c>NppOmniMark.Tests</c> harness.
    /// </summary>
    public static class TestAssert
    {
        /// <summary>Asserts that the specified condition is true.</summary>
        public static void IsTrue(bool condition, string message = "Expected condition to be true, but was false.")
        {
            if (!condition)
                throw new TestAssertionException(message);
        }

        /// <summary>Asserts that the specified condition is false.</summary>
        public static void IsFalse(bool condition, string message = "Expected condition to be false, but was true.")
        {
            if (condition)
                throw new TestAssertionException(message);
        }

        /// <summary>Asserts that two values are equal using the default equality comparer.</summary>
        public static void AreEqual<T>(T expected, T actual, string context = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                string prefix = string.IsNullOrEmpty(context) ? string.Empty : context + ": ";
                throw new TestAssertionException(
                    string.Format("{0}Expected <{1}>, but actual was <{2}>.", prefix, expected, actual));
            }
        }

        /// <summary>Asserts that two double-precision values are equal within a tolerance.</summary>
        public static void AreApproximatelyEqual(double expected, double actual, double tolerance = 0.001, string context = null)
        {
            if (Math.Abs(expected - actual) > tolerance)
            {
                string prefix = string.IsNullOrEmpty(context) ? string.Empty : context + ": ";
                throw new TestAssertionException(
                    string.Format("{0}Expected <{1}> (+/- {2}), but actual was <{3}>.", prefix, expected, tolerance, actual));
            }
        }

        /// <summary>Asserts that an object reference is not null.</summary>
        public static void IsNotNull(object value, string message = "Expected non-null reference, but was null.")
        {
            if (value == null)
                throw new TestAssertionException(message);
        }

        /// <summary>Asserts that executing an action throws an exception of type <typeparamref name="TException"/>.</summary>
        public static void Throws<TException>(Action action, string message = null) where TException : Exception
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            try
            {
                action();
            }
            catch (TException)
            {
                return;
            }
            catch (Exception ex)
            {
                throw new TestAssertionException(
                    string.Format("Expected exception of type {0}, but {1} was thrown instead.",
                        typeof(TException).Name, ex.GetType().Name));
            }

            throw new TestAssertionException(
                message ?? string.Format("Expected exception of type {0}, but no exception was thrown.", typeof(TException).Name));
        }
    }
}
