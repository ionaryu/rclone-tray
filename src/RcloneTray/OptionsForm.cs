using System.Drawing;
using System.Windows.Forms;

namespace RcloneTray;

/// <summary>
/// Per-user options dialog for the mount drive letter, rclone cache folder,
/// and the opt-in diagnostic logging switch.
/// </summary>
internal sealed class OptionsForm : Form
{
    private static UiStrings T => Ui.Strings;

    private static readonly Color Ink = Color.FromArgb(32, 43, 58);
    private static readonly Color Muted = Color.FromArgb(92, 106, 124);

    private readonly TrayOptions _current;
    private readonly TextBox _mountPointBox = new();
    private readonly TextBox _cacheDirBox = new();
    private readonly CheckBox _loggingCheckBox = new();
    private readonly Button _saveButton = new();

    public TrayOptions? ResultOptions { get; private set; }

    public OptionsForm(TrayOptions current)
    {
        _current = current;
        Text = T.OptionsWindowTitle;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        Font = new Font(T.UiFontFamily, 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(620, 265);
        BackColor = Color.FromArgb(245, 247, 251);
        ForeColor = Ink;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 5,
            BackColor = BackColor,
            Padding = new Padding(18, 16, 18, 14)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (var i = 0; i < 5; i++)
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _mountPointBox.Text = _current.MountPoint;
        _mountPointBox.CharacterCasing = CharacterCasing.Upper;
        _mountPointBox.MaxLength = 2;
        _mountPointBox.Width = 48;
        _mountPointBox.Margin = new Padding(0, 0, 12, 0);
        var mountHint = new Label
        {
            Text = T.OptionsMountPointHint,
            AutoSize = true,
            ForeColor = Muted,
            Margin = new Padding(0, 5, 0, 0)
        };
        var mountPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 12)
        };
        mountPanel.Controls.Add(_mountPointBox);
        mountPanel.Controls.Add(mountHint);
        root.Controls.Add(MakeLabel(T.OptionsMountPointLabel), 0, 0);
        root.Controls.Add(mountPanel, 1, 0);
        root.SetColumnSpan(mountPanel, 2);

        _cacheDirBox.Text = _current.CacheDir;
        _cacheDirBox.Dock = DockStyle.Fill;
        _cacheDirBox.Margin = new Padding(0, 0, 8, 12);
        var browseButton = new Button
        {
            Text = T.OptionsBrowseButton,
            AutoSize = true,
            MinimumSize = new Size(88, 29),
            FlatStyle = FlatStyle.System,
            Margin = new Padding(0, 0, 0, 12)
        };
        browseButton.Click += OnBrowseClick;
        root.Controls.Add(MakeLabel(T.OptionsCacheFolderLabel), 0, 1);
        root.Controls.Add(_cacheDirBox, 1, 1);
        root.Controls.Add(browseButton, 2, 1);

        _loggingCheckBox.Text = T.OptionsLoggingLabel;
        _loggingCheckBox.Checked = _current.LoggingEnabled;
        _loggingCheckBox.AutoSize = true;
        _loggingCheckBox.Margin = new Padding(0, 4, 0, 3);
        root.Controls.Add(_loggingCheckBox, 0, 2);
        root.SetColumnSpan(_loggingCheckBox, 3);

        var logFolder = Path.GetDirectoryName(_current.LogFile) ?? _current.AppLogFile;
        var loggingHint = new Label
        {
            Text = T.OptionsLoggingLocation(logFolder),
            AutoSize = true,
            ForeColor = Muted,
            Margin = new Padding(0, 0, 0, 14),
            MaximumSize = new Size(570, 0)
        };
        root.Controls.Add(loggingHint, 0, 3);
        root.SetColumnSpan(loggingHint, 3);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0, 8, 0, 0)
        };
        var cancelButton = new Button
        {
            Text = T.OptionsCancelButton,
            AutoSize = true,
            MinimumSize = new Size(82, 31),
            FlatStyle = FlatStyle.System,
            Margin = new Padding(7, 0, 0, 0),
            DialogResult = DialogResult.Cancel
        };
        _saveButton.Text = T.OptionsSaveButton;
        _saveButton.AutoSize = true;
        _saveButton.MinimumSize = new Size(82, 31);
        _saveButton.FlatStyle = FlatStyle.System;
        _saveButton.Margin = new Padding(7, 0, 0, 0);
        _saveButton.Click += OnSaveClick;
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(_saveButton);
        root.Controls.Add(buttons, 0, 4);
        root.SetColumnSpan(buttons, 3);

        Controls.Add(root);
        AcceptButton = _saveButton;
        CancelButton = cancelButton;
    }

    private static Label MakeLabel(string text) =>
        new()
        {
            Text = text,
            AutoSize = true,
            ForeColor = Ink,
            Margin = new Padding(0, 4, 14, 12)
        };

    private void OnBrowseClick(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = T.OptionsFolderDialogDescription,
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
            SelectedPath = _cacheDirBox.Text.Trim()
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            _cacheDirBox.Text = dialog.SelectedPath;
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        var mountPoint = TrayOptions.NormalizeMountPoint(_mountPointBox.Text);
        _mountPointBox.Text = mountPoint;
        var cacheDir = _cacheDirBox.Text.Trim();
        _cacheDirBox.Text = cacheDir;
        var candidate = _current with
        {
            MountPoint = mountPoint,
            CacheDir = cacheDir,
            LoggingEnabled = _loggingCheckBox.Checked
        };

        try
        {
            candidate.Validate();
            AppSettings.Save(candidate.CacheDir, candidate.MountPoint, candidate.LoggingEnabled);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                ex.Message,
                T.OptionsInvalidTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        ResultOptions = candidate;
        DialogResult = DialogResult.OK;
        Close();
    }
}
