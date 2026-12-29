using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

[System.Runtime.Versioning.SupportedOSPlatform("windows10.0.17763")]
partial class ZiqxMini
{
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hwnd, int id);

    static void SetupTray(Window widget, EventWaitHandle show)
    {
        var icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath);
        var menu = new Forms.ContextMenuStrip();
        var tray = new Forms.NotifyIcon { Text = "Ziqx Mini", Icon = icon, ContextMenuStrip = menu, Visible = true };
        void Reveal() {
            widget.Show();
            KeepVisible(widget);
            widget.Activate();
        }
        void Toggle() {
            if (widget.IsVisible) widget.Hide();
            else Reveal();
        }
        var listener = ThreadPool.RegisterWaitForSingleObject(show, (_,_) =>
            widget.Dispatcher.InvokeAsync(Reveal), null, Timeout.Infinite, false);
        menu.Items.Add("Show / hide widget", null, (_,_) => Toggle());
        menu.Items.Add("Attendance", null, (_,_) => ((Button)widget.FindName("Attendance")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
        menu.Items.Add("Settings", null, (_,_) => {
            Reveal();
            if (!((Border)widget.FindName("Options")).IsVisible)
                ((Button)widget.FindName("Settings")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quit Ziqx Mini", null, (_,_) => widget.Close());
        tray.MouseClick += (_,e) => { if (e.Button == Forms.MouseButtons.Left) Toggle(); };
        ((Button)widget.FindName("Exit")).Click += (_,_) => widget.Hide();
        widget.ShowInTaskbar = false;
        IntPtr handle = IntPtr.Zero;
        widget.SourceInitialized += (_,_) => {
            handle = new WindowInteropHelper(widget).Handle;
            if (!RegisterHotKey(handle, 1, 0x4006, 0x5A)) { // Ctrl + Shift + Z, no repeat
                ((TextBlock)widget.FindName("Shortcut")).Text = "Unavailable";
                handle = IntPtr.Zero;
                return;
            }
            HwndSource.FromHwnd(handle).AddHook((IntPtr hwnd, int msg, IntPtr key, IntPtr data, ref bool handled) => {
                if (msg == 0x0312 && key.ToInt32() == 1) {
                    handled = true;
                    widget.Dispatcher.InvokeAsync(Toggle);
                }
                return IntPtr.Zero;
            });
        };
        widget.Closed += (_,_) => {
            if (handle != IntPtr.Zero) UnregisterHotKey(handle, 1);
            listener.Unregister(null);
            tray.Dispose();
            menu.Dispose();
            icon?.Dispose();
        };
    }

    static void SetupLayout(Window widget, string position)
    {
        string file = Path.Combine(Path.GetDirectoryName(position), "appearance.txt");
        var options = (Border)widget.FindName("Options");
        var employee = (RadioButton)widget.FindName("Employee");
        var intern = (RadioButton)widget.FindName("Intern");
        var compact = (CheckBox)widget.FindName("Compact");
        var snap = (CheckBox)widget.FindName("Snap");
        var opacity = (Slider)widget.FindName("OpacitySlider");
        var percent = (TextBlock)widget.FindName("Percent");
        var header = (Grid)widget.FindName("Header");
        var caption = (TextBlock)widget.FindName("Caption");
        var close = (Button)widget.FindName("Exit");
        try {
            if (File.Exists(file) && File.ReadAllLines(file) is [var small, var edges, var level, .. var extra]) {
                if (extra is ["4"]) intern.IsChecked = true;
                compact.IsChecked = small == "True";
                snap.IsChecked = edges != "False";
                if (int.TryParse(level, out int value)) opacity.Value = value;
            }
        } catch (IOException) {} catch (UnauthorizedAccessException) {}
        void Save() {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllLines(file, new[] {compact.IsChecked.ToString(), snap.IsChecked.ToString(), ((int)opacity.Value).ToString(), intern.IsChecked == true ? "4" : "8"});
            } catch (IOException) {} catch (UnauthorizedAccessException) {}
        }
        void Resize(bool expanded) {
            bool mini = !expanded && compact.IsChecked == true;
            header.Height = mini ? 36 : 56;
            widget.Width = mini ? 164 : 206;
            widget.Height = 2 + header.Height + (expanded ? options.Height : 0);
            caption.Visibility = close.Visibility = mini ? Visibility.Collapsed : Visibility.Visible;
            options.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        }
        void ApplyOpacity() {
            widget.Opacity = opacity.Value / 100;
            percent.Text = opacity.Value + "%";
        }
        Resize(false);
        ApplyOpacity();
        employee.Checked += (_,_) => Save();
        intern.Checked += (_,_) => Save();
        compact.Click += (_,_) => Save();
        snap.Click += (_,_) => { KeepVisible(widget); Save(); };
        opacity.ValueChanged += (_,_) => { ApplyOpacity(); Save(); };

        Rect? original = null;
        ((Border)widget.FindName("Grip")).MouseLeftButtonDown += (_,_) => {
            var before = new Point(widget.Left, widget.Top);
            widget.DragMove();
            if (before == new Point(widget.Left, widget.Top)) return;
            KeepVisible(widget, snap.IsChecked == true);
            original = null;
            SavePosition(widget, position);
        };
        ((Button)widget.FindName("Settings")).Click += (_,_) => {
            if (options.Visibility != Visibility.Visible) {
                original = new Rect(widget.Left, widget.Top, widget.Width, widget.Height);
                Resize(true);
                KeepVisible(widget);
            } else {
                var bounds = WorkArea(widget);
                var anchor = original ?? new Rect(widget.Left, widget.Top, widget.Width, widget.Height);
                Resize(false);
                widget.Left = Math.Abs(bounds.Right - anchor.Right) < 2 ? bounds.Right - widget.Width : anchor.Left;
                widget.Top = Math.Abs(bounds.Bottom - anchor.Bottom) < 2 ? bounds.Bottom - widget.Height : anchor.Top;
                KeepVisible(widget);
                SavePosition(widget, position);
            }
        };
    }
}
