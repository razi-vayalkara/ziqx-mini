using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading;

[System.Runtime.Versioning.SupportedOSPlatform("windows10.0.17763")]
sealed class Uninstall
{
    readonly string[] profiles, shortcuts;
    readonly string exe, second, hash;

    static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("SingleFile", "IL3000", Justification = "Empty Location identifies the bundled assembly.")]
    public Uninstall(string local, string startup, string executable)
    {
        if (!Path.IsPathFullyQualified(local) || !Path.IsPathFullyQualified(startup) ||
            !Path.IsPathFullyQualified(executable) || !string.Equals(executable, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(typeof(Uninstall).Assembly.Location))
            throw new InvalidOperationException("Uninstall is available in the packaged app only.");

        exe = executable;
        hash = Hash(exe);
        profiles = new[] { Path.Combine(local, "ZiqxMini"), Path.Combine(local, "ZiqxTimer") };
        shortcuts = new[] { Path.Combine(startup, "Ziqx Mini.lnk"), Path.Combine(startup, "Ziqx Timer.lnk") };
        if (File.Exists(shortcuts[0])) {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            string target = shell.CreateShortcut(shortcuts[0]).TargetPath;
            if (!string.Equals(target, exe, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(Path.GetFileName(target), "ZiqxMini.exe", StringComparison.OrdinalIgnoreCase) &&
                File.Exists(target) && Hash(target) == hash) second = target;
        }
    }

    public string Prompt => "Permanently remove Ziqx Mini, your saved sign-in, settings and startup shortcuts for this Windows account?\n\n" +
        exe + (second == null ? "" : "\n" + second) + "\n" + string.Join("\n", profiles) +
        "\n\nYour Workforce account and attendance records will stay intact.";

    public void Run()
    {
        foreach (var path in profiles)
            if (Directory.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Cannot remove a linked profile folder: " + path);

        foreach (var link in shortcuts) File.Delete(link);
        foreach (var path in profiles) {
            // Give WebView2 time to release its profile after both windows close.
            for (int i = 0; Directory.Exists(path); i++) {
                try { Directory.Delete(path, true); break; }
                catch (Exception e) when (i < 40 && (e is IOException || e is UnauthorizedAccessException)) {
                    Thread.Sleep(250);
                }
            }
        }
        if (second != null && File.Exists(second) && Hash(second) == hash) File.Delete(second);

        // Windows locks the running EXE. Only remove that exact file after exit.
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe")) {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory
        };
        start.Environment["ZIQX_FILE"] = exe;
        start.Environment["ZIQX_HASH"] = hash;
        start.Environment["ZIQX_PID"] = Environment.ProcessId.ToString();
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        start.ArgumentList.Add("-Command");
        start.ArgumentList.Add(@"
            Wait-Process -Id $env:ZIQX_PID -Timeout 15 -ErrorAction SilentlyContinue
            for ($i=0; $i -lt 20; $i++) {
                try {
                    if (!(Test-Path -LiteralPath $env:ZIQX_FILE)) { exit }
                    $bytes = [IO.File]::ReadAllBytes($env:ZIQX_FILE)
                    $digest = [Security.Cryptography.SHA256]::Create().ComputeHash($bytes)
                    if ([BitConverter]::ToString($digest).Replace('-', '') -ne $env:ZIQX_HASH) { break }
                    Remove-Item -LiteralPath $env:ZIQX_FILE -ErrorAction Stop
                    exit
                } catch { Start-Sleep -Milliseconds 250 }
            }
            Add-Type -AssemblyName PresentationFramework
            [Windows.MessageBox]::Show('Could not delete ' + $env:ZIQX_FILE, 'Uninstall incomplete')
        ");
        Process.Start(start).Dispose();
    }
}
