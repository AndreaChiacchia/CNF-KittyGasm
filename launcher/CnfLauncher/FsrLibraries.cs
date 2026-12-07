using System.IO;
using System.Net.Http;
using System.Security.Cryptography;

namespace CnfLauncher;

/// <summary>
/// AMD FidelityFX (FSR upscaling and frame generation): files the package does not carry. The same ones
/// bin\libraries.ps1 (configure.cmd) fetches: AMD's signed DLLs from the FidelityFX SDK repository on GitHub at a
/// fixed commit (SDK 2.4.0: upscaler 4.1.2, frame generation 4.0.2), each kept only if its SHA-256 is the one here.
/// They go into bin\fsr, where launch.ps1 points LARP_FSR_PATH. Without them the game runs on its own upscaler.
/// </summary>
internal static class FsrLibraries
{
    private const string BaseUrl =
        "https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/raw/7539ae8b6568ad29ed78a753404351daf3b5cca7/Kits/FidelityFX/signedbin";

    /// <summary>Total download size, for the button and the prompt.</summary>
    internal const string DownloadSize = "87 MB";

    /// <summary>File name, SHA-256 (as in bin\libraries.ps1) and size in bytes.</summary>
    internal static readonly (string Name, string Sha256, long Size)[] Files =
    {
        ("amd_fidelityfx_loader_dx12.dll", "e2191d3c0828be45eb8affd4e3ec0378f2293adc345b772a7170edcf3b021ecb", 39_184),
        ("amd_fidelityfx_upscaler_dx12.dll", "aad4fccccb29084a655f9a4f9f613bd22c8c03fb4a0f8840148cc6543b4ccace", 57_664_272),
        ("amd_fidelityfx_framegeneration_dx12.dll", "e6843252f58b0341a0d80f6a20bc0d840643ee95bc48c22cac08745344577bb6", 29_679_376),
    };

    internal static string Folder(string cnfRoot) => Path.Combine(cnfRoot, "bin", "fsr");

    /// <summary>
    /// The files not in bin\fsr. A quick check (present and not empty), so the launcher can run it on every
    /// settings change; the download itself checks each file's SHA-256.
    /// </summary>
    internal static List<string> Missing(string cnfRoot)
    {
        var dir = Folder(cnfRoot);
        var missing = new List<string>();
        foreach (var f in Files)
        {
            var path = Path.Combine(dir, f.Name);
            if (!File.Exists(path) || new FileInfo(path).Length == 0) missing.Add(f.Name);
        }
        return missing;
    }

    /// <summary>
    /// Downloads every missing file into bin\fsr. Each is written as name.part, checked against its SHA-256 and only
    /// then renamed into place, so an interrupted or wrong download never leaves a file the game would load.
    /// Reports overall progress in percent of the bytes to fetch.
    /// </summary>
    internal static async Task DownloadMissingAsync(string cnfRoot, IProgress<int> percent, CancellationToken ct = default)
    {
        var dir = Folder(cnfRoot);
        Directory.CreateDirectory(dir);
        var todo = Files.Where(f => Missing(cnfRoot).Contains(f.Name)).ToList();
        long total = todo.Sum(f => f.Size), done = 0;

        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"CNF-KittyGasm-Launcher/{Updater.LauncherVersion}");

        foreach (var f in todo)
        {
            var final = Path.Combine(dir, f.Name);
            var part = final + ".part";
            try
            {
                using (var resp = await http.GetAsync($"{BaseUrl}/{f.Name}", HttpCompletionOption.ResponseHeadersRead, ct))
                {
                    resp.EnsureSuccessStatusCode();
                    await using var input = await resp.Content.ReadAsStreamAsync(ct);
                    await using var output = File.Create(part);
                    var buffer = new byte[81920];
                    int n, last = -1;
                    while ((n = await input.ReadAsync(buffer, ct)) > 0)
                    {
                        await output.WriteAsync(buffer.AsMemory(0, n), ct);
                        done += n;
                        var pct = total > 0 ? (int)Math.Clamp(done * 100 / total, 0, 99) : 0;
                        if (pct != last) { last = pct; percent.Report(pct); }
                    }
                }

                string actual;
                await using (var fs = File.OpenRead(part))
                    actual = Convert.ToHexString(await SHA256.HashDataAsync(fs, ct));
                if (!actual.Equals(f.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(
                        $"{f.Name} is not the file expected (SHA-256 {actual.ToLowerInvariant()}, expected {f.Sha256}).");
                File.Move(part, final, overwrite: true);
            }
            finally
            {
                if (File.Exists(part)) File.Delete(part);
            }
        }
        percent.Report(100);
    }
}
