namespace WinPicker;

/// <summary>
/// Moves the cursor to the configured target monitor after the mouse position
/// has remained unchanged for the configured interval.
/// </summary>
internal sealed class CursorIdleCenterManager : IDisposable
{
    private readonly AppSettings _settings;
    private readonly Logger _logger;
    private readonly Func<Screen> _resolveTargetScreen;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };

    private Point _lastPosition;
    private DateTime _lastMovementUtc;
    private bool _disposed;

    public CursorIdleCenterManager(AppSettings settings, Logger logger, Func<Screen> resolveTargetScreen)
    {
        _settings = settings;
        _logger = logger;
        _resolveTargetScreen = resolveTargetScreen;
        _lastPosition = Cursor.Position;
        _lastMovementUtc = DateTime.UtcNow;
        _timer.Tick += OnTick;
        ApplySettings();
    }

    public void ApplySettings()
    {
        if (_disposed)
            return;

        ResetIdleTracking();
        if (_settings.MoveCursorToTargetCenterAfterIdle)
        {
            if (!_timer.Enabled)
                _timer.Start();
            _logger.Info($"Idle cursor centering enabled. minutes={Math.Clamp(_settings.CursorIdleCenterMinutes, 1, 120)}");
        }
        else
        {
            _timer.Stop();
            _logger.Info("Idle cursor centering disabled.");
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        try
        {
            if (_disposed || !_settings.MoveCursorToTargetCenterAfterIdle)
                return;

            var current = Cursor.Position;
            if (current != _lastPosition)
            {
                _lastPosition = current;
                _lastMovementUtc = DateTime.UtcNow;
                return;
            }

            var idleMinutes = Math.Clamp(_settings.CursorIdleCenterMinutes, 1, 120);
            if (DateTime.UtcNow - _lastMovementUtc < TimeSpan.FromMinutes(idleMinutes))
                return;

            var target = _resolveTargetScreen();
            var bounds = target.Bounds;
            var center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
            Cursor.Position = center;

            // Start a new idle period so the cursor is not moved repeatedly every second.
            _lastPosition = center;
            _lastMovementUtc = DateTime.UtcNow;
            _logger.Info($"Mouse idle timeout moved cursor to target monitor center. device=\"{target.DeviceName}\" x={center.X} y={center.Y} minutes={idleMinutes}");
        }
        catch (Exception ex)
        {
            _logger.Error("Idle cursor centering tick failed.", ex);
            ResetIdleTracking();
        }
    }

    private void ResetIdleTracking()
    {
        _lastPosition = Cursor.Position;
        _lastMovementUtc = DateTime.UtcNow;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTick;
        _timer.Dispose();
    }
}
