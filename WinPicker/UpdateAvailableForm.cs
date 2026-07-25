namespace WinPicker;

public sealed class UpdateAvailableForm : Form
{
    private readonly UpdateCheckResult _update;
    private readonly AppUpdateService _appUpdateService;
    private readonly UpdateDownloadService _downloadService;
    private readonly Logger _logger;

    public UpdateAvailableForm(UpdateCheckResult update, AppUpdateService appUpdateService, UpdateDownloadService downloadService, Logger logger)
    {
        _update = update;
        _appUpdateService = appUpdateService;
        _downloadService = downloadService;
        _logger = logger;

        Text = UiText.UpdateAvailableTitle;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(720, 620);
        BackColor = Color.FromArgb(28, 28, 28);
        ForeColor = Color.FromArgb(235, 235, 235);
        Font = new Font("Segoe UI", 9f);
        BuildControls();
    }

    private void BuildControls()
    {
        var y = 18;
        AddValue(UiText.UpdateCurrentVersionLabel, VersionInfoService.Current.VersionWithLowerV, ref y);
        AddValue(UiText.UpdateLatestVersionLabel, "v" + AppUpdateService.NormalizeTag(_update.Release.TagName), ref y);
        AddValue(UiText.UpdateReleaseNameLabel, _update.Release.Name, ref y);
        AddValue(UiText.UpdatePublishedDateLabel, _update.Release.PublishedAt?.ToLocalTime().ToString("yyyy/MM/dd HH:mm") ?? "-", ref y);
        AddValue(UiText.UpdateFileNameLabel, _update.DownloadAsset?.Name ?? UiText.UpdateNoAsset, ref y);
        AddValue(UiText.UpdateFileSizeLabel, _update.DownloadAsset is null ? "-" : FormatBytes(_update.DownloadAsset.Size), ref y);
        AddValue(UiText.UpdateHashLabel, _update.ChecksumAsset is null ? UiText.UpdateHashUnavailable : UiText.UpdateHashWillVerify, ref y);

        var notesLabel = new Label { Text = UiText.UpdateReleaseNotesLabel, Location = new Point(18, y + 4), AutoSize = true };
        Controls.Add(notesLabel);
        y += 28;
        var notes = new TextBox
        {
            Location = new Point(18, y),
            Size = new Size(684, 300),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Text = _update.Release.Body,
            BackColor = Color.FromArgb(38, 38, 38),
            ForeColor = Color.FromArgb(235, 235, 235)
        };
        Controls.Add(notes);

        var download = CreateButton(UiText.UpdateDownload, 18);
        download.Enabled = _update.DownloadAsset is not null;
        download.Click += async (_, _) => await DownloadAsync();
        Controls.Add(download);

        var releasePage = CreateButton(UiText.UpdateOpenReleasePage, 158);
        releasePage.Click += (_, _) => OpenReleasePage();
        Controls.Add(releasePage);

        var skip = CreateButton(UiText.UpdateSkipThisVersion, 338, 170);
        skip.Click += (_, _) =>
        {
            _appUpdateService.SkipVersion(_update.Release.TagName);
            DialogResult = DialogResult.Ignore;
            Close();
        };
        Controls.Add(skip);

        var later = CreateButton(UiText.UpdateLater, 538);
        later.DialogResult = DialogResult.Cancel;
        Controls.Add(later);
        CancelButton = later;
    }

    private async Task DownloadAsync()
    {
        if (_update.DownloadAsset is null)
            return;
        using var progressForm = new DownloadProgressForm((progress, token) =>
            _downloadService.DownloadAsync(_update.DownloadAsset, _update.ChecksumAsset, progress, token));
        var result = progressForm.ShowDialog(this);
        if (result == DialogResult.OK && progressForm.Result is not null)
        {
            using var complete = new DownloadCompleteForm(progressForm.Result);
            complete.ShowDialog(this);
        }
        await Task.CompletedTask;
    }

    private void OpenReleasePage()
    {
        try
        {
            if (!AppUpdateService.IsAllowedGitHubUrl(_update.Release.HtmlUrl))
                return;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = _update.Release.HtmlUrl.ToString(), UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to open GitHub release page.", ex);
        }
    }

    private void AddValue(string label, string value, ref int y)
    {
        Controls.Add(new Label { Text = label, Location = new Point(18, y), Size = new Size(160, 22), ForeColor = Color.FromArgb(180, 180, 180) });
        Controls.Add(new Label { Text = value, Location = new Point(185, y), Size = new Size(517, 22), AutoEllipsis = true });
        y += 28;
    }

    private Button CreateButton(string text, int x, int width = 125) => new()
    {
        Text = text,
        Location = new Point(x, 570),
        Size = new Size(width, 32),
        BackColor = Color.FromArgb(55, 86, 125),
        ForeColor = Color.White
    };

    private static string FormatBytes(long value)
    {
        if (value <= 0) return "-";
        return value >= 1024 * 1024 ? $"{value / 1024d / 1024d:0.##} MB" : $"{value / 1024d:0.##} KB";
    }
}
