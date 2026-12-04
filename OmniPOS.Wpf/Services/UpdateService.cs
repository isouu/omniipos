using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Services;

public sealed class UpdateManifest
{
    public string Version { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public string InstallerType { get; set; } = "inno"; // "inno" | "zip"
    public string? Sha256 { get; set; }
    public string? ReleaseNotesFr { get; set; }
    public string? ReleaseNotesAr { get; set; }
    public string? PublishedAt { get; set; }
    public bool Mandatory { get; set; }
}

public sealed class UpdateCheckResult
{
    public string CurrentVersion { get; init; } = "1.0.0";
    public bool UpdateAvailable { get; init; }
    public UpdateManifest? Manifest { get; init; }
}

public static class UpdateService
{
    private static readonly HttpClient SharedHttp = new()
    {
        Timeout = TimeSpan.FromSeconds(60)
    };

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    public static string GetCurrentVersion()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver == null) return "1.0.0";
        return $"{ver.Major}.{ver.Minor}.{Math.Max(0, ver.Build)}";
    }

    public static int CompareVersions(string left, string right)
    {
        static int[] ParseParts(string v)
        {
            string clean = (v ?? string.Empty).Trim().TrimStart('v', 'V');
            int dash = clean.IndexOf('-');
            if (dash >= 0) clean = clean[..dash];
            var segs = clean.Split('.', StringSplitOptions.RemoveEmptyEntries);
            int[] nums = new int[4];
            for (int i = 0; i < Math.Min(4, segs.Length); i++)
            {
                nums[i] = int.TryParse(segs[i], out int n) ? n : 0;
            }
            return nums;
        }

        int[] a = ParseParts(left);
        int[] b = ParseParts(right);
        for (int i = 0; i < 4; i++)
        {
            if (a[i] != b[i]) return a[i].CompareTo(b[i]);
        }
        return 0;
    }

    public static UpdateManifest ParseManifest(string json)
    {
        var manifest = JsonSerializer.Deserialize<UpdateManifest>(json, JsonOpts)
            ?? throw new InvalidOperationException("Invalid update manifest JSON");
        if (string.IsNullOrWhiteSpace(manifest.Version) || string.IsNullOrWhiteSpace(manifest.DownloadUrl))
            throw new InvalidOperationException("Update manifest is missing version or downloadUrl");
        return manifest;
    }

    public static async Task<UpdateCheckResult> CheckForUpdatesAsync(string manifestSource, CancellationToken ct = default)
    {
        string source = (manifestSource ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(source))
            throw new InvalidOperationException("Update manifest URL or path is required");

        string json;
        if (source.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            source.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            json = await SharedHttp.GetStringAsync(source, ct);
        }
        else
        {
            string localPath = source.StartsWith("file://", StringComparison.OrdinalIgnoreCase)
                ? new Uri(source).LocalPath
                : source;
            if (!File.Exists(localPath))
                throw new FileNotFoundException("Update manifest file not found", localPath);
            json = await File.ReadAllTextAsync(localPath, Encoding.UTF8, ct);
        }

        var manifest = ParseManifest(json);
        string current = GetCurrentVersion();
        bool available = CompareVersions(manifest.Version, current) > 0;
        return new UpdateCheckResult
        {
            CurrentVersion = current,
            UpdateAvailable = available,
            Manifest = manifest
        };
    }

    public static string ComputeSha256(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        byte[] hash = SHA256.HashData(fs);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static async Task<string> DownloadUpdatePackageAsync(UpdateManifest manifest, CancellationToken ct = default)
    {
        string stagingDir = Path.Combine(Path.GetTempPath(), "OmniPOSUpdates", manifest.Version.Trim());
        Directory.CreateDirectory(stagingDir);

        string url = manifest.DownloadUrl.Trim();
        string fileName = Path.GetFileName(url.Split('?')[0]);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            fileName = string.Equals(manifest.InstallerType, "zip", StringComparison.OrdinalIgnoreCase)
                ? $"OmniPOS-{manifest.Version}.zip"
                : $"OmniPOS-Setup-{manifest.Version}.exe";
        }
        string destPath = Path.Combine(stagingDir, fileName);

        if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            using var resp = await SharedHttp.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();
            await using var src = await resp.Content.ReadAsStreamAsync(ct);
            await using var dst = File.Create(destPath);
            await src.CopyToAsync(dst, ct);
        }
        else
        {
            string localPath = url.StartsWith("file://", StringComparison.OrdinalIgnoreCase)
                ? new Uri(url).LocalPath
                : url;
            if (!File.Exists(localPath))
                throw new FileNotFoundException("Update package not found", localPath);
            File.Copy(localPath, destPath, overwrite: true);
        }

        if (!string.IsNullOrWhiteSpace(manifest.Sha256))
        {
            string actualHash = ComputeSha256(destPath);
            string expectedHash = manifest.Sha256.Trim().ToLowerInvariant();
            if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Delete(destPath); } catch { }
                throw new InvalidOperationException($"SHA-256 verification failed for downloaded update package.");
            }
        }

        return destPath;
    }

    public static bool IsInnoInstallerPackage(string packagePath, string? installerType = null)
    {
        string ext = Path.GetExtension(packagePath).ToLowerInvariant();
        if (ext != ".exe") return false;

        if (!string.IsNullOrWhiteSpace(installerType))
        {
            string kind = installerType.Trim().ToLowerInvariant();
            if (kind is "inno" or "setup") return true;
            if (kind is "portable" or "singlefile" or "zip") return false;
        }

        string fileName = Path.GetFileNameWithoutExtension(packagePath);
        return fileName.Contains("setup", StringComparison.OrdinalIgnoreCase)
            || fileName.Contains("installer", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Installs an in-place update (.exe Inno Setup installer, standalone single-file OmniPOS.exe, or .zip)
    /// without uninstalling the old version, preserving all user data in %APPDATA%\OmniPOS, and restarts the app.
    /// </summary>
    public static void LaunchInPlaceUpdate(string packagePath, bool silent = true, string? installerType = null)
    {
        if (!File.Exists(packagePath))
            throw new FileNotFoundException("Update package not found", packagePath);

        string ext = Path.GetExtension(packagePath).ToLowerInvariant();
        if (ext == ".exe")
        {
            if (IsInnoInstallerPackage(packagePath, installerType))
            {
                string args = silent
                    ? "/SILENT /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS /NORESTART"
                    : "/CLOSEAPPLICATIONS /RESTARTAPPLICATIONS";

                Process.Start(new ProcessStartInfo
                {
                    FileName = packagePath,
                    Arguments = args,
                    UseShellExecute = true
                });
                return;
            }

            // Standalone single-file portable .exe swap (waits for current process exit, replaces executable, relaunches)
            string stagingRoot = Path.Combine(Path.GetTempPath(), "OmniPOSUpdates", $"swap_{Guid.NewGuid():N}");
            Directory.CreateDirectory(stagingRoot);

            string appDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string exePath = Environment.ProcessPath ?? Path.Combine(appDir, "OmniPOS.exe");
            int currentPid = Environment.ProcessId;

            string scriptPath = Path.Combine(stagingRoot, "apply-exe-update.ps1");
            string escapedSource = packagePath.Replace("'", "''");
            string escapedTarget = exePath.Replace("'", "''");
            string script = $@"
$pidToWait = {currentPid}
while (Get-Process -Id $pidToWait -ErrorAction SilentlyContinue) {{
    Start-Sleep -Milliseconds 300
}}
Start-Sleep -Milliseconds 400
Copy-Item -LiteralPath '{escapedSource}' -Destination '{escapedTarget}' -Force
Start-Process -FilePath '{escapedTarget}'
";
            File.WriteAllText(scriptPath, script, Encoding.UTF8);

            Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{scriptPath}\"",
                UseShellExecute = true,
                CreateNoWindow = true
            });
            return;
        }

        if (ext == ".zip")
        {
            string stagingRoot = Path.Combine(Path.GetTempPath(), "OmniPOSUpdates", $"extract_{Guid.NewGuid():N}");
            Directory.CreateDirectory(stagingRoot);
            ZipFile.ExtractToDirectory(packagePath, stagingRoot, overwriteFiles: true);

            string appDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string exePath = Environment.ProcessPath ?? Path.Combine(appDir, "OmniPOS.exe");
            int currentPid = Environment.ProcessId;

            // If zip wraps a single top-level directory containing OmniPOS.exe, use it as source
            string sourceDir = stagingRoot;
            if (!File.Exists(Path.Combine(sourceDir, "OmniPOS.exe")))
            {
                foreach (var sub in Directory.GetDirectories(stagingRoot))
                {
                    if (File.Exists(Path.Combine(sub, "OmniPOS.exe")))
                    {
                        sourceDir = sub;
                        break;
                    }
                }
            }

            string scriptPath = Path.Combine(stagingRoot, "apply-update.ps1");
            string escapedSourceDir = sourceDir.Replace("'", "''");
            string escapedAppDir = appDir.Replace("'", "''");
            string escapedExePath = exePath.Replace("'", "''");
            string script = $@"
$pidToWait = {currentPid}
while (Get-Process -Id $pidToWait -ErrorAction SilentlyContinue) {{
    Start-Sleep -Milliseconds 300
}}
Start-Sleep -Milliseconds 400
Copy-Item -Path '{escapedSourceDir}\*' -Destination '{escapedAppDir}' -Recurse -Force
Start-Process -FilePath '{escapedExePath}'
";
            File.WriteAllText(scriptPath, script, Encoding.UTF8);

            Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{scriptPath}\"",
                UseShellExecute = true,
                CreateNoWindow = true
            });
            return;
        }

        throw new InvalidOperationException("Unsupported update package format. Expected .exe installer, single-file OmniPOS.exe, or .zip archive.");
    }
}
