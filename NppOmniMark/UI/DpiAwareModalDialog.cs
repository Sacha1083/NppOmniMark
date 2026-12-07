using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NppOmniMark.UI
{
    /// <summary>
    /// Lightweight <see cref="IWin32Window"/> wrapper around a native HWND (such as Notepad++'s main window)
    /// so modal WinForms dialogs center properly over the host window and inherit its monitor DPI context.
    /// </summary>
    internal sealed class Win32WindowOwner : IWin32Window
    {
        public Win32WindowOwner(IntPtr handle)
        {
            Handle = handle;
        }

        public IntPtr Handle { get; }
    }

    /// <summary>
    /// Shared DPI detection, scaling, and font/layout helper utilities for WinForms plugin UI.
    /// </summary>
    internal static class UiDpiHelper
    {
        public const float BaseDpi = 96F;
        public const int WmDpiChanged = 0x02E0;

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        public static Font CreateUiFont(float pointSize, FontStyle style = FontStyle.Regular)
        {
            return new Font("Segoe UI", pointSize, style, GraphicsUnit.Point);
        }

        public static float GetDpiScaleFactor(int dpi)
        {
            return dpi > 0 ? dpi / BaseDpi : 1F;
        }

        public static int ScaleValue(int logicalPixels, float dpiScale)
        {
            return (int)Math.Ceiling(logicalPixels * dpiScale);
        }

        public static Size ScaleSize(Size logicalSize, float dpiScale)
        {
            return new Size(
                ScaleValue(logicalSize.Width, dpiScale),
                ScaleValue(logicalSize.Height, dpiScale));
        }

        public static int GetWindowDpi(IntPtr hwnd)
        {
            if (hwnd != IntPtr.Zero)
            {
                try
                {
                    uint winDpi = GetDpiForWindow(hwnd);
                    if (winDpi > 0)
                        return (int)winDpi;
                }
                catch (EntryPointNotFoundException)
                {
                    // Fallback for Windows versions prior to Windows 10 1607.
                }
                catch (DllNotFoundException)
                {
                    // Fallback if user32 export lookup fails.
                }
            }

            try
            {
                using (Graphics g = Graphics.FromHwnd(hwnd))
                {
                    if (g.DpiX > 0)
                        return (int)Math.Round(g.DpiX);
                }
            }
            catch
            {
                // Ignore handle/graphics query failures and return standard 96 DPI.
            }

            return (int)BaseDpi;
        }

        public static bool TryExtractDpiFromWmDpiChanged(IntPtr wParam, out int newDpi)
        {
            newDpi = unchecked((int)(wParam.ToInt64() & 0xFFFF));
            return newDpi >= 48 && newDpi <= 960;
        }

        public static IWin32Window CreateOwnerOrNull(IntPtr hwnd)
        {
            return hwnd != IntPtr.Zero ? new Win32WindowOwner(hwnd) : null;
        }
    }

    /// <summary>
    /// Base modal dialog providing consistent DPI scaling (even when hosted inside a native executable
    /// without an app.config), tracked font disposal, wrapping-label layout measurement, and screen clamping.
    /// </summary>
    public abstract class DpiAwareModalDialog : Form
    {
        private readonly List<Font> _ownedFonts = new List<Font>();
        private readonly List<KeyValuePair<Control, int>> _wrappingControls = new List<KeyValuePair<Control, int>>();

        private TableLayoutPanel _rootLayout;
        private Panel _scrollBody;
        private TableLayoutPanel _bodyContent;
        private Control _footerBar;
        private int _baseLogicalWidth;
        private int _baseLogicalHeight;
        private int _currentDpi = (int)UiDpiHelper.BaseDpi;
        private bool _layoutFinalized;
        private bool _isRescaling;

        /// <summary>
        /// Gets the DPI currently applied to this dialog's layout metrics.
        /// </summary>
        internal int CurrentAppliedDpi => _currentDpi;

        /// <summary>
        /// Optional monitor working area override used by unit tests to verify small-screen clamping.
        /// </summary>
        internal Rectangle? WorkAreaOverrideForTesting { get; set; }

        protected DpiAwareModalDialog()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = TrackFont(UiDpiHelper.CreateUiFont(9F));
        }

        protected Font TrackFont(Font font)
        {
            if (font != null)
                _ownedFonts.Add(font);
            return font;
        }

        /// <summary>
        /// Registers a label or wrapping control with its 96-DPI logical maximum width so it wraps
        /// gracefully across languages and rescales cleanly if DPI changes.
        /// </summary>
        protected void RegisterWrappingControl(Control control, int baseLogicalMaxWidth)
        {
            if (control == null)
                throw new ArgumentNullException(nameof(control));

            _wrappingControls.Add(new KeyValuePair<Control, int>(control, baseLogicalMaxWidth));
            control.MaximumSize = new Size(baseLogicalMaxWidth, 0);
        }

        /// <summary>
        /// Completes DPI auto-scaling from 96-DPI logical coordinates and adjusts <see cref="Form.ClientSize"/>
        /// so all controls fit cleanly without clipping.
        /// </summary>
        protected void FinalizeDpiLayout(
            TableLayoutPanel rootLayout,
            int baseLogicalWidth,
            int baseLogicalHeight,
            Panel scrollBody = null,
            TableLayoutPanel bodyContent = null,
            Control footerBar = null)
        {
            _rootLayout = rootLayout ?? throw new ArgumentNullException(nameof(rootLayout));
            _scrollBody = scrollBody;
            _bodyContent = bodyContent;
            _footerBar = footerBar;
            _baseLogicalWidth = baseLogicalWidth;
            _baseLogicalHeight = baseLogicalHeight;

            AutoScaleDimensions = new SizeF(UiDpiHelper.BaseDpi, UiDpiHelper.BaseDpi);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(baseLogicalWidth, baseLogicalHeight);

            ResumeLayout(false);
            PerformLayout();

            float appliedDpi = AutoScaleDimensions.Width > 0 ? AutoScaleDimensions.Width : UiDpiHelper.BaseDpi;
            _currentDpi = (int)Math.Round(appliedDpi);

            // Prevent WinForms from re-applying PerformAutoScale against our already-scaled bounds.
            AutoScaleMode = AutoScaleMode.None;
            _layoutFinalized = true;

            FitDialogToContent();
        }

        /// <summary>
        /// Hook for subclasses to adjust DPI-scaled column widths or controls immediately prior to layout measurement.
        /// </summary>
        protected virtual void OnBeforeMeasureContent(float dpiScale, int maxAllowedInnerWidth)
        {
        }

        /// <summary>
        /// Re-measures the root layout and expands the dialog client area if localized strings or scaled fonts
        /// require more space than the base dimensions, while clamping to the current monitor working area.
        /// </summary>
        protected void FitDialogToContent()
        {
            if (!_layoutFinalized || _rootLayout == null || _isRescaling || IsDisposed)
                return;

            _isRescaling = true;
            SuspendLayout();
            _rootLayout.SuspendLayout();
            bool rootResumed = false;
            bool formResumed = false;

            try
            {
                float dpiScale = UiDpiHelper.GetDpiScaleFactor(_currentDpi);
                int minWidth = UiDpiHelper.ScaleValue(_baseLogicalWidth, dpiScale);
                int minHeight = UiDpiHelper.ScaleValue(_baseLogicalHeight, dpiScale);

                Rectangle workArea = GetAvailableWorkArea();
                Size chromeOverhead = Size - ClientSize;
                int screenMargin = UiDpiHelper.ScaleValue(24, dpiScale);

                int maxAllowedClientWidth = Math.Max(
                    UiDpiHelper.ScaleValue(240, dpiScale),
                    workArea.Width - chromeOverhead.Width - screenMargin);
                int maxAllowedClientHeight = Math.Max(
                    UiDpiHelper.ScaleValue(200, dpiScale),
                    workArea.Height - chromeOverhead.Height - screenMargin);
                int maxAllowedInnerWidth = Math.Max(1, maxAllowedClientWidth - _rootLayout.Padding.Horizontal);

                ApplyWrappingWidths(dpiScale, extraWidth: 0);
                OnBeforeMeasureContent(dpiScale, maxAllowedInnerWidth);

                if (_scrollBody != null && _bodyContent != null && _footerBar != null)
                {
                    FitScrollableBodyLayout(
                        dpiScale,
                        minWidth,
                        minHeight,
                        maxAllowedClientWidth,
                        maxAllowedClientHeight,
                        ref rootResumed,
                        ref formResumed);
                }
                else
                {
                    FitSingleRootLayout(
                        dpiScale,
                        minWidth,
                        minHeight,
                        maxAllowedClientWidth,
                        maxAllowedClientHeight,
                        ref rootResumed,
                        ref formResumed);
                }

                if (Visible)
                {
                    ClampLocationToWorkArea(workArea);
                }
            }
            finally
            {
                if (!rootResumed)
                    _rootLayout.ResumeLayout(false);
                if (!formResumed)
                    ResumeLayout(false);

                _isRescaling = false;
            }
        }

        private void FitSingleRootLayout(
            float dpiScale,
            int minWidth,
            int minHeight,
            int maxAllowedClientWidth,
            int maxAllowedClientHeight,
            ref bool rootResumed,
            ref bool formResumed)
        {
            Size naturalSize = _rootLayout.GetPreferredSize(Size.Empty);
            int targetWidth = Math.Min(maxAllowedClientWidth, Math.Max(minWidth, naturalSize.Width));

            int extraWidth = targetWidth - minWidth;
            if (extraWidth != 0)
            {
                ApplyWrappingWidths(dpiScale, extraWidth);
            }

            ClientSize = new Size(targetWidth, Math.Max(minHeight, naturalSize.Height));
            _rootLayout.ResumeLayout(true);
            rootResumed = true;
            ResumeLayout(true);
            formResumed = true;
            PerformLayout();

            Size constrainedSize = _rootLayout.GetPreferredSize(new Size(targetWidth, 0));
            int finalWidth = Math.Min(maxAllowedClientWidth, Math.Max(targetWidth, constrainedSize.Width));
            int targetHeight = Math.Max(minHeight, constrainedSize.Height);

            if (targetHeight > maxAllowedClientHeight)
            {
                targetHeight = maxAllowedClientHeight;
                _rootLayout.AutoScroll = true;
                finalWidth = Math.Min(maxAllowedClientWidth, finalWidth + SystemInformation.VerticalScrollBarWidth);
            }
            else
            {
                _rootLayout.AutoScroll = false;
            }

            if (ClientSize.Width != finalWidth || ClientSize.Height != targetHeight)
            {
                ClientSize = new Size(finalWidth, targetHeight);
                PerformLayout();
            }
        }

        private void FitScrollableBodyLayout(
            float dpiScale,
            int minWidth,
            int minHeight,
            int maxAllowedClientWidth,
            int maxAllowedClientHeight,
            ref bool rootResumed,
            ref bool formResumed)
        {
            _bodyContent.Dock = DockStyle.Top;
            Size bodyPref = _bodyContent.GetPreferredSize(Size.Empty);
            Size footerPref = _footerBar.GetPreferredSize(Size.Empty);

            int naturalWidth = _rootLayout.Padding.Horizontal + Math.Max(bodyPref.Width, footerPref.Width);
            int targetWidth = Math.Min(maxAllowedClientWidth, Math.Max(minWidth, naturalWidth));

            int extraWidth = targetWidth - minWidth;
            if (extraWidth != 0)
            {
                ApplyWrappingWidths(dpiScale, extraWidth);
            }

            int initialInnerWidth = Math.Max(1, targetWidth - _rootLayout.Padding.Horizontal);
            Size bodyInitial = _bodyContent.GetPreferredSize(new Size(initialInnerWidth, 0));
            Size footerInitial = _footerBar.GetPreferredSize(new Size(initialInnerWidth, 0));
            int initialHeight = _rootLayout.Padding.Vertical + bodyInitial.Height + _footerBar.Margin.Vertical + footerInitial.Height;

            ClientSize = new Size(targetWidth, Math.Max(minHeight, initialHeight));
            _rootLayout.ResumeLayout(true);
            rootResumed = true;
            ResumeLayout(true);
            formResumed = true;
            PerformLayout();

            Size bodyConstrained = _bodyContent.GetPreferredSize(new Size(initialInnerWidth, 0));
            Size footerConstrained = _footerBar.GetPreferredSize(new Size(initialInnerWidth, 0));

            int finalWidth = Math.Min(
                maxAllowedClientWidth,
                Math.Max(targetWidth, _rootLayout.Padding.Horizontal + Math.Max(bodyConstrained.Width, footerConstrained.Width)));
            int finalInnerWidth = Math.Max(1, finalWidth - _rootLayout.Padding.Horizontal);

            if (finalInnerWidth != initialInnerWidth)
            {
                bodyConstrained = _bodyContent.GetPreferredSize(new Size(finalInnerWidth, 0));
                footerConstrained = _footerBar.GetPreferredSize(new Size(finalInnerWidth, 0));
            }

            int totalDesiredHeight = _rootLayout.Padding.Vertical + bodyConstrained.Height + _footerBar.Margin.Vertical + footerConstrained.Height;
            int finalHeight = Math.Max(minHeight, totalDesiredHeight);

            bool needsVerticalScroll = finalHeight > maxAllowedClientHeight;
            if (needsVerticalScroll)
            {
                finalHeight = maxAllowedClientHeight;
                if (bodyConstrained.Width <= finalInnerWidth)
                {
                    finalWidth = Math.Min(maxAllowedClientWidth, finalWidth + SystemInformation.VerticalScrollBarWidth);
                    finalInnerWidth = Math.Max(1, finalWidth - _rootLayout.Padding.Horizontal);
                }
            }

            int availableBodyWidth = Math.Max(1, finalInnerWidth - (needsVerticalScroll ? SystemInformation.VerticalScrollBarWidth : 0));
            bool needsHorizontalScroll = bodyConstrained.Width > availableBodyWidth;

            _scrollBody.AutoScroll = needsVerticalScroll || needsHorizontalScroll;
            if (needsHorizontalScroll)
            {
                _bodyContent.Dock = DockStyle.None;
                _bodyContent.Location = Point.Empty;
            }
            else
            {
                _bodyContent.Dock = DockStyle.Top;
            }

            if (ClientSize.Width != finalWidth || ClientSize.Height != finalHeight)
            {
                ClientSize = new Size(finalWidth, finalHeight);
            }

            PerformLayout();
        }

        /// <summary>
        /// Applies a new target DPI to this dialog (used on Per-Monitor DPI hosts and in unit tests).
        /// </summary>
        internal void ApplyTargetDpi(int targetDpi, bool scalePointFontsForTest = false)
        {
            if (targetDpi <= 0 || targetDpi == _currentDpi || _isRescaling || IsDisposed)
                return;

            float factor = (float)targetDpi / _currentDpi;
            _isRescaling = true;
            SuspendLayout();
            try
            {
                Scale(new SizeF(factor, factor));
                if (scalePointFontsForTest)
                {
                    ScaleControlFontsRecursively(this, factor);
                }

                _currentDpi = targetDpi;
            }
            finally
            {
                ResumeLayout(true);
                _isRescaling = false;
            }

            FitDialogToContent();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            if (_layoutFinalized)
            {
                int windowDpi = UiDpiHelper.GetWindowDpi(Handle);
                if (windowDpi != _currentDpi)
                {
                    ApplyTargetDpi(windowDpi);
                }
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (_layoutFinalized)
            {
                int windowDpi = IsHandleCreated ? UiDpiHelper.GetWindowDpi(Handle) : _currentDpi;
                if (windowDpi != _currentDpi)
                {
                    ApplyTargetDpi(windowDpi);
                }
                else
                {
                    FitDialogToContent();
                }

                if (StartPosition == FormStartPosition.CenterParent)
                {
                    CenterToParent();
                }

                ClampLocationToWorkArea(GetAvailableWorkArea());
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == UiDpiHelper.WmDpiChanged &&
                _layoutFinalized &&
                UiDpiHelper.TryExtractDpiFromWmDpiChanged(m.WParam, out int newDpi) &&
                newDpi != _currentDpi)
            {
                ApplyTargetDpi(newDpi);
            }
        }

        private void ApplyWrappingWidths(float dpiScale, int extraWidth)
        {
            int minWrapWidth = UiDpiHelper.ScaleValue(120, dpiScale);
            for (int i = 0; i < _wrappingControls.Count; i++)
            {
                KeyValuePair<Control, int> entry = _wrappingControls[i];
                int scaledMaxWidth = UiDpiHelper.ScaleValue(entry.Value, dpiScale) + extraWidth;
                entry.Key.MaximumSize = new Size(Math.Max(minWrapWidth, scaledMaxWidth), 0);
            }
        }

        private Rectangle GetAvailableWorkArea()
        {
            if (WorkAreaOverrideForTesting.HasValue)
                return WorkAreaOverrideForTesting.Value;

            if (Owner != null && !Owner.IsDisposed)
                return Screen.FromControl(Owner).WorkingArea;

            if (IsHandleCreated)
                return Screen.FromHandle(Handle).WorkingArea;

            return Screen.FromControl(this).WorkingArea;
        }

        private void ClampLocationToWorkArea(Rectangle workArea)
        {
            if (workArea.Width <= 0 || workArea.Height <= 0)
                return;

            int left = Left;
            int top = Top;

            if (left + Width > workArea.Right)
                left = workArea.Right - Width;
            if (left < workArea.Left)
                left = workArea.Left;

            if (top + Height > workArea.Bottom)
                top = workArea.Bottom - Height;
            if (top < workArea.Top)
                top = workArea.Top;

            if (left != Left || top != Top)
                Location = new Point(left, top);
        }

        private void ScaleControlFontsRecursively(Control root, float factor)
        {
            var controlsWithExplicitFont = new List<KeyValuePair<Control, Font>>();
            CollectExplicitFonts(root, parentFont: null, controlsWithExplicitFont);

            var scaledFontCache = new Dictionary<Font, Font>();
            for (int i = 0; i < controlsWithExplicitFont.Count; i++)
            {
                Control ctrl = controlsWithExplicitFont[i].Key;
                Font origFont = controlsWithExplicitFont[i].Value;

                if (!scaledFontCache.TryGetValue(origFont, out Font scaledFont))
                {
                    scaledFont = TrackFont(new Font(
                        origFont.FontFamily,
                        origFont.Size * factor,
                        origFont.Style,
                        origFont.Unit));
                    scaledFontCache[origFont] = scaledFont;
                }

                ctrl.Font = scaledFont;
            }
        }

        private static void CollectExplicitFonts(
            Control control,
            Font parentFont,
            List<KeyValuePair<Control, Font>> results)
        {
            Font ownFont = control.Font;
            if (ownFont != null && (parentFont == null || !ReferenceEquals(ownFont, parentFont)))
            {
                results.Add(new KeyValuePair<Control, Font>(control, ownFont));
            }

            foreach (Control child in control.Controls)
            {
                CollectExplicitFonts(child, ownFont, results);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                for (int i = 0; i < _ownedFonts.Count; i++)
                {
                    _ownedFonts[i].Dispose();
                }
                _ownedFonts.Clear();
            }

            base.Dispose(disposing);
        }
    }
}
