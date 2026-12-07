using System;
using System.Drawing;
using System.Windows.Forms;
using NppOmniMark.Core.Configuration;

namespace NppOmniMark.UI
{
    /// <summary>
    /// Modal dialog allowing the user to configure NppOmniMark language, behavior, and GPU preferences.
    /// </summary>
    public sealed class SettingsDialog : DpiAwareModalDialog
    {
        private const int BaseLogicalWidth = 490;
        private const int BaseLogicalHeight = 415;
        private const int BaseHintWrapWidth = 418;

        private readonly PluginSettings _settings;
        private readonly Action _onOpenDevTools;

        private readonly GroupBox _languageGroup;
        private readonly Label _languageLabel;
        private readonly ComboBox _languageCombo;

        private readonly GroupBox _behaviorGroup;
        private readonly CheckBox _autoOpenMarkdownCheck;
        private readonly CheckBox _syncScrollCheck;
        private readonly CheckBox _showHudCheck;

        private readonly GroupBox _performanceGroup;
        private readonly CheckBox _hardwareAccelerationCheck;
        private readonly Label _hardwareAccelerationHintLabel;
        private readonly Button _openDevToolsBtn;

        private readonly Button _saveBtn;
        private readonly Button _cancelBtn;

        private bool _suppressLanguageChange;

        /// <summary>
        /// Gets a value indicating whether the GPU hardware acceleration setting was modified by the user.
        /// </summary>
        public bool HardwareAccelerationChanged { get; private set; }

        /// <summary>
        /// Initializes a new instance of <see cref="SettingsDialog"/>.
        /// </summary>
        /// <param name="settings">Persistent plugin settings instance.</param>
        /// <param name="onOpenDevTools">Optional callback to open Chromium Developer Tools.</param>
        public SettingsDialog(PluginSettings settings, Action onOpenDevTools = null)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _onOpenDevTools = onOpenDevTools;

            SuspendLayout();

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

            // 1. Interface Language Group
            _languageGroup = CreateAutoSizeGroupBox(new Padding(12, 8, 12, 10), new Padding(0, 0, 0, 10));

