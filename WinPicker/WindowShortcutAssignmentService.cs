namespace WinPicker;

public sealed class WindowShortcutAssignmentService
{
    private readonly object _sync = new();
    private readonly Logger _logger;
    private readonly Dictionary<int, Assignment> _assignmentsBySlot = new();

    public WindowShortcutAssignmentService(Logger logger)
    {
        _logger = logger;
    }

    public void Update(IReadOnlyList<WindowInfo> windows)
    {
        lock (_sync)
        {
            var matchedHandles = new HashSet<IntPtr>();
            var currentByHandle = windows
                .Where(window => window.Handle != IntPtr.Zero)
                .GroupBy(window => window.Handle)
                .ToDictionary(group => group.Key, group => group.First());

            foreach (var slot in _assignmentsBySlot.Keys.OrderBy(value => value).ToArray())
            {
                var assignment = _assignmentsBySlot[slot];
                if (currentByHandle.TryGetValue(assignment.Identity.Handle, out var current) && assignment.Identity.Matches(current))
                {
                    assignment.CurrentWindow = current;
                    matchedHandles.Add(current.Handle);
                    _logger.Debug($"Reused shortcut slot. slot={WindowShortcutKey.GetLabel(slot)} hwnd=0x{current.Handle.ToInt64():X} pid={current.ProcessId}");
                    continue;
                }

                _logger.Debug($"Released shortcut slot. slot={WindowShortcutKey.GetLabel(slot)} hwnd=0x{assignment.Identity.Handle.ToInt64():X}");
                _assignmentsBySlot.Remove(slot);
            }

            foreach (var window in windows)
            {
                if (window.Handle == IntPtr.Zero || matchedHandles.Contains(window.Handle))
                    continue;

                var freeSlot = FindFirstFreeSlot();
                if (freeSlot < 0)
                {
                    _logger.Debug($"Shortcut slot unavailable because the 35-window limit was reached. hwnd=0x{window.Handle.ToInt64():X} pid={window.ProcessId}");
                    continue;
                }

                _assignmentsBySlot[freeSlot] = new Assignment(WindowIdentity.From(window), window);
                matchedHandles.Add(window.Handle);
                _logger.Debug($"Assigned new shortcut slot. slot={WindowShortcutKey.GetLabel(freeSlot)} hwnd=0x{window.Handle.ToInt64():X} pid={window.ProcessId}");
            }
        }
    }

    public string? GetLabel(WindowInfo window)
    {
        var slot = GetSlot(window);
        return slot.HasValue ? WindowShortcutKey.GetLabel(slot.Value) : null;
    }

    public string? GetChordLabel(WindowInfo window)
    {
        var slot = GetSlot(window);
        return slot.HasValue ? WindowShortcutKey.GetChordLabel(slot.Value) : null;
    }

    public int? GetSlot(WindowInfo window)
    {
        lock (_sync)
        {
            foreach (var pair in _assignmentsBySlot)
            {
                if (pair.Value.Identity.Matches(window))
                    return pair.Key;
            }
        }

        return null;
    }

    public WindowInfo? GetWindowBySlot(int slot)
    {
        lock (_sync)
        {
            if (!_assignmentsBySlot.TryGetValue(slot, out var assignment))
                return null;

            var window = assignment.CurrentWindow;
            if (!assignment.Identity.IsStillValid())
                return null;

            return window;
        }
    }

    public void Clear()
    {
        lock (_sync)
            _assignmentsBySlot.Clear();
    }

    private int FindFirstFreeSlot()
    {
        for (var slot = 0; slot < WindowShortcutKey.MaximumAssignedWindows; slot++)
        {
            if (!_assignmentsBySlot.ContainsKey(slot))
                return slot;
        }

        return -1;
    }

    private sealed class Assignment
    {
        public Assignment(WindowIdentity identity, WindowInfo currentWindow)
        {
            Identity = identity;
            CurrentWindow = currentWindow;
        }

        public WindowIdentity Identity { get; }
        public WindowInfo CurrentWindow { get; set; }
    }

    private sealed record WindowIdentity(IntPtr Handle, int ProcessId, string ProcessName, string ClassName)
    {
        public static WindowIdentity From(WindowInfo window) => new(
            window.Handle,
            window.ProcessId,
            window.ProcessName ?? string.Empty,
            window.ClassName ?? string.Empty);

        public bool Matches(WindowInfo window)
        {
            return Handle == window.Handle &&
                   ProcessId == window.ProcessId &&
                   string.Equals(ProcessName, window.ProcessName, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(ClassName, window.ClassName, StringComparison.Ordinal);
        }

        public bool IsStillValid()
        {
            if (Handle == IntPtr.Zero || !NativeMethods.IsWindow(Handle))
                return false;

            NativeMethods.GetWindowThreadProcessId(Handle, out var liveProcessId);
            if ((int)liveProcessId != ProcessId)
                return false;

            try
            {
                var classBuilder = new System.Text.StringBuilder(256);
                var liveClassName = NativeMethods.GetClassName(Handle, classBuilder, classBuilder.Capacity) > 0
                    ? classBuilder.ToString()
                    : string.Empty;
                if (!string.Equals(ClassName, liveClassName, StringComparison.Ordinal))
                    return false;

                using var process = System.Diagnostics.Process.GetProcessById(ProcessId);
                return string.Equals(ProcessName, process.ProcessName, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}
