using System.Diagnostics;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using VTVL.Update;

namespace VTVLAppBatchTool;

public sealed partial class Form1 : Form
{
    private const string AppVersion = "0.1.10";
    private const string UpdateManifestUrl = "https://raw.githubusercontent.com/thanh271006/VTVL-Tools-Updates/main/updates/app-batch.json";
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252) };
    private readonly AuditLogger _logger = new();
    private readonly UpdateService _updateService = new();
    private CancellationTokenSource? _cts;
    private string? _inputPath;
    private bool _webReady;

    public Form1()
    {
        Text = "VTVL | Xử lý hồ sơ trên ứng dụng";
        StartPosition = FormStartPosition.CenterScreen;
        Width = 1440;
        Height = 940;
        MinimumSize = new Size(1100, 760);
        BackColor = Color.FromArgb(248, 250, 252);
        AutoScaleMode = AutoScaleMode.None;
        Icon = TryGetIcon();
        Controls.Add(_web);
        Shown += async (_, _) => await InitializeWebViewAsync();
    }

    private static Icon? TryGetIcon()
    {
        try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch { return null; }
    }

    private async Task InitializeWebViewAsync()
    {
        try
        {
            await _web.EnsureCoreWebView2Async();
            _web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            _web.CoreWebView2.Settings.IsStatusBarEnabled = false;
            _web.CoreWebView2.Settings.AreDevToolsEnabled = false;
            _web.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
            var page = Path.Combine(AppContext.BaseDirectory, "ui", "index.html");
            if (!File.Exists(page)) throw new FileNotFoundException("Không tìm thấy giao diện dùng chung.", page);
            _web.CoreWebView2.Navigate(new Uri(page).AbsoluteUri + "?mode=batch");
            _webReady = true;
            Post("status", new { text = "Sẵn sàng", tone = "ready" });
        }
        catch (Exception ex)
        {
            StartupDiagnostics.Write(ex, "VTVLAppBatchTool");
            MessageBox.Show(this, $"Không thể tải giao diện VTVL.\n\n{ex.Message}", "Lỗi khởi động", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var document = JsonDocument.Parse(e.WebMessageAsJson);
            var root = document.RootElement;
            var type = root.GetProperty("type").GetString() ?? string.Empty;
            switch (type)
            {
                case "ready":
                    Post("status", new { text = "Sẵn sàng", tone = "ready" });
                    AppendLog("Đã mở giao diện VTVL 0.1.10.");
                    break;
                case "chooseFile": Browse(); break;
                case "start":
                    var attempts = root.TryGetProperty("attempts", out var attemptsElement) && attemptsElement.TryGetInt32(out var parsedAttempts) ? parsedAttempts : 2;
                    await StartAsync(attempts);
                    break;
                case "stop": _cts?.Cancel(); break;
                case "update": await CheckForUpdateAsync(); break;
                case "export": OpenLogFolder(); break;
            }
        }
        catch (Exception ex)
        {
            AppendLog($"Lỗi giao diện: {ex.Message}");
            Post("status", new { text = "Có lỗi", tone = "bad" });
        }
    }

    private void Browse()
    {
        using var dialog = new OpenFileDialog { Filter = "Excel/CSV (*.xlsx;*.xlsm;*.csv)|*.xlsx;*.xlsm;*.csv|Tất cả|*.*", CheckFileExists = true, Title = "Chọn file danh sách đơn vị" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var units = InputReader.Read(dialog.FileName);
            _inputPath = dialog.FileName;
            Post("file", new { name = Path.GetFileName(dialog.FileName), count = units.Count });
            Post("status", new { text = "Đã chọn file", tone = "ready" });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "File không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Post("status", new { text = "File lỗi", tone = "bad" });
        }
    }

    private async Task StartAsync(int maxAttempts)
    {
        if (string.IsNullOrWhiteSpace(_inputPath)) { ShowUiError("Hãy chọn file danh sách trước khi bắt đầu."); return; }
        IReadOnlyList<UnitWorkItem> units;
        try { units = InputReader.Read(_inputPath); }
        catch (Exception ex) { ShowUiError(ex.Message); return; }

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        Post("clear");
        Post("metrics", new { metricTotal = units.Count.ToString(), metricSuccess = "0", metricFailed = "0", metricCurrent = "0" });
        Post("status", new { text = "Đang chạy", tone = "busy" });
        AppendLog($"Đã đọc {units.Count} đơn vị từ file Excel.");
        try
        {
            using var automation = new AppAutomation();
            var success = 0; var failed = 0; var completed = 0;
            foreach (var unit in units)
            {
                _cts.Token.ThrowIfCancellationRequested();
                Post("metrics", new { metricCurrent = $"{completed + 1}/{units.Count}", metricCurrentNote = $"Đơn vị hiện tại: {unit.UnitCode}" });
                var result = await automation.RunAsync(unit, TimeSpan.FromSeconds(60), Math.Clamp(maxAttempts, 1, 5), _cts.Token, AppendLog);
                _logger.Write(result);
                if (result.Status == WorkStatus.Success) success++; else failed++;
                Post("metrics", new { metricSuccess = success.ToString(), metricFailed = failed.ToString() });
                Post("row", new { data = new { code = unit.UnitCode, name = unit.UnitName, status = StatusText(result.Status), tone = result.Status == WorkStatus.Success ? "success" : result.Status == WorkStatus.Failed ? "failed" : "current", step = StepText(result.Step), attempts = result.Attempts, message = result.Message } });
                completed++;
                AppendLog($"{unit.UnitCode}: {StatusText(result.Status)} – {result.Message}");
            }
            Post("metrics", new { metricCurrent = _cts.IsCancellationRequested ? "Đã dừng" : "Xong", metricCurrentNote = _cts.IsCancellationRequested ? "Đã dừng theo yêu cầu" : "Đã hoàn tất danh sách" });
            Post("status", new { text = _cts.IsCancellationRequested ? "Đã dừng" : "Hoàn tất", tone = _cts.IsCancellationRequested ? "busy" : "ready" });
        }
        catch (OperationCanceledException)
        {
            Post("metrics", new { metricCurrent = "Đã dừng", metricCurrentNote = "Đã dừng theo yêu cầu" });
            Post("status", new { text = "Đã dừng", tone = "busy" });
            AppendLog("Đã dừng theo yêu cầu người dùng.");
        }
        catch (Exception ex)
        {
            Post("status", new { text = "Có lỗi", tone = "bad" });
            AppendLog($"Lỗi toàn cục: {ex.Message}");
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
        }
    }

    private async Task CheckForUpdateAsync()
    {
        try
        {
            var settings = UpdateConfiguration.LoadOrCreate("VTVLAppBatchTool", "VTVLAppBatchTool-Setup.exe", UpdateManifestUrl);
            Post("status", new { text = "Đang kiểm tra", tone = "busy" });
            var current = typeof(Form1).Assembly.GetName().Version?.ToString(3) ?? AppVersion;
            var result = await _updateService.CheckAsync(current, settings);
            if (!result.Available)
            {
                Post("status", new { text = "Đã cập nhật", tone = "ready" });
                MessageBox.Show(this, result.Message, "Cập nhật phần mềm", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var ask = MessageBox.Show(this, $"Có phiên bản {result.LatestVersion}.\n\n{result.Message}\n\nTải và cài ngay?", "Cập nhật phần mềm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ask != DialogResult.Yes || result.Manifest is null) return;
            var path = await _updateService.DownloadAndVerifyAsync(result.Manifest, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VTVLAppBatchTool", "updates"));
            UpdateRunner.Start(path, Application.ExecutablePath);
            Close();
        }
        catch (Exception ex)
        {
            Post("status", new { text = "Cập nhật lỗi", tone = "bad" });
            MessageBox.Show(this, $"Không cập nhật được: {ex.Message}", "Cập nhật phần mềm", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OpenLogFolder()
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe", _logger.DirectoryPath) { UseShellExecute = true }); }
        catch (Exception ex) { AppendLog($"Không mở được thư mục log: {ex.Message}"); }
    }

    private void ShowUiError(string message)
    {
        Post("status", new { text = "Cần kiểm tra", tone = "bad" });
        MessageBox.Show(this, message, "Thiếu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void AppendLog(string message)
    {
        if (InvokeRequired) { BeginInvoke(() => AppendLog(message)); return; }
        Post("log", new { text = $"[{DateTime.Now:HH:mm:ss}] {message}" });
    }

    private void Post(string type, object? data = null)
    {
        if (!_webReady || _web.CoreWebView2 is null) return;
        object payload = data is null ? new { type } : new { type, data };
        _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
    }

    private static string StatusText(WorkStatus status) => status switch
    {
        WorkStatus.Pending => "Đang chờ", WorkStatus.Success => "Thành công", WorkStatus.InvalidInput => "Dữ liệu đầu vào không hợp lệ", WorkStatus.AppNotFound => "Không tìm thấy ứng dụng", WorkStatus.LoginFailed => "Đăng nhập thất bại", WorkStatus.SyncFailed => "Đồng bộ thất bại", WorkStatus.DeleteFailed => "Xóa biểu thất bại", WorkStatus.ImportFailed => "Nạp dữ liệu thất bại", WorkStatus.ValidationFailed => "Kiểm tra dữ liệu thất bại", WorkStatus.SubmitFailed => "Giao nộp thất bại", WorkStatus.UiNotRecognized => "Không nhận diện được giao diện", WorkStatus.NetworkError => "Lỗi mạng", _ => "Thất bại"
    };

    private static string StepText(string? step) => step switch
    {
        "attach_app" => "Kết nối ứng dụng", "logout_existing_session" => "Đăng xuất phiên cũ", "login" => "Đăng nhập", "sync_from_server" => "Đồng bộ từ máy chủ", "delete_forms" => "Xóa các biểu", "import_excel" => "Nạp file Excel", "commit_import" => "Kết chuyển dữ liệu", "validate_all" => "Kiểm tra và giao nộp", "logout_after_submit" => "Đăng xuất", "initializing" => "Khởi tạo", _ => string.IsNullOrWhiteSpace(step) ? "Chưa xác định" : "Bước kỹ thuật"
    };
}
