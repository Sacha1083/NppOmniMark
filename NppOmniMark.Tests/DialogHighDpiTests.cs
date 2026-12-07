using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using NppOmniMark.Core.Abstractions;
using NppOmniMark.Core.Configuration;
using NppOmniMark.Core.Models;
using NppOmniMark.UI;
using Xunit;

namespace NppOmniMark.Tests
{
    public sealed class DialogHighDpiTests
    {
        private static readonly AppLanguage[] ExplicitLanguages =
        {
            AppLanguage.Spanish,
            AppLanguage.English,
            AppLanguage.Valencian,
            AppLanguage.French,
            AppLanguage.German,
            AppLanguage.Catalan,
            AppLanguage.Italian,
            AppLanguage.Portuguese,
            AppLanguage.SimplifiedChinese,
            AppLanguage.Russian,
            AppLanguage.Japanese,
            AppLanguage.Korean
        };

        private static readonly int[] TestDpis = { 96, 120, 144, 168, 192 };

        private sealed class StubEditorGateway : IEditorGateway
        {
            public IntPtr GetCurrentScintilla() => IntPtr.Zero;
            public string ReadDocumentText() => string.Empty;
            public string ReadDocumentText(int maxBytes, out bool isTruncated)
            {
                isTruncated = false;
                return string.Empty;
            }

            public DocumentMetadata GetCurrentDocumentMetadata() => new DocumentMetadata(
                IntPtr.Zero,
                string.Empty,
                string.Empty,
                0,
                0,
                1,
                1);

            public string GetPluginsConfigDirectory() => Path.GetTempPath();

            public EditorTheme GetCurrentEditorTheme() => new EditorTheme(
                isDarkMode: true,
                editorBackground: new RgbColor(30, 30, 30),
                editorForeground: new RgbColor(212, 212, 212),
                panelBackground: new RgbColor(37, 37, 38),
                accent: new RgbColor(55, 148, 255),
                border: new RgbColor(60, 60, 60),
                mutedText: new RgbColor(133, 133, 133));

            public void ScrollToDocumentLine(long logicalLine)
            {
            }
        }

        [Fact]
        public void SettingsDialog_ScalesAndFitsAllControls_AcrossAllLocalesAndDpis()
        {
            foreach (int dpi in TestDpis)
            {
                foreach (AppLanguage lang in ExplicitLanguages)
                {
                    var settings = new PluginSettings { Language = lang };
                    using (var dialog = new SettingsDialog(settings))
                    {
                        PrepareDialogAtDpi(dialog, dpi);
                        AssertScalesAtLeastProportionally(dialog, dpi, baseLogicalWidth: 490, baseLogicalHeight: 415, lang.ToString());
                        AssertNoControlClippingOrOverflow(dialog, $"SettingsDialog/{lang}@{dpi}");
                    }
                }
            }
        }

        [Fact]
        public void AboutDialog_ScalesAndFitsAllControls_AcrossAllLocalesAndDpis()
        {
            foreach (int dpi in TestDpis)
            {
                foreach (AppLanguage lang in ExplicitLanguages)
                {
                    var settings = new PluginSettings { Language = lang };
                    using (var dialog = new AboutDialog(settings))
                    {
                        PrepareDialogAtDpi(dialog, dpi);
                        AssertScalesAtLeastProportionally(dialog, dpi, baseLogicalWidth: 476, baseLogicalHeight: 285, lang.ToString());
                        AssertNoControlClippingOrOverflow(dialog, $"AboutDialog/{lang}@{dpi}");
                    }
                }
            }
        }

        [Fact]
        public void PdfExportOptionsDialog_ScalesAndFitsAllControls_AcrossAllLocalesAndDpis()
        {
            foreach (int dpi in TestDpis)
            {
                foreach (AppLanguage lang in ExplicitLanguages)
                {
                    var settings = new PluginSettings { Language = lang };
                    using (var dialog = new PdfExportOptionsDialog(settings))
                    {
                        PrepareDialogAtDpi(dialog, dpi);
                        AssertScalesAtLeastProportionally(dialog, dpi, baseLogicalWidth: 490, baseLogicalHeight: 435, lang.ToString());
                        AssertNoControlClippingOrOverflow(dialog, $"PdfExportOptionsDialog/{lang}@{dpi}");
                    }
                }
            }
        }

