using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using NppOmniMark.Core.Configuration;

namespace NppOmniMark.UI
{
    /// <summary>
    /// Modal "About" dialog displaying version, architecture, repository link, and feature summary.
    /// </summary>
    public sealed class AboutDialog : Form
    {
        private const string RepositoryUrl = "https://github.com/Sacha1083/NppOmniMark";
        private readonly List<Font> _ownedFonts = new List<Font>();

        /// <summary>
        /// Initializes a new instance of <see cref="AboutDialog"/>.
        /// </summary>
        /// <param name="settings">Plugin settings used to resolve the active UI language.</param>
        public AboutDialog(PluginSettings settings)
        {
            LocalizedStrings strings = Localization.Get(settings != null ? settings.Language : AppLanguage.Auto);

            Text = strings.AboutDialogTitle;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = TrackFont(new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point));
            ClientSize = new Size(460, 285);

            var rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                ColumnCount = 1,
                RowCount = 5,
                AutoSize = false
            };
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            string version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
            string arch = IntPtr.Size == 8 ? "x64" : "x86";

            var titleLabel = new Label
            {
                Text = "NppOmniMark v" + version + " (" + arch + ")",
                Font = TrackFont(new Font("Segoe UI", 13F, FontStyle.Bold, GraphicsUnit.Point)),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 4)
            };

            var subtitleLabel = new Label
            {
                Text = strings.AboutSubtitle,
                Font = TrackFont(new Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point)),
                ForeColor = Color.FromArgb(9, 105, 218),
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 10)
            };

            var descriptionLabel = new Label
            {
                Text = strings.AboutDescription,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Margin = new Padding(0, 0, 0, 10)
            };

            var githubPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 14)
            };

            var githubPrefix = new Label
            {
                Text = "GitHub: ",
                Font = TrackFont(new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point)),
                AutoSize = true,
                Margin = new Padding(0, 1, 0, 0)
            };

            var githubLink = new LinkLabel
            {
                Text = RepositoryUrl,
                Font = TrackFont(new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point)),
                AutoSize = true,
                Margin = new Padding(0, 1, 0, 0),
                LinkColor = Color.FromArgb(9, 105, 218)
            };
            githubLink.LinkClicked += (s, e) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo(RepositoryUrl)
                    {
                        UseShellExecute = true
                    });
                }
                catch
                {
                    // Ignore if unable to launch the default browser
                }
            };

            githubPanel.Controls.Add(githubPrefix);
            githubPanel.Controls.Add(githubLink);

            var closeBtn = new Button
            {
                Text = strings.AboutCloseButton,
                DialogResult = DialogResult.OK,
                AutoSize = true,
                MinimumSize = new Size(96, 0),
                Padding = new Padding(10, 2, 10, 2),
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
                Margin = new Padding(0)
            };

            rootLayout.Controls.Add(titleLabel, 0, 0);
            rootLayout.Controls.Add(subtitleLabel, 0, 1);
            rootLayout.Controls.Add(descriptionLabel, 0, 2);
            rootLayout.Controls.Add(githubPanel, 0, 3);
            rootLayout.Controls.Add(closeBtn, 0, 4);

            Controls.Add(rootLayout);

            AcceptButton = closeBtn;
            CancelButton = closeBtn;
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