            var languageGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1
            };
            languageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            languageGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            languageGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _languageLabel = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 4, 10, 4)
            };
            _languageCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 3, 0, 3)
            };
            _languageCombo.SelectedIndexChanged += HandleLanguageComboSelectionChanged;

            languageGrid.Controls.Add(_languageLabel, 0, 0);
            languageGrid.Controls.Add(_languageCombo, 1, 0);
            _languageGroup.Controls.Add(languageGrid);
            bodyContent.Controls.Add(_languageGroup, 0, 0);

            // 2. Behavior & Display Group
            _behaviorGroup = CreateAutoSizeGroupBox(new Padding(12, 8, 12, 10), new Padding(0, 0, 0, 10));

            TableLayoutPanel behaviorStack = CreateVerticalGroupStack(3);

            _autoOpenMarkdownCheck = new CheckBox
            {
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 6)
            };

            _syncScrollCheck = new CheckBox
            {
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 6)
            };

            _showHudCheck = new CheckBox
            {
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 2)
            };

            behaviorStack.Controls.Add(_autoOpenMarkdownCheck, 0, 0);
            behaviorStack.Controls.Add(_syncScrollCheck, 0, 1);
            behaviorStack.Controls.Add(_showHudCheck, 0, 2);
            _behaviorGroup.Controls.Add(behaviorStack);
            bodyContent.Controls.Add(_behaviorGroup, 0, 1);

            // 3. Performance & Diagnostics Group
            _performanceGroup = CreateAutoSizeGroupBox(new Padding(12, 8, 12, 12), new Padding(0, 0, 0, 12));

            TableLayoutPanel performanceStack = CreateVerticalGroupStack(3);

            _hardwareAccelerationCheck = new CheckBox
            {
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 3)
            };

            _hardwareAccelerationHintLabel = new Label
            {
                AutoSize = true,
                ForeColor = SystemColors.GrayText,
                Font = TrackFont(UiDpiHelper.CreateUiFont(8.25F)),
                Margin = new Padding(18, 0, 0, 10)
            };
            RegisterWrappingControl(_hardwareAccelerationHintLabel, BaseHintWrapWidth);

            _openDevToolsBtn = new Button
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(8, 2, 8, 2),
                Margin = new Padding(0, 2, 0, 0)
            };
            _openDevToolsBtn.Click += HandleOpenDevToolsClicked;

            performanceStack.Controls.Add(_hardwareAccelerationCheck, 0, 0);
            performanceStack.Controls.Add(_hardwareAccelerationHintLabel, 0, 1);
            performanceStack.Controls.Add(_openDevToolsBtn, 0, 2);
            _performanceGroup.Controls.Add(performanceStack);
            bodyContent.Controls.Add(_performanceGroup, 0, 2);
            bodyPanel.Controls.Add(bodyContent);
            rootLayout.Controls.Add(bodyPanel, 0, 0);

            // 4. Bottom Action Bar
            var buttonBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 4, 0, 0)
            };
            buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            buttonBar.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _saveBtn = new Button
            {
                DialogResult = DialogResult.OK,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(92, 0),
                Padding = new Padding(10, 2, 10, 2),
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
                Margin = new Padding(0, 0, 8, 0)
            };
            _saveBtn.Click += HandleSaveClicked;

            _cancelBtn = new Button
            {
                DialogResult = DialogResult.Cancel,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(92, 0),
                Padding = new Padding(10, 2, 10, 2),
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
                Margin = new Padding(0)
            };

            buttonBar.Controls.Add(_saveBtn, 1, 0);
            buttonBar.Controls.Add(_cancelBtn, 2, 0);
            rootLayout.Controls.Add(buttonBar, 0, 1);

            Controls.Add(rootLayout);

            AcceptButton = _saveBtn;
            CancelButton = _cancelBtn;

            LoadFromSettings();
            FinalizeDpiLayout(rootLayout, BaseLogicalWidth, BaseLogicalHeight, bodyPanel, bodyContent, buttonBar);
        }

        private static GroupBox CreateAutoSizeGroupBox(Padding padding, Padding margin)
        {
            return new GroupBox
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = padding,
                Margin = margin
            };
        }

        private static TableLayoutPanel CreateVerticalGroupStack(int rowCount)
        {
            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = rowCount
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int i = 0; i < rowCount; i++)
            {
                stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }
            return stack;
        }

        private void LoadFromSettings()
        {
            _autoOpenMarkdownCheck.Checked = _settings.AutoOpenOnMarkdownFiles;
            _syncScrollCheck.Checked = _settings.SyncScrollEnabled;
            _showHudCheck.Checked = _settings.HudVisible;
            _hardwareAccelerationCheck.Checked = _settings.HardwareAccelerationEnabled;

            ApplyLocalizedStrings(_settings.Language);
        }

        private void ApplyLocalizedStrings(AppLanguage selectedLanguage)
        {
            LocalizedStrings strings = Localization.Get(selectedLanguage);

            Text = strings.SettingsDialogTitle;
            _languageGroup.Text = strings.SettingsLanguageGroup;
            _languageLabel.Text = strings.SettingsLanguageLabel;

            _suppressLanguageChange = true;
            try
            {
                var supportedLanguages = new[]
                {
                    AppLanguage.Auto,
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

                if (_languageCombo.Items.Count != supportedLanguages.Length)
                {
                    _languageCombo.Items.Clear();
                    foreach (var lang in supportedLanguages)
                    {
                        _languageCombo.Items.Add(strings.GetLanguageOptionName(lang));
                    }
                }
                else
                {
                    for (int i = 0; i < supportedLanguages.Length; i++)
                    {
                        _languageCombo.Items[i] = strings.GetLanguageOptionName(supportedLanguages[i]);
                    }
                }

                int index = (int)selectedLanguage;
                _languageCombo.SelectedIndex = (index >= 0 && index < supportedLanguages.Length) ? index : 0;
            }
            finally
            {
                _suppressLanguageChange = false;
            }

            _behaviorGroup.Text = strings.SettingsBehaviorGroup;
            _autoOpenMarkdownCheck.Text = strings.SettingsAutoOpenMarkdownCheckbox;
            _syncScrollCheck.Text = strings.SettingsSyncScrollCheckbox;
            _showHudCheck.Text = strings.SettingsShowHudCheckbox;

            _performanceGroup.Text = strings.SettingsPerformanceGroup;
            _hardwareAccelerationCheck.Text = strings.SettingsHardwareAccelerationCheckbox;
            _hardwareAccelerationHintLabel.Text = strings.SettingsHardwareAccelerationHint;
            _openDevToolsBtn.Text = strings.SettingsOpenDevToolsButton;

            _saveBtn.Text = strings.SettingsSaveButton;
            _cancelBtn.Text = strings.SettingsCancelButton;

            FitDialogToContent();
        }

        private void HandleLanguageComboSelectionChanged(object sender, EventArgs e)
        {
            if (_suppressLanguageChange)
                return;

            var previewLanguage = (AppLanguage)Math.Max(0, _languageCombo.SelectedIndex);
            ApplyLocalizedStrings(previewLanguage);
        }

        private void HandleOpenDevToolsClicked(object sender, EventArgs e)
        {
            _onOpenDevTools?.Invoke();
        }

        private void HandleSaveClicked(object sender, EventArgs e)
        {
            HardwareAccelerationChanged = (_settings.HardwareAccelerationEnabled != _hardwareAccelerationCheck.Checked);

            _settings.Language = (AppLanguage)Math.Max(0, _languageCombo.SelectedIndex);
            _settings.AutoOpenOnMarkdownFiles = _autoOpenMarkdownCheck.Checked;
            _settings.SyncScrollEnabled = _syncScrollCheck.Checked;
            _settings.HudVisible = _showHudCheck.Checked;
            _settings.HardwareAccelerationEnabled = _hardwareAccelerationCheck.Checked;

            DialogResult = DialogResult.OK;
        }
    }
}