        [Fact]
        public void SettingsDialog_DynamicLanguageSwitchAt150PercentDpi_KeepsAllControlsUnclipped()
        {
            var settings = new PluginSettings { Language = AppLanguage.English };
            using (var dialog = new SettingsDialog(settings))
            {
                PrepareDialogAtDpi(dialog, targetDpi: 144);

                FieldInfo comboField = typeof(SettingsDialog).GetField(
                    "_languageCombo",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.NotNull(comboField);

                var combo = comboField.GetValue(dialog) as ComboBox;
                Assert.NotNull(combo);

                for (int i = 0; i < combo.Items.Count; i++)
                {
                    combo.SelectedIndex = i;
                    dialog.PerformLayout();
                    AssertNoControlClippingOrOverflow(dialog, $"SettingsDialog/SwitchIndex={i}@144");
                }
            }
        }

        [Fact]
        public void Dialogs_OnSmall1024x728WorkAreaAt192Dpi_ClampToScreenAndKeepButtonsUnclipped()
        {
            var smallWorkArea = new Rectangle(0, 0, 1024, 728);

            foreach (AppLanguage lang in ExplicitLanguages)
            {
                var settings = new PluginSettings { Language = lang };

                using (var settingsDialog = new SettingsDialog(settings))
                {
                    settingsDialog.WorkAreaOverrideForTesting = smallWorkArea;
                    PrepareDialogAtDpi(settingsDialog, targetDpi: 192);
                    Assert.True(settingsDialog.Size.Width <= smallWorkArea.Width);
                    Assert.True(settingsDialog.Size.Height <= smallWorkArea.Height);
                    AssertScalesAtLeastProportionally(settingsDialog, 192, 490, 415, $"SettingsSmall/{lang}");
                    AssertNoControlClippingOrOverflow(settingsDialog, $"SettingsSmall/{lang}@192");
                }

                using (var aboutDialog = new AboutDialog(settings))
                {
                    aboutDialog.WorkAreaOverrideForTesting = smallWorkArea;
                    PrepareDialogAtDpi(aboutDialog, targetDpi: 192);
                    Assert.True(aboutDialog.Size.Width <= smallWorkArea.Width);
                    Assert.True(aboutDialog.Size.Height <= smallWorkArea.Height);
                    AssertScalesAtLeastProportionally(aboutDialog, 192, 476, 285, $"AboutSmall/{lang}");
                    AssertNoControlClippingOrOverflow(aboutDialog, $"AboutSmall/{lang}@192");
                }

                using (var pdfDialog = new PdfExportOptionsDialog(settings))
                {
                    pdfDialog.WorkAreaOverrideForTesting = smallWorkArea;
                    PrepareDialogAtDpi(pdfDialog, targetDpi: 192);
                    Assert.True(pdfDialog.Size.Width <= smallWorkArea.Width);
                    Assert.True(pdfDialog.Size.Height <= smallWorkArea.Height);
                    AssertScalesAtLeastProportionally(pdfDialog, 192, 490, 435, $"PdfSmall/{lang}");
                    AssertNoControlClippingOrOverflow(pdfDialog, $"PdfSmall/{lang}@192");
                }
            }
        }

        [Fact]
        public void PreviewDockingForm_ConfiguresDpiAutoScaleAndWrapsSplashInNarrowPane()
        {
            var settings = new PluginSettings { Language = AppLanguage.German };
            using (var form = new PreviewDockingForm(new StubEditorGateway(), settings))
            {
                Assert.Equal(AutoScaleMode.Dpi, form.AutoScaleMode);

                form.Size = new Size(200, 400);
                form.CreateControl();
                form.PerformLayout();

                AssertNoControlClippingOrOverflow(form, "PreviewDockingForm/VeryNarrow");

                form.Size = new Size(260, 400);
                form.PerformLayout();
                AssertNoControlClippingOrOverflow(form, "PreviewDockingForm/Narrow");

                form.Size = new Size(600, 700);
                form.PerformLayout();
                AssertNoControlClippingOrOverflow(form, "PreviewDockingForm/Wide");
            }
        }

        private static void PrepareDialogAtDpi(DpiAwareModalDialog dialog, int targetDpi)
        {
            dialog.CreateControl();
            if (dialog.CurrentAppliedDpi != targetDpi)
            {
                dialog.ApplyTargetDpi(targetDpi, scalePointFontsForTest: true);
            }
            dialog.PerformLayout();
            Assert.Equal(targetDpi, dialog.CurrentAppliedDpi);
        }

        private static void AssertScalesAtLeastProportionally(
            DpiAwareModalDialog dialog,
            int dpi,
            int baseLogicalWidth,
            int baseLogicalHeight,
            string context)
        {
            Rectangle workArea = dialog.WorkAreaOverrideForTesting ?? Screen.FromControl(dialog).WorkingArea;
            Size chrome = dialog.Size - dialog.ClientSize;
            float scale = UiDpiHelper.GetDpiScaleFactor(dpi);
            int screenMargin = UiDpiHelper.ScaleValue(24, scale);

            int maxAllowedWidth = Math.Max(UiDpiHelper.ScaleValue(240, scale), workArea.Width - chrome.Width - screenMargin);
            int maxAllowedHeight = Math.Max(UiDpiHelper.ScaleValue(200, scale), workArea.Height - chrome.Height - screenMargin);

            int expectedMinWidth = Math.Min(maxAllowedWidth, (int)Math.Floor(baseLogicalWidth * scale));
            int expectedMinHeight = Math.Min(maxAllowedHeight, (int)Math.Floor(baseLogicalHeight * scale));

            Assert.True(
                dialog.ClientSize.Width >= expectedMinWidth - 2,
                $"{context}@{dpi}: Expected ClientSize.Width >= {expectedMinWidth - 2}, actual {dialog.ClientSize.Width}");
            Assert.True(
                dialog.ClientSize.Height >= expectedMinHeight - 2,
                $"{context}@{dpi}: Expected ClientSize.Height >= {expectedMinHeight - 2}, actual {dialog.ClientSize.Height}");
        }

        private static void AssertNoControlClippingOrOverflow(Control root, string context)
        {
            var queue = new Queue<Control>();
            queue.Enqueue(root);

            while (queue.Count > 0)
            {
                Control parent = queue.Dequeue();
                bool isScrollViewport = parent is ScrollableControl scrollable && scrollable.AutoScroll;

                foreach (Control child in parent.Controls)
                {
                    if (!child.Visible)
                        continue;

                    if (!isScrollViewport)
                    {
                        Assert.True(
                            child.Right <= parent.ClientSize.Width + 1,
                            $"{context}: {child.GetType().Name} ('{child.Text}') Right={child.Right} exceeds parent ClientSize.Width={parent.ClientSize.Width}");

                        Assert.True(
                            child.Bottom <= parent.ClientSize.Height + 1,
                            $"{context}: {child.GetType().Name} ('{child.Text}') Bottom={child.Bottom} exceeds parent ClientSize.Height={parent.ClientSize.Height}");
                    }

                    if (child is CheckBox || child is Button)
                    {
                        Size prefNoWrap = child.GetPreferredSize(Size.Empty);
                        Assert.True(
                            child.Width + 1 >= prefNoWrap.Width,
                            $"{context}: {child.GetType().Name} ('{child.Text}') Width={child.Width} < PreferredWidth={prefNoWrap.Width}");
                    }

                    if (child is Label || child is LinkLabel)
                    {
                        Size pref = child.GetPreferredSize(new Size(child.Width, 0));
                        Assert.True(
                            child.Height + 1 >= pref.Height,
                            $"{context}: {child.GetType().Name} ('{child.Text}') Height={child.Height} < PreferredHeight={pref.Height}");
                    }

                    if (child.HasChildren)
                    {
                        queue.Enqueue(child);
                    }
                }
            }
        }
    }
}
