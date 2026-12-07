using System;
using System.Drawing;
using System.Windows.Forms;
using NppOmniMark.Core.Configuration;

namespace NppOmniMark.UI
{
    /// <summary>
    /// Modal dialog allowing the user to configure PDF page format, margins, and appearance options.
    /// </summary>
    public sealed class PdfExportOptionsDialog : DpiAwareModalDialog
    {
        private const int BaseLogicalWidth = 490;
        private const int BaseLogicalHeight = 435;
        private const int BaseLabelColumnWidth = 130;

        private readonly PluginSettings _settings;
        private readonly TableLayoutPanel _pageGrid;
        private readonly TableLayoutPanel _marginsOuterLayout;
        private readonly TableLayoutPanel _buttonBar;
        private readonly Button _previewBtn;
        private readonly Button _exportBtn;
        private readonly Button _cancelBtn;
        private readonly Label _paperSizeLabel;
        private readonly Label _orientationLabel;
        private readonly Label _marginPresetLabel;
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

            SuspendLayout();
            Text = strings.PdfDialogTitle;

            var rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                ColumnCount = 1,
                RowCount = 2,
                AutoSize = false
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var bodyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            var bodyContent = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 3,
                Margin = new Padding(0)
            };
            bodyContent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bodyContent.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bodyContent.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bodyContent.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // 1. Page Format & Orientation Group
            var pageGroup = new GroupBox
            {
                Text = strings.PdfPageFormatGroup,
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10, 8, 10, 10),
                Margin = new Padding(0, 0, 0, 10)
            };

            _pageGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 2
            };
            _pageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, BaseLabelColumnWidth));
            _pageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _pageGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _pageGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _paperSizeLabel = CreateFieldLabel(strings.PdfPaperSizeLabel);
            _pageGrid.Controls.Add(_paperSizeLabel, 0, 0);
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
            _pageGrid.Controls.Add(_pageSizeCombo, 1, 0);

            _orientationLabel = CreateFieldLabel(strings.PdfOrientationLabel);
            _pageGrid.Controls.Add(_orientationLabel, 0, 1);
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
            _pageGrid.Controls.Add(_orientationCombo, 1, 1);
            pageGroup.Controls.Add(_pageGrid);
            bodyContent.Controls.Add(pageGroup, 0, 0);

            // 2. Margins Group
            var marginsGroup = new GroupBox
            {
                Text = strings.PdfMarginsGroup,
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10, 8, 10, 10),
                Margin = new Padding(0, 0, 0, 10)
            };

            _marginsOuterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 2
            };
            _marginsOuterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, BaseLabelColumnWidth));
            _marginsOuterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _marginsOuterLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _marginsOuterLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _marginPresetLabel = CreateFieldLabel(strings.PdfMarginPresetLabel);
            _marginsOuterLayout.Controls.Add(_marginPresetLabel, 0, 0);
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
            _marginsOuterLayout.Controls.Add(_marginPresetCombo, 1, 0);

            var customMarginsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                RowCount = 2,
                Margin = new Padding(0, 2, 0, 0)
            };
            customMarginsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            customMarginsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            customMarginsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            customMarginsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            customMarginsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            customMarginsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _marginTopInput = CreateMarginNumericInput(rightMargin: 12);
            _marginBottomInput = CreateMarginNumericInput(rightMargin: 0);
            _marginLeftInput = CreateMarginNumericInput(rightMargin: 12);
            _marginRightInput = CreateMarginNumericInput(rightMargin: 0);

            customMarginsGrid.Controls.Add(CreateFieldLabel(strings.PdfMarginTopLabel), 0, 0);
            customMarginsGrid.Controls.Add(_marginTopInput, 1, 0);
            customMarginsGrid.Controls.Add(CreateFieldLabel(strings.PdfMarginBottomLabel), 2, 0);
            customMarginsGrid.Controls.Add(_marginBottomInput, 3, 0);

            customMarginsGrid.Controls.Add(CreateFieldLabel(strings.PdfMarginLeftLabel), 0, 1);
            customMarginsGrid.Controls.Add(_marginLeftInput, 1, 1);
            customMarginsGrid.Controls.Add(CreateFieldLabel(strings.PdfMarginRightLabel), 2, 1);
            customMarginsGrid.Controls.Add(_marginRightInput, 3, 1);

            _marginsOuterLayout.SetColumnSpan(customMarginsGrid, 2);
            _marginsOuterLayout.Controls.Add(customMarginsGrid, 0, 1);
            marginsGroup.Controls.Add(_marginsOuterLayout);
            bodyContent.Controls.Add(marginsGroup, 0, 1);

            // 3. Appearance & Options Group
            var optionsGroup = new GroupBox
            {
                Text = strings.PdfAppearanceGroup,
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(12, 8, 10, 8),
                Margin = new Padding(0, 0, 0, 12)
            };

            var optionsStack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2
            };
            optionsStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            optionsStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            optionsStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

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

            optionsStack.Controls.Add(_printBackgroundsCheck, 0, 0);
            optionsStack.Controls.Add(_printHeaderFooterCheck, 0, 1);
            optionsGroup.Controls.Add(optionsStack);
            bodyContent.Controls.Add(optionsGroup, 0, 2);
            bodyPanel.Controls.Add(bodyContent);
            rootLayout.Controls.Add(bodyPanel, 0, 0);

            // 4. Bottom Action Buttons
            _buttonBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                RowCount = 2,
                Margin = new Padding(0, 4, 0, 0)
            };
            _buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _buttonBar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _buttonBar.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _previewBtn = new Button
            {
                Text = strings.PdfBrowserPrintPreviewButton,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(6, 2, 6, 2),
                Anchor = AnchorStyles.Left | AnchorStyles.Bottom,
                Margin = new Padding(0, 0, 12, 0)
            };
            _previewBtn.Click += HandleOpenBrowserPreviewClicked;

            _exportBtn = new Button
            {
                Text = strings.PdfSaveButton,
                DialogResult = DialogResult.OK,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(88, 0),
                Padding = new Padding(10, 2, 10, 2),
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
                Margin = new Padding(0, 0, 8, 0)
            };
            _exportBtn.Click += HandleConfirmExportClicked;

            _cancelBtn = new Button
            {
                Text = strings.PdfCancelButton,
                DialogResult = DialogResult.Cancel,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(88, 0),
                Padding = new Padding(8, 2, 8, 2),
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
                Margin = new Padding(0)
            };

            _buttonBar.Controls.Add(_previewBtn, 0, 0);
            _buttonBar.Controls.Add(_exportBtn, 2, 0);
            _buttonBar.Controls.Add(_cancelBtn, 3, 0);
            rootLayout.Controls.Add(_buttonBar, 0, 1);

            Controls.Add(rootLayout);

            AcceptButton = _exportBtn;
            CancelButton = _cancelBtn;

            LoadFromSettings();
            FinalizeDpiLayout(rootLayout, BaseLogicalWidth, BaseLogicalHeight, bodyPanel, bodyContent, _buttonBar);
        }

        protected override void OnBeforeMeasureContent(float dpiScale, int maxAllowedInnerWidth)
        {
            int minScaledWidth = UiDpiHelper.ScaleValue(BaseLabelColumnWidth, dpiScale);
            int labelGap = UiDpiHelper.ScaleValue(12, dpiScale);

            int maxLabelWidth = Math.Max(
                _paperSizeLabel.GetPreferredSize(Size.Empty).Width,
                Math.Max(
                    _orientationLabel.GetPreferredSize(Size.Empty).Width,
                    _marginPresetLabel.GetPreferredSize(Size.Empty).Width));

            float alignedWidth = Math.Max(minScaledWidth, maxLabelWidth + labelGap);
            _pageGrid.ColumnStyles[0].Width = alignedWidth;
            _marginsOuterLayout.ColumnStyles[0].Width = alignedWidth;

            ArrangeButtonBar(dpiScale, maxAllowedInnerWidth);
        }

        private void ArrangeButtonBar(float dpiScale, int maxAllowedInnerWidth)
        {
            int rightGap = UiDpiHelper.ScaleValue(12, dpiScale);
            int rowGap = UiDpiHelper.ScaleValue(6, dpiScale);

            // Try single-row layout first.
            _buttonBar.SetColumnSpan(_previewBtn, 1);
            _buttonBar.SetCellPosition(_previewBtn, new TableLayoutPanelCellPosition(0, 0));
            _buttonBar.SetCellPosition(_exportBtn, new TableLayoutPanelCellPosition(2, 0));
            _buttonBar.SetCellPosition(_cancelBtn, new TableLayoutPanelCellPosition(3, 0));
            _previewBtn.Margin = new Padding(0, 0, rightGap, 0);

            if (_buttonBar.GetPreferredSize(Size.Empty).Width > maxAllowedInnerWidth)
            {
                // On narrow screens (e.g. 1024px at 200% DPI), wrap preview button cleanly onto its own row.
                _buttonBar.SetColumnSpan(_previewBtn, 4);
                _buttonBar.SetCellPosition(_previewBtn, new TableLayoutPanelCellPosition(0, 0));
                _buttonBar.SetCellPosition(_exportBtn, new TableLayoutPanelCellPosition(2, 1));
                _buttonBar.SetCellPosition(_cancelBtn, new TableLayoutPanelCellPosition(3, 1));
                _previewBtn.Margin = new Padding(0, 0, 0, rowGap);
            }
        }

        private static Label CreateFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 4, 8, 4)
            };
        }

        private static NumericUpDown CreateMarginNumericInput(int rightMargin)
        {
            return new NumericUpDown
            {
                Minimum = (decimal)PluginSettings.MinMarginMm,
                Maximum = (decimal)PluginSettings.MaxMarginMm,
                DecimalPlaces = 1,
                Increment = 1.0M,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 3, rightMargin, 3)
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
    }
}
