namespace WinPicker;

public sealed class DownloadCompleteForm : Form
{
    private readonly string _filePath;

    public DownloadCompleteForm(UpdateDownloadResult result)
    {
        _filePath = result.FilePath;
        Text = UiText.UpdateDownloadCompleteTitle;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(560, 180);
        BackColor = Color.FromArgb(28, 28, 28);
        ForeColor = Color.FromArgb(235, 235, 235);
        Font = new Font("Segoe UI", 9f);

        var message = new Label
        {
            Text = UiText.UpdateDownloadedMessage + Environment.NewLine +
                   (result.HashAvailable ? UiText.UpdateHashVerified : UiText.UpdateHashUnavailable),
            Location = new Point(18, 18),
            Size = new Size(524, 58)
        };
        Controls.Add(message);

        var folder = CreateButton(UiText.UpdateOpenFolder, 18);
        folder.Click += (_, _) => OpenFolder();
        Controls.Add(folder);

        if (Path.GetExtension(_filePath).Equals(".exe", StringComparison.OrdinalIgnoreCase))
        {
            var run = CreateButton(UiText.UpdateRunFile, 178);
            run.Click += (_, _) => RunFile();
            Controls.Add(run);
        }

        var close = CreateButton(UiText.Close, 430);
        close.DialogResult = DialogResult.OK;
        Controls.Add(close);
        AcceptButton = close;
    }

    private Button CreateButton(string text, int x) => new()
    {
        Text = text,
        Location = new Point(x, 118),
        Size = new Size(130, 32),
        BackColor = Color.FromArgb(55, 86, 125),
        ForeColor = Color.White
    };

    private void OpenFolder()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{_filePath}\"",
                UseShellExecute = true
            });
        }
        catch { }
    }

    private void RunFile()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = _filePath, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, UiText.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
