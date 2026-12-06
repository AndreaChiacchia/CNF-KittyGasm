using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CnfLauncher;

internal sealed record ReleaseAsset(string Name, string DownloadUrl, long Size);

internal sealed record ReleaseInfo(
    string TagName,
    Version ParsedVersion,
    string HtmlUrl,
    ReleaseAsset? UpdateZip,
    ReleaseAsset? Checksums,
    ReleaseAsset? LauncherExe,
    ReleaseAsset? LarpExe);

internal sealed record UpdateCheckResult(
    Version CurrentVersion,
    ReleaseInfo? Latest,
    bool UpdateAvailable,
    string? Error);

internal static class Updater
{
    public const string LauncherVersion = "1.0.3";
    public const string RepoOwner = "hawttawtyprincess";
    public const string RepoName = "CNF-KittyGasm";

    private static readonly string LatestReleaseApi =
        $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";

    public static readonly string ReleasesPageUrl =
        $"https://github.com/{RepoOwner}/{RepoName}/releases";

    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"CNF-KittyGasm-Launcher/{LauncherVersion}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static Version? TryParseSemVer(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var m = Regex.Match(raw, @"v?(\d+)\.(\d+)(?:\.(\d+))?");
        if (!m.Success) return null;
        var major = int.Parse(m.Groups[1].Value);
        var minor = int.Parse(m.Groups[2].Value);
        var patch = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
        return new Version(major, minor, patch);
    }

    public static Version GetInstalledVersion(string buildTxtPath)
    {
        var launcherVer = TryParseSemVer(LauncherVersion) ?? new Version(1, 0, 2);
        try
        {
            if (File.Exists(buildTxtPath))
            {
                var buildVer = TryParseSemVer(File.ReadAllText(buildTxtPath));
                if (buildVer != null && buildVer < launcherVer)
                    return buildVer;
            }
        }
        catch { }
        return launcherVer;
    }

    public static string FormatVersion(Version v) =>
        $"v{v.Major}.{v.Minor}.{(v.Build >= 0 ? v.Build : 0)}";

    public static async Task<UpdateCheckResult> CheckLatestReleaseAsync(string buildTxtPath, CancellationToken ct = default)
    {
        var current = GetInstalledVersion(buildTxtPath);
        try
        {
            using var resp = await Http.GetAsync(LatestReleaseApi, ct);
            if (!resp.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(current, null, false, $"GitHub returned HTTP {(int)resp.StatusCode}");
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            var tag = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() ?? "" : "";
            var htmlUrl = root.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString() ?? ReleasesPageUrl : ReleasesPageUrl;
            var remoteVer = TryParseSemVer(tag);
            if (remoteVer == null)
            {
                return new UpdateCheckResult(current, null, false, $"Unrecognized release tag: {tag}");
            }

            ReleaseAsset? updateZip = null;
            ReleaseAsset? checksums = null;
            ReleaseAsset? launcherExe = null;
            ReleaseAsset? larpExe = null;

            if (root.TryGetProperty("assets", out var assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in assetsEl.EnumerateArray())
                {
                    var name = a.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? "" : "";
                    var dl = a.TryGetProperty("browser_download_url", out var dEl) ? dEl.GetString() ?? "" : "";
                    var size = a.TryGetProperty("size", out var sEl) && sEl.TryGetInt64(out var sVal) ? sVal : 0L;
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(dl)) continue;

                    var asset = new ReleaseAsset(name, dl, size);
                    if (name.EndsWith("-update.zip", StringComparison.OrdinalIgnoreCase) ||
                        (updateZip == null && name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
                    {
                        updateZip = asset;
                    }
                    else if (name.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
                    {
                        checksums = asset;
                    }
                    else if (name.Equals("CnfLauncher.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        launcherExe = asset;
                    }
                    else if (name.Equals("larp.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        larpExe = asset;
                    }
                }
            }

            var info = new ReleaseInfo(tag, remoteVer, htmlUrl, updateZip, checksums, launcherExe, larpExe);
            return new UpdateCheckResult(current, info, remoteVer > current, null);
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(current, null, false, ex.Message);
        }
    }

    public static async Task DownloadAndStageUpdateAsync(
        ReleaseInfo release,
        string cnfRoot,
        IProgress<string> statusProgress,
        CancellationToken ct = default)
    {
        var stagingRoot = Path.Combine(
            Path.GetTempPath(),
            $"CNF-KittyGasm-Update-{release.ParsedVersion}-{Guid.NewGuid():N}");
        var payloadDir = Path.Combine(stagingRoot, "payload");
        Directory.CreateDirectory(payloadDir);

        Dictionary<string, string>? expectedHashes = null;
        if (release.Checksums != null)
        {
            try
            {
                statusProgress.Report("Downloading SHA-256 checksums…");
                var sumText = await Http.GetStringAsync(release.Checksums.DownloadUrl, ct);
                expectedHashes = ParseSha256Sums(sumText);
            }
            catch
            {
                // Proceed without checksum file if unavailable, still verify zip integrity
            }
        }

        if (release.UpdateZip != null)
        {
            var zipPath = Path.Combine(stagingRoot, release.UpdateZip.Name);
            await DownloadFileWithProgressAsync(
                release.UpdateZip.DownloadUrl,
                zipPath,
                release.UpdateZip.Size,
                pct => statusProgress.Report($"Downloading {release.TagName} ({pct}%)…"),
                ct);

            VerifyHashIfPresent(zipPath, release.UpdateZip.Name, expectedHashes);

            statusProgress.Report("Extracting update package…");
            ExtractZipSafely(zipPath, payloadDir);
        }
        else if (release.LarpExe != null || release.LauncherExe != null)
        {
            if (release.LarpExe != null)
            {
                var binDir = Path.Combine(payloadDir, "bin");
                Directory.CreateDirectory(binDir);
                var dest = Path.Combine(binDir, "larp.exe");
                await DownloadFileWithProgressAsync(
                    release.LarpExe.DownloadUrl,
                    dest,
                    release.LarpExe.Size,
                    pct => statusProgress.Report($"Downloading larp.exe ({pct}%)…"),
                    ct);
                VerifyHashIfPresent(dest, release.LarpExe.Name, expectedHashes);
            }
            if (release.LauncherExe != null)
            {
                var dest = Path.Combine(payloadDir, "CnfLauncher.exe");
                await DownloadFileWithProgressAsync(
                    release.LauncherExe.DownloadUrl,
                    dest,
                    release.LauncherExe.Size,
                    pct => statusProgress.Report($"Downloading CnfLauncher.exe ({pct}%)…"),
                    ct);
                VerifyHashIfPresent(dest, release.LauncherExe.Name, expectedHashes);
            }
        }
        else
        {
            throw new InvalidOperationException("No downloadable update files were found on this GitHub release.");
        }

        statusProgress.Report("Applying update and restarting launcher…");
        LaunchApplyScript(stagingRoot, payloadDir, cnfRoot, release.TagName);
    }

    private static async Task DownloadFileWithProgressAsync(
        string url,
        string destinationPath,
        long knownSize,
        Action<int> onPercent,
        CancellationToken ct)
    {
        using var dlClient = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        dlClient.DefaultRequestHeaders.UserAgent.ParseAdd($"CNF-KittyGasm-Launcher/{LauncherVersion}");

        using var resp = await dlClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();

        var total = resp.Content.Headers.ContentLength ?? knownSize;
        await using var input = await resp.Content.ReadAsStreamAsync(ct);
        await using var output = File.Create(destinationPath);

        var buffer = new byte[81920];
        long readTotal = 0;
        int lastPct = -1;
        int n;
        while ((n = await input.ReadAsync(buffer, ct)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, n), ct);
            readTotal += n;
            if (total > 0)
            {
                var pct = (int)Math.Clamp(readTotal * 100 / total, 0, 100);
                if (pct != lastPct)
                {
                    lastPct = pct;
                    onPercent(pct);
                }
            }
        }
        onPercent(100);
    }

    private static Dictionary<string, string> ParseSha256Sums(string text)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length < 66) continue;
            var parts = Regex.Split(line, @"\s+");
            if (parts.Length >= 2 && parts[0].Length == 64)
            {
                var file = Path.GetFileName(parts[1].TrimStart('*'));
                map[file] = parts[0].ToUpperInvariant();
            }
        }
        return map;
    }

    private static void VerifyHashIfPresent(string filePath, string assetName, Dictionary<string, string>? expectedHashes)
    {
        if (expectedHashes == null || !expectedHashes.TryGetValue(assetName, out var expected))
            return;

        using var sha = SHA256.Create();
        using var fs = File.OpenRead(filePath);
        var actual = Convert.ToHexString(sha.ComputeHash(fs)).ToUpperInvariant();
        if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"SHA-256 verification failed for {assetName}.\nExpected: {expected}\nActual:   {actual}");
        }
    }

    private static void ExtractZipSafely(string zipPath, string destinationDir)
    {
        var fullDest = Path.GetFullPath(destinationDir);
        if (!fullDest.EndsWith(Path.DirectorySeparatorChar))
            fullDest += Path.DirectorySeparatorChar;

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name)) continue;
            var target = Path.GetFullPath(Path.Combine(destinationDir, entry.FullName));
            if (!target.StartsWith(fullDest, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Unsafe archive entry: {entry.FullName}");

            var parent = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(parent))
                Directory.CreateDirectory(parent);
            entry.ExtractToFile(target, overwrite: true);
        }
    }

    private static void LaunchApplyScript(string stagingRoot, string payloadDir, string cnfRoot, string tagName)
    {
        var pid = Environment.ProcessId;
        var currentExe = Environment.ProcessPath ?? Path.Combine(cnfRoot, "CnfLauncher.exe");
        var relaunchExe = Path.Combine(cnfRoot, "CnfLauncher.exe");
        var scriptPath = Path.Combine(stagingRoot, "apply-update.ps1");

        static string Esc(string s) => s.Replace("'", "''");

        var script = $@"
$ErrorActionPreference = 'Stop'
$launcherPid = {pid}
$payload = '{Esc(payloadDir)}'
$target  = '{Esc(cnfRoot)}'
$relaunch = '{Esc(relaunchExe)}'
$fallbackExe = '{Esc(currentExe)}'
$staging = '{Esc(stagingRoot)}'

# Wait for CnfLauncher.exe to exit so the exe can be replaced cleanly
for ($i = 0; $i -lt 60; $i++) {{
    if (-not (Get-Process -Id $launcherPid -ErrorAction SilentlyContinue)) {{ break }}
    Start-Sleep -Milliseconds 250
}}

New-Item -ItemType Directory -Force -Path $target | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $target 'bin') | Out-Null

