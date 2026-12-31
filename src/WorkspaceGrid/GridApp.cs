using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;
namespace WorkspaceGrid;

internal sealed class GridApp : Form
{
    private Layout layout = LoadLayout();
    private readonly DesktopAdapter adapter = new();
    private readonly NotifyIcon tray = new();
    private readonly Form hud = new() { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, TopMost = true, ShowInTaskbar = false, BackColor = Color.FromArgb(28, 34, 44), Size = new Size(275, 190) };
    private readonly Label text = new() { Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Consolas", 12), TextAlign = ContentAlignment.MiddleCenter };
    private readonly System.Windows.Forms.Timer hudTimer = new() { Interval = 1000 };
    private readonly ToolStripMenuItem statusItem = new("Status") { Enabled = false };
    private Native.HookProc? callback;
    private nint hook;
    private readonly HashSet<int> heldArrows = new();
    private int pendingActions;
    private bool busy;
    private const int WM_KEYUP = 0x101, WM_SYSKEYUP = 0x105;
    private const int VK_LEFT = 0x25, VK_UP = 0x26, VK_RIGHT = 0x27, VK_DOWN = 0x28;
    private static readonly string SettingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WorkspaceGrid", "settings.json");

    private sealed class Settings { public int Rows { get; set; } = 2; public int Columns { get; set; } = 2; }
    private static Layout LoadLayout()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var saved = JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsPath));
                if (saved != null)
                {
                    var result = new Layout(saved.Rows, saved.Columns);
                    if (result.Valid) return result;
                }
            }
        }
        catch (Exception) { /* Invalid settings: fall back to 2x2. */ }
        return new Layout(2, 2);
    }
    private void SaveLayout()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new Settings { Rows = layout.Rows, Columns = layout.Columns }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) { statusItem.Text = "Could not save layout: " + ex.Message; }
    }

    public GridApp()
    {
        ShowInTaskbar = false; WindowState = FormWindowState.Minimized; Opacity = 0;
        hud.Controls.Add(text);
        hudTimer.Tick += (_, _) => { hudTimer.Stop(); hud.Hide(); };
        var menu = new ContextMenuStrip();
        menu.Items.Add(statusItem);
        menu.Items.Add(new ToolStripSeparator());
        foreach (var (r, c) in new[] { (2, 2), (2, 3), (3, 2), (2, 4), (4, 2), (3, 3) })
        {
            var item = new ToolStripMenuItem($"{r} x {c}") { Checked = r == layout.Rows && c == layout.Columns };
            item.Click += (_, _) =>
            {
                layout = new Layout(r, c);
                SaveLayout();
                foreach (ToolStripItem entry in menu.Items)
                    if (entry is ToolStripMenuItem m && m.Text.Contains(" x ")) m.Checked = ReferenceEquals(m, item);
                RefreshHud(); ShowHudUntilRelease();
            };
            menu.Items.Add(item);
        }
        menu.Items.Add("Exit", null, (_, _) => Close());
        tray.Icon = SystemIcons.Application;
        tray.Text = "Workspace Grid (experimental)";
        tray.Visible = true; tray.ContextMenuStrip = menu;
        Shown += (_, _) =>
        {
            Hide(); statusItem.Text = adapter.Status;
            callback = Hook;
            hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, callback, 0, 0);
            if (hook == 0) MessageBox.Show("Unable to install keyboard hook. Workspace shortcuts are unavailable.");
        };
    }

    private static bool IsArrow(int key) => key is VK_LEFT or VK_RIGHT or VK_UP or VK_DOWN;
    private nint Hook(int code, nint wp, nint lp)
    {
        if (code < 0) return Native.CallNextHookEx(hook, code, wp, lp);
        int key = Marshal.ReadInt32(lp);
        if (!IsArrow(key)) return Native.CallNextHookEx(hook, code, wp, lp);
        bool down = wp == Native.WM_KEYDOWN || wp == Native.WM_SYSKEYDOWN;
        bool up = wp == WM_KEYUP || wp == WM_SYSKEYUP;
        if (!down && !up) return Native.CallNextHookEx(hook, code, wp, lp);
        bool chord = Native.Down(Native.VK_CONTROL) &&
            (Native.Down(Native.VK_LWIN) || Native.Down(Native.VK_RWIN)) &&
            !Native.Down(Native.VK_MENU);
        if (down && chord)
        {
            if (heldArrows.Add(key))
            {
                bool follow = Native.Down(Native.VK_SHIFT);
                nint foreground = Native.GetForegroundWindow();
                Interlocked.Increment(ref pendingActions);
                try { BeginInvoke(new Action(() => ProcessKey(key, follow, foreground))); }
                catch (InvalidOperationException) { Interlocked.Decrement(ref pendingActions); }
            }
            return 1;
        }
        if (up && heldArrows.Remove(key))
        {
            try { BeginInvoke(new Action(StartHudCountdown)); }
            catch (InvalidOperationException) { }
            return 1;
        }
        return Native.CallNextHookEx(hook, code, wp, lp);
    }
    private void ProcessKey(int key, bool follow, nint foreground)
    {
        try
        {
            if (busy) return;
            busy = true;
            if (!adapter.Ready) { SetMessage(adapter.Status); return; }
            Direction direction = key switch
            {
                VK_LEFT => Direction.Left, VK_RIGHT => Direction.Right,
                VK_UP => Direction.Up, VK_DOWN => Direction.Down,
                _ => throw new ArgumentOutOfRangeException(nameof(key))
            };
            var (index, count) = adapter.Snapshot();
            if (index >= layout.Count) { SetMessage("Outside configured grid"); return; }
            int? target = layout.Target(index, direction);
            if (target is null || target.Value >= count) { RefreshHud(); return; }
            if (follow) adapter.Follow(foreground, target.Value);
            else adapter.SwitchTo(target.Value);
            var (actual, _) = adapter.Snapshot();
            if (actual != target.Value) SetMessage("Desktop switch not confirmed");
            else RefreshHud();
        }
        catch (Exception ex) { SetMessage(ex.Message); }
        finally
        {
            busy = false;
            Interlocked.Decrement(ref pendingActions);
            ShowHudUntilRelease();
        }
    }
    private void SetMessage(string message) { text.Text = message; statusItem.Text = message; }
    private void CenterHud()
    {
        // Center on the monitor containing the mouse pointer, not the primary monitor.
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        hud.Location = new Point(area.Left + (area.Width - hud.Width) / 2,
                                 area.Top + (area.Height - hud.Height) / 2);
    }
    private void RefreshHud()
    {
        try
        {
            var (index, count) = adapter.Snapshot();
            var lines = new List<string> { $"{layout.Rows} x {layout.Columns}" };
            for (int r = 0; r < layout.Rows; r++)
            {
                var cells = new List<string>();
                for (int c = 0; c < layout.Columns; c++)
                {
                    int i = r * layout.Columns + c;
                    cells.Add(i >= count ? $"({i + 1})" : i == index ? $"[{i + 1}]" : $" {i + 1} ");
                }
                lines.Add(string.Join(" ", cells));
            }
            if (index >= layout.Count) lines.Add("Outside configured grid");
            else if (count < layout.Count) lines.Add($"{count} desktops; ( ) unavailable");
            text.Text = string.Join("\n", lines);
        }
        catch (Exception ex) { text.Text = ex.Message; }
        CenterHud();
    }
    private void ShowHudUntilRelease()
    {
        hudTimer.Stop(); CenterHud();
        if (!hud.Visible) hud.Show();
        if (heldArrows.Count == 0 && Volatile.Read(ref pendingActions) == 0) hudTimer.Start();
    }
    private void StartHudCountdown()
    {
        hudTimer.Stop();
        if (heldArrows.Count == 0 && Volatile.Read(ref pendingActions) == 0 && hud.Visible) hudTimer.Start();
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (hook != 0) { Native.UnhookWindowsHookEx(hook); hook = 0; }
        callback = null;
        hudTimer.Stop(); hudTimer.Dispose();
        tray.Visible = false; tray.Dispose(); hud.Dispose(); adapter.Dispose();
        base.OnFormClosing(e);
    }
}
