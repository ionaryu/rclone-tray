using System.Drawing;
using System.Windows.Forms;

namespace RcloneTray;

/// <summary>
/// Live status window. The tray icon is the at-a-glance surface; this form
/// exposes the complete mount, upload and VFS cache picture, including the
/// currently transferring files, and refreshes without closing.
/// </summary>
internal sealed class StatusForm : Form
{
    private static UiStrings T => Ui.Strings;

    private static readonly Color Ink = Color.FromArgb(32, 43, 58);
    private static readonly Color Muted = Color.FromArgb(92, 106, 124);
    private static readonly Color Accent = Color.FromArgb(19, 105, 207);
    private static readonly Color Heading = Color.FromArgb(24, 56, 97);

    private readonly TrayOptions _options;
    private readonly Action _openDrive;
    private readonly Action _openCache;
    private readonly Action _openLogs;

    private Label _syncHeadline = null!;
    private Label _syncPercent = null!;
    private Label _syncDetail = null!;
    private ProgressBar _syncBar = null!;
    private Label _modeValue = null!;
    private Label _percentValue = null!;
    private Label _amountValue = null!;
    private Label _speedValue = null!;
    private Label _etaValue = null!;
    private Label _filesValue = null!;
    private Label _lastCompletedValue = null!;
    private Label _mountValue = null!;
    private Label _processValue = null!;
    private Label _mountedSinceValue = null!;
    private Label _cacheValue = null!;
    private Label _cacheFilesValue = null!;
    private Label _rcValue = null!;
    private Label _nextRetryValue = null!;
    private Label _problemLabel = null!;
    private ListView _transfers = null!;
    private Label _noTransfers = null!;
    private Panel _transferHost = null!;
    private Button _openDriveButton = null!;
    private Button _openCacheButton = null!;
    private Button _openLogsButton = null!;
    private Button _closeButton = null!;
    private string _transferSignature = "\0";

    public StatusForm(
        TrayOptions options,
        ServiceStatus initialStatus,
        Action openDrive,
        Action openCache,
        Action openLogs)
    {
        _options = options;
        _openDrive = openDrive;
        _openCache = openCache;
        _openLogs = openLogs;

        Text = T.StatusWindowTitle;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        Font = new Font(T.UiFontFamily, 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        ClientSize = new Size(820, 690);
        MinimumSize = new Size(740, 610);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(245, 247, 251);
        ForeColor = Ink;
        KeyPreview = true;
        DoubleBuffered = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            BackColor = BackColor,
            Padding = new Padding(22, 16, 22, 16)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var i = 0; i < 8; i++)
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles[5] = new RowStyle(SizeType.Percent, 100F);
        Controls.Add(root);

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildProgressCard(), 0, 1);
        root.Controls.Add(BuildInfoColumns(), 0, 2);

        _problemLabel = new Label
        {
            AutoSize = true,
            Visible = false,
            ForeColor = Color.FromArgb(158, 42, 46),
            BackColor = Color.FromArgb(255, 235, 235),
            Padding = new Padding(10, 6, 10, 6),
            Margin = new Padding(0, 0, 0, 8),
            MaximumSize = new Size(740, 0)
        };
        root.Controls.Add(_problemLabel, 0, 3);

        root.Controls.Add(MakeSectionTitle(T.SectionActiveUploads), 0, 4);