# Copy bin\larp.exe
$srcLarp = Join-Path $payload 'bin\larp.exe'
if (Test-Path $srcLarp) {{
    Copy-Item -LiteralPath $srcLarp -Destination (Join-Path $target 'bin\larp.exe') -Force
}}

# Copy bin\shader-replace\* if included in the update
$srcShaders = Join-Path $payload 'bin\shader-replace'
if (Test-Path $srcShaders) {{
    $dstShaders = Join-Path $target 'bin\shader-replace'
    New-Item -ItemType Directory -Force -Path $dstShaders | Out-Null
    Copy-Item -Path (Join-Path $srcShaders '*') -Destination $dstShaders -Recurse -Force
}}

# Copy bin\launch.ps1 ONLY if missing so user's saved launcher env settings stay intact
$srcLaunch = Join-Path $payload 'bin\launch.ps1'
$dstLaunch = Join-Path $target 'bin\launch.ps1'
if ((Test-Path $srcLaunch) -and -not (Test-Path $dstLaunch)) {{
    Copy-Item -LiteralPath $srcLaunch -Destination $dstLaunch -Force
}}

# Copy CnfLauncher.exe, BUILD.txt, LICENSE
foreach ($f in @('CnfLauncher.exe', 'BUILD.txt', 'LICENSE')) {{
    $src = Join-Path $payload $f
    if (Test-Path $src) {{
        Copy-Item -LiteralPath $src -Destination (Join-Path $target $f) -Force
    }}
}}

# Ensure BUILD.txt reflects the updated version if zip didn't contain one
$dstBuild = Join-Path $target 'BUILD.txt'
if (-not (Test-Path (Join-Path $payload 'BUILD.txt'))) {{
    $larp = Join-Path $target 'bin\larp.exe'
    if (Test-Path $larp) {{
        $h = (Get-FileHash -LiteralPath $larp -Algorithm SHA256).Hash
        Set-Content -LiteralPath $dstBuild -Value ('{Esc(tagName)} - bin\larp.exe SHA-256 ' + $h) -Encoding UTF8
    }}
}}

# Relaunch updated launcher
$exeToRun = if (Test-Path $relaunch) {{ $relaunch }} else {{ $fallbackExe }}
if (Test-Path $exeToRun) {{
    Start-Process -FilePath $exeToRun -WorkingDirectory $target
}}

Start-Sleep -Seconds 2
Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue
";

        File.WriteAllText(scriptPath, script, new UTF8Encoding(false));

        var psi = new ProcessStartInfo
        {
            FileName = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                @"WindowsPowerShell\v1.0\powershell.exe"),
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{scriptPath}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetTempPath()
        };
        Process.Start(psi);
    }
}
