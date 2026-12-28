using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Diagnostics;

namespace VTVL.Update;

public sealed record UpdateSettings(string ManifestUrl, string AssetName, bool CheckOnStart = false);
public sealed record UpdateManifest(string Version, string InstallerUrl, string Sha256, string Notes);
public sealed record UpdateCheckResult(bool Available, string CurrentVersion, string LatestVersion, UpdateManifest? Manifest, string Message);

public sealed class UpdateService
{
    private readonly HttpClient _http;
    public UpdateService(HttpClient? httpClient = null)
    {
        _http = httpClient ?? new HttpClient();
        _http.DefaultRequestHeaders.UserAgent.Clear();
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("VTVL-Tools", "1.0"));
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<UpdateCheckResult> CheckAsync(string currentVersion, UpdateSettings settings, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(settings.ManifestUrl)) return new(false, currentVersion, currentVersion, null, "Chưa cấu hình địa chỉ manifest GitHub.");
        using var response = await _http.GetAsync(settings.ManifestUrl, token);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(token);
        var manifest = JsonSerializer.Deserialize<UpdateManifest>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Manifest cập nhật rỗng hoặc sai định dạng.");
        var current = ParseVersion(currentVersion);
        var latest = ParseVersion(manifest.Version);
        if (latest <= current) return new(false, currentVersion, manifest.Version, manifest, "Đang dùng phiên bản mới nhất.");
        return new(true, currentVersion, manifest.Version, manifest, manifest.Notes);
    }

    public async Task<string> DownloadAndVerifyAsync(UpdateManifest manifest, string targetDirectory, IProgress<double>? progress = null, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(manifest.InstallerUrl)) throw new InvalidDataException("Manifest thiếu installerUrl.");
        if (string.IsNullOrWhiteSpace(manifest.Sha256)) throw new InvalidDataException("Manifest thiếu sha256.");
        Directory.CreateDirectory(targetDirectory);
        var fileName = Path.GetFileName(new Uri(manifest.InstallerUrl).LocalPath);
        if (string.IsNullOrWhiteSpace(fileName)) fileName = "VTVL-Update.exe";
        var destination = Path.Combine(targetDirectory, fileName);
        try
        {
            using var response = await _http.GetAsync(manifest.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength;
            await using var source = await response.Content.ReadAsStreamAsync(token);
            await using (var target = File.Create(destination))
            {
                var buffer = new byte[1024 * 128]; long read = 0; int count;
                while ((count = await source.ReadAsync(buffer, token)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, count), token); read += count;
                    if (total.HasValue && total.Value > 0) progress?.Report(read * 100d / total.Value);
                }
                await target.FlushAsync(token);
            }

            using var hashStream = File.OpenRead(destination);
            var actual = Convert.ToHexString(await SHA256.HashDataAsync(hashStream, token));
            if (string.Equals(actual, manifest.Sha256.Trim(), StringComparison.OrdinalIgnoreCase)) return destination;
            throw new InvalidDataException("SHA-256 của bộ cài không khớp manifest GitHub.");
        }
        catch
        {
            try { if (File.Exists(destination)) File.Delete(destination); } catch { }
            throw;
        }
    }

    private static Version ParseVersion(string value)
    {
        var cleaned = value.Trim().TrimStart('v', 'V');
        return Version.TryParse(cleaned, out var parsed) ? parsed : new Version(0, 0, 0, 0);
    }
}

public static class UpdateConfiguration
{
    public static string PathFor(string appKey) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), appKey, "update-settings.json");
    public static UpdateSettings LoadOrCreate(string appKey, string assetName, string defaultManifestUrl = "")
    {
        var path = PathFor(appKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (File.Exists(path))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<UpdateSettings>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (loaded is not null)
                {
                    if (string.IsNullOrWhiteSpace(loaded.ManifestUrl) && !string.IsNullOrWhiteSpace(defaultManifestUrl))
                    {
                        loaded = loaded with
                        {
                            ManifestUrl = defaultManifestUrl,
                            AssetName = string.IsNullOrWhiteSpace(loaded.AssetName) ? assetName : loaded.AssetName
                        };
                        File.WriteAllText(path, JsonSerializer.Serialize(loaded, new JsonSerializerOptions { WriteIndented = true }));
                    }
                    return loaded;
                }
            }
            catch { }
        }
        var defaults = new UpdateSettings(defaultManifestUrl, assetName, false);
        File.WriteAllText(path, JsonSerializer.Serialize(defaults, new JsonSerializerOptions { WriteIndented = true }));
        return defaults;
    }
}

/// <summary>
/// Runs an installer outside the main UI process. The helper waits until the
/// old executable has released its file handle, elevates the installer, and
/// starts the installed application only after setup has finished.
/// </summary>
public static class UpdateRunner
{
    public const string ApplyArgument = "--vtvl-apply-update";

    public static bool TryHandle(string[] args)
    {
        if (args.Length < 4 || !string.Equals(args[0], ApplyArgument, StringComparison.Ordinal)) return false;

        _ = int.TryParse(args[1], out var parentPid);
        var installerPath = args[2];
        var appPath = args[3];
        try
        {
            if (parentPid > 0 && parentPid != Environment.ProcessId)
            {
                try
                {
                    using var parent = Process.GetProcessById(parentPid);
                    parent.WaitForExit(120_000);
                }
                catch (ArgumentException) { }
                catch (InvalidOperationException) { }
            }

            if (!File.Exists(installerPath))
                throw new FileNotFoundException("Không tìm thấy bộ cài cập nhật.", installerPath);

            using var installer = Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = Path.GetDirectoryName(installerPath) ?? AppContext.BaseDirectory
            });
            installer?.WaitForExit();

            if (!File.Exists(appPath))
                throw new FileNotFoundException("Bộ cài đã chạy nhưng không tìm thấy ứng dụng sau khi cài.", appPath);

            Process.Start(new ProcessStartInfo
            {
                FileName = appPath,
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(appPath) ?? AppContext.BaseDirectory
            });
        }
        catch (Exception ex)
        {
            WriteHelperLog(ex, installerPath, appPath);
        }

        return true;
    }

    public static void Start(string installerPath, string appPath)
    {
        var helper = new ProcessStartInfo
        {
            FileName = appPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(appPath) ?? AppContext.BaseDirectory
        };
        helper.ArgumentList.Add(ApplyArgument);
        helper.ArgumentList.Add(Environment.ProcessId.ToString());
        helper.ArgumentList.Add(installerPath);
        helper.ArgumentList.Add(appPath);
        Process.Start(helper);
    }

    private static void WriteHelperLog(Exception ex, string installerPath, string appPath)
    {
        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VTVL-Tools", "logs");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "update-helper.log");
            File.AppendAllText(path, $"[{DateTimeOffset.Now:O}] {ex.GetType().FullName}: {ex.Message}{Environment.NewLine}Installer: {installerPath}{Environment.NewLine}App: {appPath}{Environment.NewLine}{ex.StackTrace}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { }
    }
}

public static class StartupDiagnostics
{
    public static string PathFor(string appKey) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        appKey,
        "logs",
        "startup-error.log");

    public static void Write(Exception ex, string appKey)
    {
        try
        {
            var path = PathFor(appKey);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, $"[{DateTimeOffset.Now:O}] {ex.GetType().FullName}: {ex.Message}{Environment.NewLine}{ex.StackTrace}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { }
    }
}
