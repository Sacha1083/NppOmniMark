using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NppOmniMark.Core.Configuration;

namespace NppOmniMark.UI
{
    /// <summary>
    /// Modal dialog allowing the user to configure PDF page format, margins, and appearance options.
    /// </summary>
    public sealed class PdfExportOptionsDialog : Form
    {
        private readonly PluginSettings _settings;
        private readonly List<Font> _ownedFonts = new List<Font>();
        private readonly ComboBox _pageSizeCombo;
        private readonly ComboBox _orientationCombo;
        private readonly ComboBox _marginPresetCombo;
        private readonly NumericUpDown _marginTopInput;
        private readonly NumericUpDown _marginBottomInput;
        private readonly NumericUpDown _marginLeftInput;
        private readonly NumericUpDown _marginRightInput;
        private readonly CheckBox _printBackgroundsCheck;
        private readonly CheckBox _printHeaderFooterCheck;
        private bool _suppressMarginPresetSync;

        /// <summary>
        /// Gets a value indicating whether the user requested to open Chromium's interactive print preview dialog
        /// instead of direct file export.
        /// </summary>
        public bool OpenBrowserPrintPreviewRequested { get; private set; }

        /// <summary>
        /// Initializes a new instance of <see cref="PdfExportOptionsDialog"/> populated from <paramref name="settings"/>.
        /// </summary>
        /// <param name="settings">Plugin settings instance to read defaults from and persist updates into.</param>
        public PdfExportOptionsDialog(PluginSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            LocalizedStrings strings = Localization.Get(_settings.Language);

            Text = strings.PdfDialogTitle;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = TrackFont(new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point));
            ClientSize = new Size(440, 440);

            var rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                ColumnCount = 1,
                RowCount = 4,
                AutoSize = false
            };
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // 1. Page Format & Orientation Group
            var pageGroup = new GroupBox
            {
                Text = strings.PdfPageFormatGroup,
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(10, 8, 10, 10),
                Margin = new Padding(0, 0, 0, 10)
            };

