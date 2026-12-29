using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

[System.Runtime.Versioning.SupportedOSPlatform("windows10.0.17763")]
sealed class Updates
{
    const string Repo = "razi-vayalkara/ziqx-mini";
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = 32 * 1024 * 1024 };
    static readonly Version Current = Version.Parse(typeof(Updates).Assembly.GetName().Version.ToString(3));
    readonly Window window;
    readonly Button button, uninstall;
    readonly TextBlock state, label, symbol;
    readonly FrameworkElement dot;
    internal record Release(Version Version, string Url, string Digest, long Size);
    Release available;
    bool installing;

    static Updates() => Client.DefaultRequestHeaders.UserAgent.ParseAdd("ZiqxMini/" + Current);

    public Updates(Window widget)
    {
        window = widget;
        button = (Button)widget.FindName("Update");
        uninstall = (Button)widget.FindName("Uninstall");
        state = (TextBlock)widget.FindName("UpdateState");
        symbol = (TextBlock)widget.FindName("UpdateIcon");
        label = (TextBlock)widget.FindName("UpdateLabel");
        dot = (FrameworkElement)widget.FindName("UpdateDot");
        ((TextBlock)widget.FindName("VersionLabel")).Text = "Version " + Current;
        async void StartupCheck(object sender, RoutedEventArgs e) {
            widget.Loaded -= StartupCheck;
            await Check(true);
        }
        widget.Loaded += StartupCheck;
        widget.Closing += (s,e) => { if (installing) e.Cancel = true; };
        button.Click += async (s,e) => {
            if (available == null) await Check(false);
            else await Install();
        };
    }

    internal static Release Parse(string json, Version current)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        string tag = root.GetProperty("tag_name").GetString();
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean() ||
            !Regex.IsMatch(tag, @"^v[0-9]+\.[0-9]+\.[0-9]+$")) throw new InvalidDataException();
        var version = Version.Parse(tag.Substring(1));
        if (version <= current) return null;
        var asset = root.GetProperty("assets").EnumerateArray().Single(a => a.GetProperty("name").GetString() == "ZiqxMini.exe");
        string url = $"https://github.com/{Repo}/releases/download/{tag}/ZiqxMini.exe";
        string digest = asset.GetProperty("digest").GetString();
        long size = asset.GetProperty("size").GetInt64();
        if (asset.GetProperty("browser_download_url").GetString() != url ||
            !Regex.IsMatch(digest, @"^sha256:[a-fA-F0-9]{64}$") || size <= 0 || size > Client.MaxResponseContentBufferSize)
            throw new InvalidDataException();
        return new Release(version, url, digest.Substring(7), size);
    }

    async Task Check(bool automatic)
    {
        button.IsEnabled = false;
        label.Text = "Checking…";
        state.Text = "";
        try {
            using var timeout = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(12));
            available = Parse(await Client.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest", timeout.Token), Current);
            bool found = available != null;
            dot.Visibility = found ? Visibility.Visible : Visibility.Collapsed;
            state.Foreground = new SolidColorBrush(Color.FromRgb(66,219,127));
            state.Text = found ? available.Version + " available" : "Up to date";
            button.Background = new SolidColorBrush(found ? Color.FromRgb(30,215,96) : Color.FromRgb(38,38,41));
            button.Foreground = found ? Brushes.Black : Brushes.White;
            symbol.Text = found ? "\uE896" : automatic ? "\uE72C" : "\uE73E";
            label.Text = found ? "Update and restart" : automatic ? "Check for updates" : "Check again";
        } catch (Exception) {
            state.Foreground = Brushes.LightGray;
            state.Text = "Check failed";
            label.Text = "Check again";
        } finally { button.IsEnabled = true; }
    }

    async Task Install()
    {
        installing = true;
        button.IsEnabled = uninstall.IsEnabled = false;
        try {
            label.Text = "Downloading…";
            var bytes = await Client.GetByteArrayAsync(available.Url);
            label.Text = "Verifying…";
            ReplaceAndRestart(available, bytes);
            installing = false;
            window.Close();
        } catch (Exception error) {
            installing = false;
            button.IsEnabled = uninstall.IsEnabled = true;
            label.Text = "Update and restart";
            MessageBox.Show(window, error.Message, "Update failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    internal static void ReplaceAndRestart(Release release, byte[] bytes)
    {
        if (bytes.LongLength != release.Size || !string.Equals(Convert.ToHexString(SHA256.HashData(bytes)),
            release.Digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The download did not match the GitHub checksum. Please retry.");
        var exe = Environment.ProcessPath;
        var id = Guid.NewGuid().ToString("N");
        string staged = exe + "." + id + ".new", backup = exe + "." + id + ".old";
        using var file = new FileStream(staged, FileMode.CreateNew, FileAccess.Write);
        try {
            file.Write(bytes);
            file.Close();
            var info = FileVersionInfo.GetVersionInfo(staged);
            if (info.ProductName != "Ziqx Mini" || new Version(info.FileMajorPart,info.FileMinorPart,info.FileBuildPart) != release.Version)
                throw new InvalidDataException("The downloaded app version does not match the release.");
            // Keep the current EXE available for rollback until the replacement starts.
            File.Move(exe, backup);
            try {
                File.Move(staged, exe);
                var launch = new ProcessStartInfo(exe, "--startup") { UseShellExecute = false };
                launch.Environment["ZIQX_UPDATE_ID"] = id;
                Process.Start(launch).Dispose();
            } catch {
                File.Move(backup, exe, true);
                throw;
            }
        } finally {
            file.Dispose();
            File.Delete(staged);
        }
    }

    internal static async Task CleanBackup()
    {
        var id = Environment.GetEnvironmentVariable("ZIQX_UPDATE_ID");
        if (!Guid.TryParseExact(id, "N", out _)) return;
        Environment.SetEnvironmentVariable("ZIQX_UPDATE_ID", null);
        string backup = Environment.ProcessPath + "." + id + ".old";
        for (int n = 0; n < 40; n++) {
            try { File.Delete(backup); return; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            await Task.Delay(250);
        }
    }
}
