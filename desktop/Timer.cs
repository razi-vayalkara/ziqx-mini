using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Net.NetworkInformation;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Wpf;

[System.Runtime.Versioning.SupportedOSPlatform("windows10.0.17763")]
partial class ZiqxMini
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
        if (document.__miniRefreshing) return null;
        const items = document.querySelectorAll('[role=timer][aria-label=""Time worked today""]');
        if (items.length !== 1 || !items[0].checkVisibility()) return null;
        const timer = items[0], time = timer.textContent.trim();
        const section = timer.closest('section');
        if (!section || time === '00:00:00') return time;
        // A stopped clock can also mean a break. Only use today's timer card.
        const lines = section.innerText.split(/\n/).map(s => s.trim());
        const active = lines.some(s => /^(take a break|finish day|on (?:a )?break|resume|end break|back to work)\b/i.test(s));
        const done = lines.some(s => /^(clocked out|checked out|day (?:finished|completed)|finished (?:for )?(?:the day|today)|done for today|start day|clock in$)\b/i.test(s));
        return !active && done ? 'done:' + time : time;
    })()";

    const double EdgeGap = 8;
    static Rect WorkArea(Window widget)
    {
        var source = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(widget).Handle);
        var area = System.Windows.Forms.Screen.FromHandle(source.Handle).WorkingArea;
        var bounds = Rect.Transform(new Rect(area.X, area.Y, area.Width, area.Height),
            source.CompositionTarget.TransformFromDevice);
        if (((CheckBox)widget.FindName("Snap")).IsChecked == true)
            bounds.Inflate(-EdgeGap, -EdgeGap);
        return bounds;
    }

    static void KeepVisible(Window widget, bool snap = false)
    {
        var bounds = WorkArea(widget);
        double Clamp(double value, double min, double max) {
            if (snap && value <= min + (12 - EdgeGap)) return min;
            if (snap && value >= max - (12 - EdgeGap)) return max;
            return Math.Max(min, Math.Min(value, max));
        }
        widget.Left = Clamp(widget.Left, bounds.Left, bounds.Right - widget.Width);
        widget.Top = Clamp(widget.Top, bounds.Top, bounds.Bottom - widget.Height);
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

    static void SetupSettings(Window widget, string position)
    {
        var github = (Button)widget.FindName("GitHub");
        github.Click += (s,e) => {
            const string url = "https://github.com/razi-vayalkara/ziqx-mini";
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show(widget, url, "Could not open browser"); }
        };

        var startup = (CheckBox)widget.FindName("Startup");
        var shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Ziqx Mini.lnk");
        ((Button)widget.FindName("Settings")).Click += (s,e) => startup.IsChecked = File.Exists(shortcut);
        SetupLayout(widget, position);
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
        bool smoke = Array.IndexOf(args, "--smoke-test") >= 0;
        string key = @"Local\ZiqxMini-" + System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
        if (smoke) key += Guid.NewGuid();
        using var show = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, key + "-show");
        using var instance = new System.Threading.Mutex(false, key);
        bool restarting = Guid.TryParseExact(Environment.GetEnvironmentVariable("ZIQX_UPDATE_ID"), "N", out _);
        try {
            if (!instance.WaitOne(restarting ? 15000 : 0)) { show.Set(); return; }
        } catch (System.Threading.AbandonedMutexException) { }

        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        var widget = (Window)XamlReader.Load(Assembly.GetExecutingAssembly().GetManifestResourceStream("Timer.xaml"));
        var caption = (TextBlock)widget.FindName("Caption");
        var clock = (TextBlock)widget.FindName("Clock");
        var normalColor = caption.Foreground;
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

        if (smoke) data = Path.Combine(Path.GetTempPath(), "ZiqxMiniTest-" + Guid.NewGuid());
        var position = Path.Combine(data, "position.txt");
        RestorePosition(widget, position);
        widget.SourceInitialized += (s,e) => KeepVisible(widget);
        if (!smoke) SetupTray(widget, show);
        SetupSettings(widget, position);
        if (!smoke) new Updates(widget);
        _ = Updates.CleanBackup();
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
        var sync = new Resync();
        Window attendance = null;
        ((Button)widget.FindName("Attendance")).Click += async (s,e) => {
            if (attendance == null) {
                var view = new WebView2 { CreationProperties = web.CreationProperties };
                attendance = new Window { Title = "Ziqx Mini · Attendance", Icon = widget.Icon, Content = view, Width = 1000, Height = 720,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen };
                attendance.Closed += (sender,args) => { view.Dispose(); attendance = null; sync.Request(DateTime.UtcNow); };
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
        Microsoft.Web.WebView2.Core.CoreWebView2Frame timerFrame = null;
        DateTime fallback = DateTime.MaxValue;
        var poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        var refresh = (Button)widget.FindName("Sync");
        var normalIcon = refresh.Foreground;
        refresh.ToolTip = "Waiting for Workforce";
        var lastSync = (TextBlock)widget.FindName("LastSync");
        var estimate = new FinishEstimate();
        var intern = (RadioButton)widget.FindName("Intern");
        void RequestSync() => widget.Dispatcher.InvokeAsync(() => sync.Request(DateTime.UtcNow));
        void PowerChanged(object sender, PowerModeChangedEventArgs e) {
            if (e.Mode == PowerModes.Resume) RequestSync();
        }
        void SessionChanged(object sender, SessionSwitchEventArgs e) {
            if (e.Reason == SessionSwitchReason.SessionUnlock) RequestSync();
        }
        void NetworkChanged(object sender, NetworkAvailabilityEventArgs e) {
            widget.Dispatcher.InvokeAsync(() => sync.ConnectionChanged(e.IsAvailable, DateTime.UtcNow));
        }
        bool busy = false, first = true;

        void SetPolling(bool fast) {
            var interval = TimeSpan.FromMilliseconds(fast ? 250 : 1000);
            if (poll.Interval != interval) poll.Interval = interval;
        }
        void ShowPending() {
            var now = DateTime.UtcNow;
            bool warn = sync.WarningDue(now);
            refresh.IsEnabled = sync.CanRefresh(now);
            refresh.Tag = sync.Offline || refresh.IsEnabled ? null : "Syncing";
            refresh.Foreground = sync.Offline || warn ? System.Windows.Media.Brushes.Orange : normalColor;
            refresh.ToolTip = sync.Offline ? "Offline · Last known reading" : "Refreshing Workforce · Time may be estimated";
            if (refresh.IsEnabled) refresh.ToolTip = "Retry sync";
            clock.Text = estimate.DuringSync(DateTime.Now, sync.Offline);
            if (warn) {
                caption.Foreground = System.Windows.Media.Brushes.Orange;
                caption.Text = sync.Offline ? "Offline" : "Check Workforce";
                refresh.ToolTip = caption.Text + " · " + lastSync.Text;
            } else if (first) caption.Text = "Connecting…";
        }
        async void Poll(object sender, EventArgs args) {
            if (busy) return;
            busy = true;
            string value = null;
            bool checkedOut = false;
            try {
                bool reload = sync.Due(DateTime.UtcNow, !first || !page.IsVisible);
                if (sync.Offline) { ShowPending(); return; }
                if (reload || (!first && DateTime.UtcNow >= fallback)) {
                    bool quick = reload && timerFrame != null && !first && fallback == DateTime.MaxValue;
                    fallback = DateTime.MaxValue;
                    SetPolling(true);
                    ShowPending();
                    if (!first && !page.IsVisible) page.Show();
                    if (quick) {
                        // Ignore the old document until navigation replaces it.
                        fallback = DateTime.UtcNow.AddSeconds(6);
                        await timerFrame.ExecuteScriptAsync(@"if (location.origin === 'https://workforce.ziqx.cc' && location.pathname === '/me') {
                            document.__miniRefreshing = true;
                            location.reload();
                        }").WaitAsync(TimeSpan.FromSeconds(1));
                        return;
                    }
                    timerFrame = null;
                    frames.Clear();
                    if (web.Source == new Uri(Url)) web.Reload();
                    else web.Source = new Uri(Url);
                    return;
                }
                foreach (var frame in frames.ToArray()) {
                    try {
                        var raw = await frame.ExecuteScriptAsync(Read).WaitAsync(TimeSpan.FromMilliseconds(750));
                        var candidate = raw?.Trim('"');
                        bool done = candidate?.StartsWith("done:", StringComparison.Ordinal) == true;
                        if (done) candidate = candidate[5..];
                        if (!TimeSpan.TryParseExact(candidate, @"hh\:mm\:ss", null, out _)) continue;
                        if (!frames.Contains(frame)) continue;
                        if (frames[0] != frame) { frames.Remove(frame); frames.Insert(0, frame); }
                        timerFrame = frame;
                        checkedOut = done;
                        value = candidate;
                        break;
                    } catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or System.Runtime.InteropServices.COMException) {
                        // Frames can disappear during navigation. Keep checking the others.
                    }
                }
            }
            catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or System.Runtime.InteropServices.COMException) {
                if (fallback != DateTime.MaxValue) fallback = DateTime.UtcNow;
            }
            finally { busy = false; }
            if (!poll.IsEnabled) return;
            if (sync.Manual && !sync.Offline) { Poll(null, EventArgs.Empty); return; }
            if (sync.Offline || !TimeSpan.TryParseExact(value, @"hh\:mm\:ss", null, out var time)) {
                sync.Missing(DateTime.UtcNow);
                if (sync.CanRefresh(DateTime.UtcNow)) SetPolling(false);
                ShowPending();
                return;
            }
            fallback = DateTime.MaxValue;
            SetPolling(false);
            if (sync.NeedsReading) lastSync.Text = "Last synced · " + DateTime.Now.ToString("h:mm:ss tt");
            sync.Received(DateTime.UtcNow);

            refresh.Tag = null;
            refresh.IsEnabled = true;
            refresh.Foreground = normalIcon;
            refresh.ToolTip = "Sync now · " + lastSync.Text;
            caption.Foreground = normalColor;
            caption.Text = estimate.Caption(time, DateTime.Now, intern.IsChecked == true ? 4 : 8, checkedOut);
            clock.Text = value;
            if (page.IsVisible) page.Hide();
            if (first) {
                first = false;
                // Workforce needs a rendered WebView during navigation.
                page.ShowActivated = false;
                page.ShowInTaskbar = false;
                page.WindowStyle = WindowStyle.ToolWindow;
                page.WindowStartupLocation = WindowStartupLocation.Manual;
                page.Left = SystemParameters.VirtualScreenLeft - page.Width - 100;
                page.WindowState = WindowState.Normal;
            }
        }
        poll.Tick += Poll;
        refresh.Click += (_,_) => {
            sync.RequestNow(DateTime.UtcNow);
            if (busy) {
                refresh.IsEnabled = false;
                refresh.Tag = "Syncing";
                SetPolling(true);
            } else Poll(null, EventArgs.Empty);
        };
        bool initialized = false;
        widget.Loaded += async (s,e) => {
            if (initialized) return;
            initialized = true;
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
                    frame.Destroyed += (source,ev) => {
                        frames.Remove(frame);
                        if (timerFrame == frame) timerFrame = null;
                    };
                };
                web.Source = new Uri(Url);
                SystemEvents.PowerModeChanged += PowerChanged;
                SystemEvents.SessionSwitch += SessionChanged;
                NetworkChange.NetworkAvailabilityChanged += NetworkChanged;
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
        widget.Closed += (s,e) => {
            if (poll.IsEnabled) {
                SystemEvents.PowerModeChanged -= PowerChanged;
                SystemEvents.SessionSwitch -= SessionChanged;
                NetworkChange.NetworkAvailabilityChanged -= NetworkChanged;
            }
            poll.Stop();
            attendance?.Close();
            web.Dispose();
        };
        app.Run(widget);
        instance.ReleaseMutex();
        if (removal != null) {
            try { removal.Run(); }
            catch (Exception error) {
                MessageBox.Show("Close any other copies and retry.\n\n" + error.Message, "Uninstall incomplete");
            }
        }
    }
}
