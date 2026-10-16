using System;
using System.Threading;
using NppOmniMark.Core.Diagnostics;

namespace NppOmniMark.Core.Pipeline
{
    /// <summary>
    /// Thread-safe adaptive debouncing engine based on <see cref="System.Threading.Timer"/>.
    /// Dynamically adjusts the debounce delay window according to the active document line count,
    /// and ensures expired callbacks are executed marshaled on the main UI (STA) thread.
    /// </summary>
    public sealed class AdaptiveDebouncer : IDisposable
    {
        private readonly Timer _timer;
        private readonly SynchronizationContext _syncContext;
        private readonly object _lock = new object();

        private Action _pendingAction;
        private bool _isDisposed;

        /// <summary>
        /// Initializes a new instance of <see cref="AdaptiveDebouncer"/>.
        /// Captures the current <see cref="SynchronizationContext"/> of the calling UI thread.
        /// </summary>
        /// <param name="syncContext">Optional explicit synchronization context. If null, captures <see cref="SynchronizationContext.Current"/>.</param>
        public AdaptiveDebouncer(SynchronizationContext syncContext = null)
        {
            _syncContext = syncContext ?? SynchronizationContext.Current;
            _timer = new Timer(OnTimerExpired, null, Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>
        /// Calculates the adaptive debounce duration based on the total line count.
        /// &lt; 1,000 lines: 40 ms
        /// 1,000 - 5,000 lines: 120 ms
        /// &gt; 5,000 lines: 250 ms
        /// </summary>
        /// <param name="totalLines">Total number of lines in the document.</param>
        /// <returns>Debounce window duration in milliseconds.</returns>
        public static int CalculateDelayMilliseconds(long totalLines)
        {
            if (totalLines < 1000)
                return 40;
            if (totalLines <= 5000)
                return 120;
            return 250;
        }

        /// <summary>
        /// Schedules an action to be executed after an adaptive debounce window.
        /// Repeated calls before expiration reset the timer and replace the scheduled action.
        /// </summary>
        /// <param name="totalLines">Total line count of the document to compute the delay.</param>
        /// <param name="action">Action to execute on the main UI thread when the window elapses.</param>
        public void Debounce(long totalLines, Action action)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            lock (_lock)
            {
                if (_isDisposed)
                    return;

                _pendingAction = action;
                int delay = CalculateDelayMilliseconds(totalLines);
                _timer.Change(delay, Timeout.Infinite);
            }
        }

        /// <summary>
        /// Cancels any scheduled debounce timer without executing the pending action.
        /// </summary>
        public void Cancel()
        {
            lock (_lock)
            {
                if (_isDisposed)
                    return;

                _pendingAction = null;
                _timer.Change(Timeout.Infinite, Timeout.Infinite);
            }
        }

        private void OnTimerExpired(object state)
        {
            Action actionToExecute;

            lock (_lock)
            {
                if (_isDisposed || _pendingAction == null)
                    return;

                actionToExecute = _pendingAction;
                _pendingAction = null;
            }

            // Marshal back to the STA UI thread
            if (_syncContext != null)
            {
                _syncContext.Post(_ =>
                {
                    try
                    {
                        actionToExecute();
                    }
                    catch (Exception ex)
                    {
                        PluginLog.Error("AdaptiveDebouncer.ExecuteOnUI", ex);
                    }
                }, null);
            }
            else
            {
                // Fallback direct execution if no SynchronizationContext was captured
                try
                {
                    actionToExecute();
                }
                catch (Exception ex)
                {
                    PluginLog.Error("AdaptiveDebouncer.ExecuteDirect", ex);
                }
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            lock (_lock)
            {
                if (_isDisposed)
                    return;

                _isDisposed = true;
                _pendingAction = null;
                _timer.Change(Timeout.Infinite, Timeout.Infinite);
                _timer.Dispose();
            }
        }
    }
}
