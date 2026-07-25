namespace WinPicker;

public sealed class DownloadProgressForm : Form
{
    private readonly Func<IProgress<UpdateDownloadProgress>, CancellationToken, Task<UpdateDownloadResult>> _download;
    private readonly ProgressBar _progressBar = new();
    private readonly Label _statusLabel = new();
    private readonly Button _cancelButton = new();
    private readonly CancellationTokenSource _cts = new();
    private bool _started;

    public UpdateDownloadResult? Result { get; private set; }

    public DownloadProgressForm(Func<IProgress<UpdateDownloadProgress>, CancellationToken, Task<UpdateDownloadResult>> download)
    {
        _download = download;
        Text = UiText.UpdateDownloadingTitle;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(520, 150);
        BackColor = Color.FromArgb(28, 28, 28);
        ForeColor = Color.FromArgb(235, 235, 235);
        Font = new Font("Segoe UI", 9f);

        _statusLabel.Location = new Point(18, 18);
        _statusLabel.Size = new Size(484, 24);
        _statusLabel.Text = UiText.UpdatePreparingDownload;
        Controls.Add(_statusLabel);

        _progressBar.Location = new Point(18, 52);
        _progressBar.Size = new Size(484, 24);
        Controls.Add(_progressBar);

        _cancelButton.Text = UiText.Cancel;
        _cancelButton.Location = new Point(410, 100);
        _cancelButton.Size = new Size(92, 30);
        _cancelButton.Click += (_, _) => _cts.Cancel();
        Controls.Add(_cancelButton);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_started)
            return;
        _started = true;
        var progress = new Progress<UpdateDownloadProgress>(p =>
        {
            if (IsDisposed)
                return;
            _progressBar.Style = p.TotalBytes is > 0 ? ProgressBarStyle.Continuous : ProgressBarStyle.Marquee;
            if (p.TotalBytes is > 0)
                _progressBar.Value = Math.Clamp(p.Percent, 0, 100);
            _statusLabel.Text = UiText.UpdateDownloadProgress(FormatBytes(p.BytesReceived), p.TotalBytes.HasValue ? FormatBytes(p.TotalBytes.Value) : "?", p.Percent);
        });

        try
        {
            Result = await _download(progress, _cts.Token);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (OperationCanceledException)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, UiText.UpdateDownloadFailed(ex.Message), UiText.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            DialogResult = DialogResult.Abort;
            Close();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_started && DialogResult == DialogResult.None)
            _cts.Cancel();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _cts.Dispose();
        base.Dispose(disposing);
    }

    private static string FormatBytes(long value)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        double size = Math.Max(0, value);
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return $"{size:0.##} {units[unit]}";
    }
}
