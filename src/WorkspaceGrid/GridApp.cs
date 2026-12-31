using System.Runtime.InteropServices;
using System.Drawing;
namespace WorkspaceGrid;

internal sealed class GridApp : Form
{
    private Layout layout = new(2, 2);
    private readonly DesktopAdapter adapter = new();
    private readonly NotifyIcon tray = new();
    private readonly Form hud = new()
    {
        FormBorderStyle = FormBorderStyle.None,
        StartPosition = FormStartPosition.Manual,
        TopMost = true,
        ShowInTaskbar = false,
        BackColor = Color.FromArgb(28, 34, 44),
        Size = new Size(270, 185)
    };
    private readonly Label text = new()
    {
        Dock = DockStyle.Fill,
        ForeColor = Color.White,
        Font = new Font("Consolas", 12),
        TextAlign = ContentAlignment.MiddleCenter
    };
    private Native.HookProc? callback;
    private nint hook;
    private bool mode, busy;
    private nint rememberedWindow;
    private readonly ToolStripMenuItem statusItem = new("Status") { Enabled = false };

    public GridApp()
    {
        ShowInTaskbar = false;
        WindowState = FormWindowState.Minimized;
        Opacity = 0;
        hud.Controls.Add(text);
        var menu = new ContextMenuStrip();
        menu.Items.Add(statusItem);
        menu.Items.Add(new ToolStripSeparator());
        foreach (var (r, c) in new[] { (2, 2), (2, 3), (3, 2), (2, 4), (4, 2), (3, 3) })
        {
            var item = new ToolStripMenuItem($"{r} x {c}") { Checked = r == 2 && c == 2 };
            item.Click += (_, _) =>
            {
                layout = new(r, c);
                foreach (ToolStripItem entry in menu.Items)
                    if (entry is ToolStripMenuItem m && m.Text.Contains(" x "))
                        m.Checked = ReferenceEquals(m, item);
                RefreshHud();
            };
            menu.Items.Add(item);
        }
        menu.Items.Add("Exit", null, (_, _) => Close());
        tray.Icon = SystemIcons.Application;
        tray.Text = "Workspace Grid (experimental)";
        tray.Visible = true;
        tray.ContextMenuStrip = menu;
        Shown += (_, _) =>
        {
            Hide();
            statusItem.Text = adapter.Status;
            if (!Native.RegisterHotKey(Handle, 1, Native.MOD_ALT | Native.MOD_NOREPEAT, 0x20))
                MessageBox.Show("Alt+Space unavailable. Exit and free this shortcut.");
        };
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY && m.WParam == 1) { Toggle(); return; }
        base.WndProc(ref m);
    }

    private void Toggle()
    {
        if (mode) { ExitMode(); return; }
        if (!adapter.Ready)
        {
            tray.ShowBalloonTip(2500, "Workspace Grid", adapter.Status, ToolTipIcon.Warning);
            return;
        }
        rememberedWindow = Native.GetForegroundWindow();
        mode = true;
        callback = Hook;
        hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, callback, 0, 0);
        if (hook == 0) { ExitMode(); return; }
        RefreshHud();
        hud.Show();
    }

    private nint Hook(int code, nint wp, nint lp)
    {
        if (code < 0 || !mode) return Native.CallNextHookEx(hook, code, wp, lp);
        int key = Marshal.ReadInt32(lp);
        bool pressed = wp == Native.WM_KEYDOWN || wp == Native.WM_SYSKEYDOWN;
        if (Native.Down(Native.VK_CONTROL) || Native.Down(Native.VK_MENU) ||
            Native.Down(Native.VK_LWIN) || Native.Down(Native.VK_RWIN))
            return Native.CallNextHookEx(hook, code, wp, lp);
        bool handled = key is 0x48 or 0x4A or 0x4B or 0x4C or
            0x25 or 0x26 or 0x27 or 0x28 or 0x1B or 0x0D or >= 0x31 and <= 0x39;
        if (!handled) return Native.CallNextHookEx(hook, code, wp, lp);
        if (pressed)
        {
            bool shift = Native.Down(Native.VK_SHIFT);
            BeginInvoke(new Action(() => HandleKey(key, shift)));
        }
        return 1;
    }

    private void HandleKey(int key, bool shift)
    {
        if (!mode || busy) return;
        if (key is 0x1B or 0x0D) { ExitMode(); return; }
        Direction? dir = key switch
        {
            0x48 or 0x25 => Direction.Left,
            0x4A or 0x28 => Direction.Down,
            0x4B or 0x26 => Direction.Up,
            0x4C or 0x27 => Direction.Right,
            _ => null
        };
        try
        {
            busy = true;
            var (index, count) = adapter.Snapshot();
            if (index >= layout.Count)
            {
                SetMessage("Outside configured grid");
                return;
            }
            int? target = dir.HasValue ? layout.Target(index, dir.Value)
                : key >= 0x31 && key <= 0x39 ? key - 0x31 : null;
            // The grid defines the shape; Windows defines how many cells exist.
            if (target is null || target.Value < 0 || target.Value >= layout.Count || target.Value >= count)
            {
                RefreshHud();
                return;
            }
            if (shift && dir.HasValue) adapter.Follow(rememberedWindow, target.Value);
            else adapter.SwitchTo(target.Value);
            var (actual, _) = adapter.Snapshot();
            if (actual != target.Value) SetMessage("Desktop switch not confirmed");
            else RefreshHud();
        }
        catch (Exception ex) { SetMessage(ex.Message); }
        finally { busy = false; }
    }

    private void SetMessage(string message)
    {
        text.Text = message;
        statusItem.Text = message;
    }

    private void RefreshHud()
    {
        try
        {
            var (index, count) = adapter.Snapshot();
            var lines = new List<string> { $"{layout.Rows} x {layout.Columns}   Esc: exit" };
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
        hud.Location = new Point(20, 20);
    }

    private void ExitMode()
    {
        mode = false;
        if (hook != 0) { Native.UnhookWindowsHookEx(hook); hook = 0; }
        callback = null;
        hud.Hide();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        ExitMode();
        Native.UnregisterHotKey(Handle, 1);
        tray.Visible = false;
        tray.Dispose();
        hud.Dispose();
        adapter.Dispose();
        base.OnFormClosing(e);
    }
}
