using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Wpf;

[assembly: AssemblyTitle("Ziqx Mini")]
[assembly: AssemblyProduct("Ziqx Mini")]
[assembly: AssemblyDescription("Unofficial Workforce widget")]

[System.Runtime.Versioning.SupportedOSPlatform("windows10.0.17763")]
class ZiqxMini
{
    const string Url = "https://ziqx.cc/console?tab=workforce";
    const string OpenAttendance = @"(() => {
        if (location.origin !== 'https://workforce.ziqx.cc' || location.pathname !== '/me') return;
        let tries = 0;
        const wait = setInterval(() => {
            const link = [...document.links].find(a => a.origin === location.origin &&
                a.pathname === '/me' && a.hash === '#attendance');
            if (++tries >= 60 || link) clearInterval(wait);
            if (link && link.href !== location.href) link.click();
        }, 200);
    })()";
    const string Read = @"(() => {
        if (location.origin !== 'https://workforce.ziqx.cc' || location.pathname !== '/me') return null;
        const items = document.querySelectorAll('[role=timer][aria-label=""Time worked today""]');
        return items.length === 1 && items[0].checkVisibility() ? items[0].textContent.trim() : null;
    })()";

    static void KeepVisible(Window widget)
    {
        var source = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(widget).Handle);
        var area = System.Windows.Forms.Screen.FromHandle(source.Handle).WorkingArea;
        var bounds = Rect.Transform(new Rect(area.X, area.Y, area.Width, area.Height),
            source.CompositionTarget.TransformFromDevice);
        widget.Left = Math.Max(bounds.Left, Math.Min(widget.Left, bounds.Right - widget.Width));
        widget.Top = Math.Max(bounds.Top, Math.Min(widget.Top, bounds.Bottom - widget.Height));
    }

    static void RestorePosition(Window widget, string file)
    {
        widget.Left = SystemParameters.WorkArea.Right - widget.Width - 20;
        widget.Top = SystemParameters.WorkArea.Bottom - widget.Height - 20;
        try {
            if (!File.Exists(file)) return;
            var point = Point.Parse(File.ReadAllText(file));
            if (Math.Abs(point.X) < 1000000 && Math.Abs(point.Y) < 1000000) {
                widget.Left = point.X;
                widget.Top = point.Y;
            }
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
          catch (FormatException) { } catch (InvalidOperationException) { } catch (OverflowException) { }
    }

    static void SavePosition(Window widget, string file)
    {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, new Point(widget.Left, widget.Top).ToString(System.Globalization.CultureInfo.InvariantCulture));
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    static void SetupSettings(Window widget)
    {
        var github = (Button)widget.FindName("GitHub");
        github.Click += (s,e) => {
            const string url = "https://github.com/razi-vayalkara/ziqx-mini";
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show(widget, url, "Could not open browser"); }
        };
        var options = (Border)widget.FindName("Options");
        var startup = (CheckBox)widget.FindName("Startup");
        var shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Ziqx Mini.lnk");
        ((Button)widget.FindName("Settings")).Click += (s,e) => {
            bool expand = options.Visibility != Visibility.Visible;
            startup.IsChecked = File.Exists(shortcut);
            options.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
            widget.Height += expand ? options.Height : -options.Height;
            if (expand) KeepVisible(widget);
        };
        startup.Click += (s,e) => {
            try {
                if (startup.IsChecked == true) {
                    dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                    dynamic link = shell.CreateShortcut(shortcut);
                    link.TargetPath = Environment.ProcessPath;
                    link.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
                    link.Arguments = "--startup";
                    link.IconLocation = link.TargetPath + ",0";
                    link.Description = "Ziqx Mini";
                    link.Save();
                } else File.Delete(shortcut);
            } catch (Exception error) {
                MessageBox.Show(widget, error.Message, "Could not change Windows startup");
            }
            startup.IsChecked = File.Exists(shortcut);
        };
    }

    [STAThread]
    static void Main(string[] args)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        var widget = (Window)XamlReader.Load(Assembly.GetExecutingAssembly().GetManifestResourceStream("Timer.xaml"));
        var caption = (TextBlock)widget.FindName("Caption");
        var clock = (TextBlock)widget.FindName("Clock");
        using (var icon = Assembly.GetExecutingAssembly().GetManifestResourceStream("ZiqxMini.ico")) {
            var decoder = new System.Windows.Media.Imaging.IconBitmapDecoder(icon,
                System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            widget.Icon = decoder.Frames[decoder.Frames.Count - 1];
        }
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var data = Path.Combine(local, "ZiqxMini");
        // Reuse the original WebView2 profile and position for existing installations.
        var legacy = Path.Combine(local, "ZiqxTimer");
        if (!Directory.Exists(data) && Directory.Exists(legacy)) data = legacy;
        bool smoke = Array.IndexOf(args, "--smoke-test") >= 0;
        if (smoke) data = Path.Combine(Path.GetTempPath(), "ZiqxMiniTest-" + Guid.NewGuid());
        var position = Path.Combine(data, "position.txt");
        RestorePosition(widget, position);
        widget.SourceInitialized += (s,e) => KeepVisible(widget);
        ((Border)widget.FindName("Grip")).MouseLeftButtonDown += (s,e) => {
            widget.DragMove();
            KeepVisible(widget);
            SavePosition(widget, position);
        };
        ((Button)widget.FindName("Exit")).Click += (s,e) => widget.Close();
        SetupSettings(widget);
        Uninstall removal = null;
        ((Button)widget.FindName("Uninstall")).Click += (s,e) => {
            try {
                var plan = new Uninstall(local, Environment.GetFolderPath(Environment.SpecialFolder.Startup), Environment.ProcessPath);
                if (MessageBox.Show(widget, plan.Prompt, "Uninstall Ziqx Mini?", MessageBoxButton.YesNo,
                    MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                removal = plan;
                widget.Close();
            } catch (Exception error) {
                MessageBox.Show(widget, error.Message, "Cannot start uninstall");
            }
        };

        var web = new WebView2 { CreationProperties = new CoreWebView2CreationProperties {
            UserDataFolder = data
        }};
        var page = new Window { Title = "Ziqx Mini · Workforce", Icon = widget.Icon, Content = web, Width = 1000, Height = 720,
            WindowStartupLocation = WindowStartupLocation.CenterScreen };
        page.Closing += (s,e) => { e.Cancel = true; page.Hide(); };
        // Keep Workforce loaded so opening Attendance never interrupts the clock.
        Window attendance = null;
        ((Button)widget.FindName("Attendance")).Click += async (s,e) => {
            if (attendance == null) {
                var view = new WebView2 { CreationProperties = web.CreationProperties };
                attendance = new Window { Title = "Ziqx Mini · Attendance", Icon = widget.Icon, Content = view, Width = 1000, Height = 720,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen };
                attendance.Closed += (sender,args) => { view.Dispose(); attendance = null; };
                attendance.Show();
                try {
                    await view.EnsureCoreWebView2Async();
                    await view.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(OpenAttendance);
                    view.Source = new Uri(Url);
                } catch (Exception error) {
                    if (view.IsLoaded) MessageBox.Show(error.Message, "Could not open Attendance");
                }
                return;
            }
            var browser = (WebView2)attendance.Content;
            if (browser.Source == new Uri(Url)) browser.Reload();
            else if (browser.Source != null) browser.Source = new Uri(Url);
            if (attendance.WindowState == WindowState.Minimized) attendance.WindowState = WindowState.Normal;
            attendance.Activate();
        };

        var frames = new System.Collections.Generic.List<Microsoft.Web.WebView2.Core.CoreWebView2Frame>();
        var poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        bool busy = false, first = true;
        poll.Tick += async (s,e) => {
            if (busy) return;
            busy = true;
            string value = null;
            try {
                foreach (var frame in frames.ToArray()) {
                    value = (await frame.ExecuteScriptAsync(Read)).Trim('"');
                    if (value != "null") break;
                }
            }
            catch (InvalidOperationException) { } catch (System.Runtime.InteropServices.COMException) { }
            finally { busy = false; }
            TimeSpan time;
            bool ok = TimeSpan.TryParseExact(value, @"hh\:mm\:ss", null, out time);
            caption.Text = ok ? "Time worked  ·  8h goal" : "Waiting for Workforce";
            clock.Text = ok ? value : "--:--:--";
            if (ok && first) { first = false; page.Hide(); }
        };
        widget.Loaded += async (s,e) => {
            bool autoStart = smoke || Array.IndexOf(args, "--startup") >= 0;
            if (autoStart) { page.ShowActivated = false; page.WindowState = WindowState.Minimized; }
            page.Show();
            try {
                await web.EnsureCoreWebView2Async();
                if (smoke) {
                    Environment.ExitCode = await web.ExecuteScriptAsync("1+1") == "2" ? 0 : 1;
                    widget.Close();
                    return;
                }
                web.CoreWebView2.FrameCreated += (sender,args) => {
                    var frame = args.Frame;
                    frames.Add(frame);
                    frame.Destroyed += (source,ev) => frames.Remove(frame);
                };
                web.Source = new Uri(Url);
                poll.Start();
                if (autoStart) {
                    await System.Threading.Tasks.Task.Delay(15000);
                    if (first && page.IsVisible) page.WindowState = WindowState.Normal;
                }
            } catch (Exception error) {
                if (smoke) Environment.ExitCode = 1;
                else MessageBox.Show(error.Message, "Could not start Workforce");
                widget.Close();
            }
        };
        widget.Closed += (s,e) => { poll.Stop(); attendance?.Close(); web.Dispose(); };
        app.Run(widget);
        if (removal != null) {
            try { removal.Run(); }
            catch (Exception error) {
                MessageBox.Show("Close any other copies and retry.\n\n" + error.Message, "Uninstall incomplete");
            }
        }
    }
}
