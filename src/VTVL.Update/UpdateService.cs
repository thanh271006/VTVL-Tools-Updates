using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VTVL.Update;

public sealed record UpdateSettings(string ManifestUrl, string AssetName, bool CheckOnStart = false);
public sealed record UpdateManifest(string Version, string InstallerUrl, string Sha256, string Notes);
public sealed record UpdateCheckResult(bool Available, string CurrentVersion, string LatestVersion, UpdateManifest? Manifest, string Message);

public sealed class UpdateService
{
    private readonly HttpClient _http;
    private const string Repo = "thanh271006/VTVL-Tools-Updates";
    public static UpdateSettings Settings(string key)
    {
        var asset = key switch {
            "password-reset" => "PasswordResetTool-Setup.exe",
            "app-batch" => "VTVLAppBatchTool-Setup.exe",
            _ => throw new InvalidDataException("Không nhận diện được ứng dụng.")
        };
        return new($"https://raw.githubusercontent.com/{Repo}/main/updates/{key}.json",asset);
    }

    internal static void Validate(UpdateManifest manifest, UpdateSettings settings)
    {
        ParseVersion(manifest.Version);
        if (manifest.InstallerUrl != $"https://github.com/{Repo}/releases/download/v{manifest.Version}/{settings.AssetName}" ||
            !Regex.IsMatch(manifest.Sha256 ?? "", @"\A[a-fA-F0-9]{64}\z"))
            throw new InvalidDataException("Đường dẫn hoặc mã kiểm tra bộ cài không hợp lệ.");
    }
    public UpdateService(HttpClient? httpClient = null)
    {
        _http = httpClient ?? new HttpClient { MaxResponseContentBufferSize = 65536, Timeout = TimeSpan.FromSeconds(40) };
        _http.DefaultRequestHeaders.UserAgent.Clear();
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("VTVL-Tools", "1.0"));
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<UpdateCheckResult> CheckAsync(string currentVersion, string feed, CancellationToken token = default)
    {
        var settings = Settings(feed);
        // GitHub's raw CDN may keep the manifest at an old edge cache after a
        // release. A cache-busting query plus no-cache headers makes the
        // in-app check observe the feed that is currently on the main branch.
        var manifestUri = new UriBuilder(settings.ManifestUrl) { Query = "check=" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }.Uri;
        using var request = new HttpRequestMessage(HttpMethod.Get, manifestUri);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true, NoStore = true };
        using var response = await _http.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(token);
        var manifest = JsonSerializer.Deserialize<UpdateManifest>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Manifest cập nhật rỗng hoặc sai định dạng.");
        Validate(manifest, settings);
        var current = ParseVersion(currentVersion);
        var latest = ParseVersion(manifest.Version);
        if (latest <= current) return new(false, currentVersion, manifest.Version, manifest, "Không có bản mới hơn trên kênh cập nhật.");
        return new(true, currentVersion, manifest.Version, manifest, manifest.Notes);
    }

    public async Task<string> DownloadAndVerifyAsync(UpdateManifest manifest, string feed, string targetDirectory, IProgress<double>? progress = null, CancellationToken token = default)
    {
        var settings = Settings(feed);
        Validate(manifest, settings);
        var folder = Path.Combine(targetDirectory, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var destination = Path.Combine(folder, settings.AssetName);
        try
        {
            using var response = await _http.GetAsync(manifest.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            if (response.RequestMessage?.RequestUri is { } final &&
                (final.Scheme != "https" || final.Host is not ("github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com")))
                throw new InvalidDataException("Máy chủ tải xuống không hợp lệ.");
            var total = response.Content.Headers.ContentLength;
            await using var source = await response.Content.ReadAsStreamAsync(token);
            await using (var target = File.Create(destination))
            {
                var buffer = new byte[1024 * 128]; long read = 0; int count;
                while ((count = await source.ReadAsync(buffer, token)) > 0)
                {
                    if (read + count > 250_000_000) throw new InvalidDataException("Bộ cài quá lớn.");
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
        if (!Regex.IsMatch(value ?? "", @"\A\d{1,5}\.\d{1,5}\.\d{1,5}\z") || !Version.TryParse(value,out var parsed))
            throw new InvalidDataException("Số phiên bản không hợp lệ.");
        return parsed;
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