            var pageGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 2
            };
            pageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
            pageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            pageGrid.Controls.Add(CreateFieldLabel(strings.PdfPaperSizeLabel), 0, 0);
            _pageSizeCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 3, 0, 6)
            };
            _pageSizeCombo.Items.AddRange(new object[]
            {
                strings.PdfPaperSizeA4,
                strings.PdfPaperSizeLetter,
                strings.PdfPaperSizeLegal,
                strings.PdfPaperSizeA3,
                strings.PdfPaperSizeA5
            });
            pageGrid.Controls.Add(_pageSizeCombo, 1, 0);

            pageGrid.Controls.Add(CreateFieldLabel(strings.PdfOrientationLabel), 0, 1);
            _orientationCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 3, 0, 3)
            };
            _orientationCombo.Items.AddRange(new object[]
            {
                strings.PdfOrientationPortrait,
                strings.PdfOrientationLandscape
            });
            pageGrid.Controls.Add(_orientationCombo, 1, 1);
            pageGroup.Controls.Add(pageGrid);
            rootLayout.Controls.Add(pageGroup, 0, 0);

            // 2. Margins Group
            var marginsGroup = new GroupBox
            {
                Text = strings.PdfMarginsGroup,
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(10, 8, 10, 10),
                Margin = new Padding(0, 0, 0, 10)
            };

            var marginsOuterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 2
            };
            marginsOuterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
            marginsOuterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            marginsOuterLayout.Controls.Add(CreateFieldLabel(strings.PdfMarginPresetLabel), 0, 0);
            _marginPresetCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 3, 0, 8)
            };
            _marginPresetCombo.Items.AddRange(new object[]
            {
                strings.PdfMarginStandard,
                strings.PdfMarginNarrow,
                strings.PdfMarginWide,
                strings.PdfMarginNone,
                strings.PdfMarginCustom
            });
            _marginPresetCombo.SelectedIndexChanged += HandleMarginPresetChanged;
            marginsOuterLayout.Controls.Add(_marginPresetCombo, 1, 0);

            var customMarginsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 4,
                RowCount = 2,
                Margin = new Padding(0, 2, 0, 0)
            };
            customMarginsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            customMarginsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            customMarginsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            customMarginsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));

            _marginTopInput = CreateMarginNumericInput();
            _marginBottomInput = CreateMarginNumericInput();
            _marginLeftInput = CreateMarginNumericInput();
            _marginRightInput = CreateMarginNumericInput();

            customMarginsGrid.Controls.Add(CreateFieldLabel(strings.PdfMarginTopLabel), 0, 0);
            customMarginsGrid.Controls.Add(_marginTopInput, 1, 0);
            customMarginsGrid.Controls.Add(CreateFieldLabel(strings.PdfMarginBottomLabel), 2, 0);
            customMarginsGrid.Controls.Add(_marginBottomInput, 3, 0);

            customMarginsGrid.Controls.Add(CreateFieldLabel(strings.PdfMarginLeftLabel), 0, 1);
            customMarginsGrid.Controls.Add(_marginLeftInput, 1, 1);
            customMarginsGrid.Controls.Add(CreateFieldLabel(strings.PdfMarginRightLabel), 2, 1);
            customMarginsGrid.Controls.Add(_marginRightInput, 3, 1);

            marginsOuterLayout.SetColumnSpan(customMarginsGrid, 2);
            marginsOuterLayout.Controls.Add(customMarginsGrid, 0, 1);
            marginsGroup.Controls.Add(marginsOuterLayout);
            rootLayout.Controls.Add(marginsGroup, 0, 1);

            // 3. Appearance & Options Group
            var optionsGroup = new GroupBox
            {
                Text = strings.PdfAppearanceGroup,
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(12, 8, 10, 8),
                Margin = new Padding(0, 0, 0, 12)
            };

            var optionsStack = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                WrapContents = false
            };

            _printBackgroundsCheck = new CheckBox
            {
                Text = strings.PdfPrintBackgroundsCheckbox,
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 4)
            };

            _printHeaderFooterCheck = new CheckBox
            {
                Text = strings.PdfPrintHeaderFooterCheckbox,
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 2)
            };

            optionsStack.Controls.Add(_printBackgroundsCheck);
            optionsStack.Controls.Add(_printHeaderFooterCheck);
            optionsGroup.Controls.Add(optionsStack);
            rootLayout.Controls.Add(optionsGroup, 0, 2);

            // 4. Bottom Action Buttons
            var buttonBar = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 4, 0, 0)
            };
            buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var previewBtn = new Button
            {
                Text = strings.PdfBrowserPrintPreviewButton,
                AutoSize = true,
                Padding = new Padding(6, 2, 6, 2),
                Anchor = AnchorStyles.Left | AnchorStyles.Bottom,
                Margin = new Padding(0, 0, 8, 0)
            };
            previewBtn.Click += HandleOpenBrowserPreviewClicked;

            var exportBtn = new Button
            {
                Text = strings.PdfSaveButton,
                DialogResult = DialogResult.OK,
                AutoSize = true,
                Padding = new Padding(10, 2, 10, 2),
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
                Margin = new Padding(0, 0, 8, 0)
            };
            exportBtn.Click += HandleConfirmExportClicked;

            var cancelBtn = new Button
            {
                Text = strings.PdfCancelButton,
                DialogResult = DialogResult.Cancel,
                AutoSize = true,
                Padding = new Padding(8, 2, 8, 2),
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
                Margin = new Padding(0)
            };

            buttonBar.Controls.Add(previewBtn, 0, 0);
            buttonBar.Controls.Add(exportBtn, 1, 0);
            buttonBar.Controls.Add(cancelBtn, 2, 0);
            rootLayout.Controls.Add(buttonBar, 0, 3);

            Controls.Add(rootLayout);

            AcceptButton = exportBtn;
            CancelButton = cancelBtn;

            LoadFromSettings();
        }

        private static Label CreateFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 4, 6, 4)
            };
        }

        private static NumericUpDown CreateMarginNumericInput()
        {
            return new NumericUpDown
            {
                Minimum = (decimal)PluginSettings.MinMarginMm,
                Maximum = (decimal)PluginSettings.MaxMarginMm,
                DecimalPlaces = 1,
                Increment = 1.0M,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 3, 6, 3)
            };
        }

        private void LoadFromSettings()
        {
            int pageSizeIndex = (int)_settings.PdfPageSize;
            _pageSizeCombo.SelectedIndex = (pageSizeIndex >= 0 && pageSizeIndex < _pageSizeCombo.Items.Count) ? pageSizeIndex : 0;

            int orientationIndex = (int)_settings.PdfOrientation;
            _orientationCombo.SelectedIndex = (orientationIndex >= 0 && orientationIndex < _orientationCombo.Items.Count) ? orientationIndex : 0;

            _suppressMarginPresetSync = true;
            try
            {
                int presetIndex = (int)_settings.PdfMarginPreset;
                _marginPresetCombo.SelectedIndex = (presetIndex >= 0 && presetIndex < _marginPresetCombo.Items.Count) ? presetIndex : 0;
                ApplyMarginPresetState(_settings.PdfMarginPreset);
            }
            finally
            {
                _suppressMarginPresetSync = false;
            }

            _printBackgroundsCheck.Checked = _settings.PdfPrintBackgrounds;
            _printHeaderFooterCheck.Checked = _settings.PdfPrintHeaderAndFooter;
        }

        private void HandleMarginPresetChanged(object sender, EventArgs e)
        {
            if (_suppressMarginPresetSync)
                return;

            var selectedPreset = (PdfMarginPreset)_marginPresetCombo.SelectedIndex;
            ApplyMarginPresetState(selectedPreset);
        }

        private void ApplyMarginPresetState(PdfMarginPreset preset)
        {
            bool isCustom = (preset == PdfMarginPreset.Custom);
            _marginTopInput.Enabled = isCustom;
            _marginBottomInput.Enabled = isCustom;
            _marginLeftInput.Enabled = isCustom;
            _marginRightInput.Enabled = isCustom;

            if (isCustom)
            {
                _marginTopInput.Value = ClampToDecimal(_settings.PdfMarginTopMm);
                _marginBottomInput.Value = ClampToDecimal(_settings.PdfMarginBottomMm);
                _marginLeftInput.Value = ClampToDecimal(_settings.PdfMarginLeftMm);
                _marginRightInput.Value = ClampToDecimal(_settings.PdfMarginRightMm);
            }
            else
            {
                decimal uniformMm = ClampToDecimal(PluginSettings.GetPresetMarginMillimeters(preset));
                _marginTopInput.Value = uniformMm;
                _marginBottomInput.Value = uniformMm;
                _marginLeftInput.Value = uniformMm;
                _marginRightInput.Value = uniformMm;
            }
        }

        private static decimal ClampToDecimal(double value)
        {
            if (value < PluginSettings.MinMarginMm)
                return (decimal)PluginSettings.MinMarginMm;
            if (value > PluginSettings.MaxMarginMm)
                return (decimal)PluginSettings.MaxMarginMm;
            return (decimal)Math.Round(value, 1);
        }

        private void ApplySelectionsToSettings()
        {
            _settings.PdfPageSize = (PdfPageSize)Math.Max(0, _pageSizeCombo.SelectedIndex);
            _settings.PdfOrientation = (PdfPageOrientation)Math.Max(0, _orientationCombo.SelectedIndex);
            _settings.PdfMarginPreset = (PdfMarginPreset)Math.Max(0, _marginPresetCombo.SelectedIndex);

            if (_settings.PdfMarginPreset == PdfMarginPreset.Custom)
            {
                _settings.PdfMarginTopMm = (double)_marginTopInput.Value;
                _settings.PdfMarginBottomMm = (double)_marginBottomInput.Value;
                _settings.PdfMarginLeftMm = (double)_marginLeftInput.Value;
                _settings.PdfMarginRightMm = (double)_marginRightInput.Value;
            }
            else
            {
                double uniformMm = PluginSettings.GetPresetMarginMillimeters(_settings.PdfMarginPreset);
                _settings.PdfMarginTopMm = uniformMm;
                _settings.PdfMarginBottomMm = uniformMm;
                _settings.PdfMarginLeftMm = uniformMm;
                _settings.PdfMarginRightMm = uniformMm;
            }

            _settings.PdfPrintBackgrounds = _printBackgroundsCheck.Checked;
            _settings.PdfPrintHeaderAndFooter = _printHeaderFooterCheck.Checked;
        }

        private void HandleConfirmExportClicked(object sender, EventArgs e)
        {
            OpenBrowserPrintPreviewRequested = false;
            ApplySelectionsToSettings();
            DialogResult = DialogResult.OK;
        }

        private void HandleOpenBrowserPreviewClicked(object sender, EventArgs e)
        {
            OpenBrowserPrintPreviewRequested = true;
            ApplySelectionsToSettings();
            DialogResult = DialogResult.OK;
            Close();
        }

        private Font TrackFont(Font font)
        {
            _ownedFonts.Add(font);
            return font;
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