        _transferHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 0, 0, 10),
            MinimumSize = new Size(0, 108)
        };
        _transfers = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            HideSelection = true,
            MultiSelect = false,
            TabStop = false,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = Ink,
            ShowItemToolTips = true,
            AccessibleName = T.AccessibleActiveUploads
        };
        _transfers.Columns.Add(T.ColumnFile, 360, HorizontalAlignment.Left);
        _transfers.Columns.Add(T.ColumnProgress, 76, HorizontalAlignment.Right);
        _transfers.Columns.Add(T.ColumnTransferred, 158, HorizontalAlignment.Right);
        _transfers.Columns.Add(T.ColumnSpeed, 112, HorizontalAlignment.Right);
        _noTransfers = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            ForeColor = Muted,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = T.NoActiveUploads
        };
        _transferHost.Controls.Add(_transfers);
        _transferHost.Controls.Add(_noTransfers);
        root.Controls.Add(_transferHost, 0, 5);

        root.Controls.Add(BuildPathsLabel(), 0, 6);
        root.Controls.Add(BuildButtons(), 0, 7);

        Resize += (_, _) => AdjustLayoutWidths();
        Shown += (_, _) => AdjustLayoutWidths();

        UpdateStatus(initialStatus);
    }

    public void UpdateStatus(ServiceStatus status)
    {
        if (IsDisposed)
            return;

        var mounted = status.Phase == MountPhase.Mounted;
        var sync = mounted ? status.Sync : null;
        var cache = status.Cache;

        if (mounted && sync is not null)
        {
            ApplySyncCard(status, sync);
        }
        else if (mounted)
        {
            _syncHeadline.Text = T.StatusMountedSummary;
            _syncPercent.Text = string.Empty;
            _syncDetail.Text = T.PreparingSyncInfo;
            _syncBar.Value = 0;
            ResetSyncLabels();
        }
        else
        {
            _syncHeadline.Text = status.Phase switch
            {
                MountPhase.Degraded => T.PhaseDegradedHeadline,
                MountPhase.Faulted => T.PhaseFaultedHeadline,
                MountPhase.Stopped => T.PhaseStoppedHeadline,
                MountPhase.Starting => T.PhaseStartingHeadline,
                MountPhase.Stopping => T.PhaseStoppingHeadline,
                _ => status.Summary
            };
            _syncPercent.Text = status.NextRetryAt is { } retry
                ? T.RetryCountdown(Math.Max(0, (int)Math.Ceiling((retry - DateTimeOffset.Now).TotalSeconds)))
                : string.Empty;
            _syncDetail.Text = status.Detail;
            _syncBar.Value = 0;
            ResetSyncLabels();
        }

        _mountValue.Text = status.Summary;
        _processValue.Text = status.ProcessId is int processId ? $"PID {processId}" : T.ProcessNotRunning;
        _mountedSinceValue.Text = FormatTimestamp(status.MountedSince);
        _cacheValue.Text = cache is null
            ? "—"
            : $"{StatusPresentation.FormatBytes(cache.BytesUsed)} / {_options.VfsCacheMaxSize}";
        _cacheFilesValue.Text = cache is null
            ? "—"
            : T.CacheFilesSummary(cache.Files, cache.ErroredFiles, cache.OutOfSpace);
        _rcValue.Text = $"http://{_options.RcAddress}/";
        _nextRetryValue.Text = status.NextRetryAt is { } nextRetry
            ? T.RetryCountdown(Math.Max(0, (int)Math.Ceiling((nextRetry - DateTimeOffset.Now).TotalSeconds)))
            : T.NoneValue;

        ApplyProblems(status, sync, cache);
        ApplyTransfers(status, sync);

        _openDriveButton.Enabled = status.Phase is MountPhase.Mounted or MountPhase.Degraded;
        _openCacheButton.Enabled = Directory.Exists(_options.CacheDir);
        _openLogsButton.Enabled = _options.LoggingEnabled &&
                                  (File.Exists(_options.LogFile) || File.Exists(_options.AppLogFile));
    }

    private void ApplySyncCard(ServiceStatus status, SyncProgressInfo sync)
    {
        switch (sync.Phase)
        {
            case SyncPhase.Uploading:
                _syncHeadline.Text = T.SyncUploadingHeadline;
                _syncPercent.Text = sync.Percent is int uploadingPercent ? $"{uploadingPercent}%" : T.Calculating;
                _modeValue.Text = T.SyncUploadingMode;
                _percentValue.Text = sync.Percent is int p1 ? $"{p1}%" : T.Calculating;
                _amountValue.Text = sync.TotalBytes > 0
                    ? $"{StatusPresentation.FormatBytes(sync.BytesDone)} / {StatusPresentation.FormatBytes(sync.TotalBytes)}"
                    : "—";
                _speedValue.Text = sync.BytesPerSecond > 0
                    ? StatusPresentation.FormatRate(sync.BytesPerSecond)
                    : "—";
                _etaValue.Text = sync.Eta is { } eta
                    ? StatusPresentation.FormatDuration(eta)
                    : sync.BytesPerSecond > 0 ? T.Calculating : "—";
                _filesValue.Text = T.UploadQueueSummary(sync.ActiveFiles, sync.QueuedFiles);
                _syncBar.Value = Math.Clamp(sync.Percent ?? 0, 0, 100);
                break;

            case SyncPhase.Waiting:
                _syncHeadline.Text = T.SyncWaitingHeadline;
                _syncPercent.Text = sync.Percent is int waitingPercent ? $"{waitingPercent}%" : T.SyncWaitingPercentFallback;
                _modeValue.Text = T.SyncWaitingMode;
                _percentValue.Text = sync.Percent is int p2 ? $"{p2}%" : T.Calculating;
                _amountValue.Text = sync.TotalBytes > 0
                    ? $"{StatusPresentation.FormatBytes(sync.BytesDone)} / {StatusPresentation.FormatBytes(sync.TotalBytes)}"
                    : "—";
                _speedValue.Text = sync.BytesPerSecond > 0
                    ? StatusPresentation.FormatRate(sync.BytesPerSecond)
                    : "—";
                _etaValue.Text = sync.Eta is { } waitingEta
                    ? StatusPresentation.FormatDuration(waitingEta)
                    : "—";
                _filesValue.Text = T.UploadQueueSummary(sync.ActiveFiles, sync.QueuedFiles);
                _syncBar.Value = Math.Clamp(sync.Percent ?? 0, 0, 100);
                break;

            default:
                _syncHeadline.Text = T.SyncNoUploadsHeadline;
                _syncPercent.Text = T.SyncNothingWaiting;
                _syncBar.Value = 0;
                _modeValue.Text = T.SyncNoUploadsHeadline;
                _percentValue.Text = "—";
                _amountValue.Text = "—";
                _speedValue.Text = "—";
                _etaValue.Text = "—";
                _filesValue.Text = T.NoneValue;
                break;
        }

        _syncDetail.Text = StatusPresentation.BuildProgressDetail(sync);
        _syncBar.AccessibleDescription = _syncDetail.Text;
        _lastCompletedValue.Text = FormatTimestamp(sync.LastCompletedAt);
    }

    private void ResetSyncLabels()
    {
        _modeValue.Text = "—";
        _percentValue.Text = "—";
        _amountValue.Text = "—";
        _speedValue.Text = "—";
        _etaValue.Text = "—";
        _filesValue.Text = "—";
        _lastCompletedValue.Text = "—";
        _syncBar.AccessibleDescription = _syncDetail.Text;
    }

    private void ApplyProblems(ServiceStatus status, SyncProgressInfo? sync, VfsCacheInfo? cache)
    {
        var problems = new List<string>();
        if (sync?.RetryError == true)
            problems.Add(T.ProblemRcloneRetrying);
        if (sync is { ErrorCount: > 0 })
            problems.Add(T.ProblemRcloneErrors(sync.ErrorCount));
        if (!string.IsNullOrWhiteSpace(sync?.LastError))
            problems.Add(CompactMessage(sync.LastError, 320));
        if (cache is { OutOfSpace: true })
            problems.Add(T.ProblemCacheOutOfSpace);
        if (cache is { ErroredFiles: > 0 })
            problems.Add(T.ProblemCacheErroredFiles(cache.ErroredFiles));

        _problemLabel.Text = string.Join(" · ", problems);
        _problemLabel.Visible = problems.Count > 0;
    }

    private void ApplyTransfers(ServiceStatus status, SyncProgressInfo? sync)
    {
        var transfers = sync?.ActiveUploads ?? Array.Empty<ActiveUploadInfo>();
        var signature = string.Join(
            "\n",
            transfers.Select(t =>
                $"{t.Name}\0{t.BytesDone}\0{t.Size}\0{t.BytesPerSecond:0.############}"));

        if (!string.Equals(signature, _transferSignature, StringComparison.Ordinal))
        {
            _transferSignature = signature;
            _transfers.BeginUpdate();
            try
            {
                _transfers.Items.Clear();
                foreach (var transfer in transfers)
                {
                    var item = new ListViewItem(transfer.Name)
                    {
                        ToolTipText = transfer.Name
                    };
                    item.SubItems.Add($"{transfer.Percentage:0}%");
                    item.SubItems.Add(
                        $"{StatusPresentation.FormatBytes(transfer.BytesDone)} / {StatusPresentation.FormatBytes(transfer.Size)}");
                    item.SubItems.Add(StatusPresentation.FormatRate(transfer.BytesPerSecond));
                    _transfers.Items.Add(item);
                }
            }
            finally
            {
                _transfers.EndUpdate();
            }
        }

        var hasTransfers = transfers.Count > 0;
        _transfers.Visible = hasTransfers;
        _noTransfers.Visible = !hasTransfers;
        if (!hasTransfers)
        {
            _noTransfers.Text = status.Phase == MountPhase.Mounted
                ? sync?.Phase == SyncPhase.Waiting
                    ? T.NoTransfersWaitingToStart
                    : sync is { ActiveFiles: > 0 }
                        ? T.NoTransfersPreparing
                        : T.NoActiveUploads
                : T.NoTransfersMountedOnly;
        }

        AdjustListColumns();
    }

    private Control BuildHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 10)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var title = new Label
        {
            Text = "RcloneTray",
            AutoSize = true,
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            ForeColor = Heading,
            Margin = new Padding(0, 0, 10, 0)
        };
        var version = new Label
        {
            Text = "v" + AppVersion.Display,
            AutoSize = true,
            Font = new Font(Font.FontFamily, 8.5F, FontStyle.Bold),
            ForeColor = Accent,
            BackColor = Color.FromArgb(228, 239, 252),
            Padding = new Padding(7, 3, 7, 3),
            Margin = new Padding(0, 0, 0, 3),
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom,
            AccessibleName = T.InfoVersion + " " + AppVersion.Display,
            AccessibleRole = AccessibleRole.StaticText
        };
        var target = new Label
        {
            Text = $"{_options.Remote}  →  {_options.MountPoint}",
            AutoSize = true,
            ForeColor = Muted,
            Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
            Margin = new Padding(0, 0, 0, 4)
        };
        header.Controls.Add(title, 0, 0);
        header.Controls.Add(version, 1, 0);
        header.Controls.Add(target, 2, 0);
        return header;
    }

    private Control BuildProgressCard()
    {
        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Color.FromArgb(228, 239, 252),
            Padding = new Padding(18, 12, 18, 14),
            Margin = new Padding(0, 0, 0, 14)
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _syncHeadline = new Label
        {
            Text = T.InitialSyncHeadline,
            AutoSize = true,
            Font = new Font(Font.FontFamily, 16F, FontStyle.Bold),
            ForeColor = Color.FromArgb(23, 64, 113),
            Margin = new Padding(0)
        };

        _syncPercent = new Label
        {
            AutoSize = true,
            Font = new Font(Font.FontFamily, 20F, FontStyle.Bold),
            ForeColor = Accent,
            TextAlign = ContentAlignment.MiddleRight,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(12, 0, 0, 0)
        };

        _syncDetail = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Height = 25,
            AutoEllipsis = true,
            ForeColor = Color.FromArgb(55, 73, 95),
            Margin = new Padding(0, 3, 0, 8)
        };

        _syncBar = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Height = 22,
            Style = ProgressBarStyle.Continuous,
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            AccessibleName = T.AccessibleSyncProgress,
            Margin = new Padding(0)
        };

        card.Controls.Add(_syncHeadline, 0, 0);
        card.Controls.Add(_syncPercent, 1, 0);
        card.Controls.Add(_syncDetail, 0, 1);
        card.SetColumnSpan(_syncDetail, 2);
        card.Controls.Add(_syncBar, 0, 2);
        card.SetColumnSpan(_syncBar, 2);
        return card;
    }

    private Control BuildInfoColumns()
    {
        var info = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 6)
        };
        info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

        var syncGrid = CreateInfoGrid();
        _modeValue = AddInfoRow(syncGrid, T.InfoStatus);
        _percentValue = AddInfoRow(syncGrid, T.InfoProgress);
        _amountValue = AddInfoRow(syncGrid, T.InfoTransferred);
        _speedValue = AddInfoRow(syncGrid, T.InfoSpeed);
        _etaValue = AddInfoRow(syncGrid, T.InfoRemaining);
        _filesValue = AddInfoRow(syncGrid, T.InfoUploadFiles);
        _lastCompletedValue = AddInfoRow(syncGrid, T.InfoLastCompleted);
        var left = WrapInfoColumn(T.HeadingSync, syncGrid);
        left.Margin = new Padding(0, 0, 12, 0);

        var mountGrid = CreateInfoGrid();
        _mountValue = AddInfoRow(mountGrid, T.InfoMount);
        _processValue = AddInfoRow(mountGrid, "rclone");
        _mountedSinceValue = AddInfoRow(mountGrid, T.InfoMountedSince);
        _cacheValue = AddInfoRow(mountGrid, T.InfoVfsCache);
        _cacheFilesValue = AddInfoRow(mountGrid, T.InfoCacheFiles);
        _rcValue = AddInfoRow(mountGrid, T.InfoControlApi);
        _nextRetryValue = AddInfoRow(mountGrid, T.InfoNextRetry);
        var right = WrapInfoColumn(T.HeadingMountCache, mountGrid);
        right.Margin = new Padding(12, 0, 0, 0);

        info.Controls.Add(left, 0, 0);
        info.Controls.Add(right, 1, 0);
        return info;
    }

    private Control BuildPathsLabel()
    {
        var paths = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Height = 54,
            AutoEllipsis = true,
            Font = new Font(Font.FontFamily, 8.5F, FontStyle.Regular),
            ForeColor = Muted,
            Text = _options.LoggingEnabled
                ? $"{T.InfoVfsCachePath}{_options.CacheDir}\n" +
                  $"{T.InfoRcloneLogPath}{_options.LogFile}\n" +
                  $"{T.InfoTrayLogPath}{_options.AppLogFile}"
                : $"{T.InfoVfsCachePath}{_options.CacheDir}\n{T.InfoLoggingOff}",
            Margin = new Padding(0, 0, 0, 8)
        };
        return paths;
    }

    private Control BuildButtons()
    {
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0)
        };

        _closeButton = MakeButton(T.ButtonClose);
        _openLogsButton = MakeButton(T.ButtonViewLogs);
        _openCacheButton = MakeButton(T.ButtonOpenCacheFolder);
        _openDriveButton = MakeButton(T.ButtonOpenDrive);
        _closeButton.Click += (_, _) => Close();
        _openLogsButton.Click += (_, _) => _openLogs();
        _openCacheButton.Click += (_, _) => _openCache();
        _openDriveButton.Click += (_, _) => _openDrive();
        CancelButton = _closeButton;

        buttons.Controls.Add(_closeButton);
        buttons.Controls.Add(_openLogsButton);
        buttons.Controls.Add(_openCacheButton);
        buttons.Controls.Add(_openDriveButton);
        return buttons;
    }

    private Button MakeButton(string text) =>
        new()
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(82, 31),
            FlatStyle = FlatStyle.System,
            Margin = new Padding(7, 0, 0, 0),
            UseVisualStyleBackColor = true
        };

    private TableLayoutPanel CreateInfoGrid()
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            Margin = new Padding(0)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        return grid;
    }

    private static Label AddInfoRow(TableLayoutPanel grid, string label)
    {
        var row = grid.RowCount;
        grid.RowCount = row + 1;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var key = new Label
        {
            Text = label,
            AutoSize = true,
            ForeColor = Muted,
            Margin = new Padding(0, 2, 10, 2)
        };
        var value = new Label
        {
            Text = "—",
            AutoSize = true,
            ForeColor = Ink,
            Margin = new Padding(0, 2, 0, 2)
        };
        grid.Controls.Add(key, 0, row);
        grid.Controls.Add(value, 1, row);
        return value;
    }

    private TableLayoutPanel WrapInfoColumn(string title, Control content)
    {
        var column = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0)
        };
        column.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        column.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        column.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var heading = new Label
        {
            Text = title,
            AutoSize = true,
            Font = new Font(Font.FontFamily, 10.5F, FontStyle.Bold),
            ForeColor = Heading,
            Margin = new Padding(0, 0, 0, 4)
        };
        content.Margin = new Padding(0);
        column.Controls.Add(heading, 0, 0);
        column.Controls.Add(content, 0, 1);
        return column;
    }

    private Label MakeSectionTitle(string text) =>
        new()
        {
            Text = text,
            AutoSize = true,
            Font = new Font(Font.FontFamily, 10.5F, FontStyle.Bold),
            ForeColor = Heading,
            Margin = new Padding(0, 0, 0, 5)
        };

    private void AdjustLayoutWidths()
    {
        if (_problemLabel is null)
            return;

        var width = Math.Max(320, ClientSize.Width - 92);
        _problemLabel.MaximumSize = new Size(width, 0);
        AdjustListColumns();
    }

    private void AdjustListColumns()
    {
        if (_transfers is null || _transfers.Columns.Count < 4)
            return;

        var available = _transfers.ClientSize.Width;
        if (available <= 0)
            return;

        const int otherColumns = 76 + 158 + 112 + 8;
        _transfers.Columns[0].Width = Math.Max(180, available - otherColumns);
    }

    private static string FormatTimestamp(DateTimeOffset? value) =>
        value is { } timestamp ? timestamp.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss") : "—";

    private static string CompactMessage(string message, int maxLength)
    {
        var singleLine = message.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (singleLine.Length <= maxLength)
            return singleLine;
        return singleLine[..(maxLength - 1)] + "…";
    }
}
