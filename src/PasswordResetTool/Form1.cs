using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using VTVL.Update;

namespace PasswordResetTool;

public sealed partial class Form1 : Form
{
    private const string AppVersion = "0.1.10";
    private const string UpdateManifestUrl = "https://raw.githubusercontent.com/thanh271006/VTVL-Tools-Updates/main/updates/password-reset.json";
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252) };
    private readonly AuditLogger _logger = new();
    private readonly UpdateService _updateService = new();
    private CancellationTokenSource? _cts;
    private string? _inputPath;
    private bool _webReady;

    public Form1()
    {
        Text = "VTVL | Đổi mật khẩu hàng loạt";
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
            _web.CoreWebView2.Navigate(new Uri(page).AbsoluteUri + "?mode=password");
            _webReady = true;
            Post("status", new { text = "Sẵn sàng", tone = "ready" });
        }
        catch (Exception ex)
        {
            StartupDiagnostics.Write(ex, "VTVLPasswordResetTool");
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
                case "chooseFile": BrowseFile(); break;
                case "start":
                    var password = root.TryGetProperty("password", out var passwordElement) ? passwordElement.GetString() ?? "" : "";
                    var attempts = root.TryGetProperty("attempts", out var attemptsElement) && attemptsElement.TryGetInt32(out var parsedAttempts) ? parsedAttempts : 2;
                    await StartAsync(password, attempts);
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

    private void BrowseFile()
    {
        using var dialog = new OpenFileDialog { Filter = "Excel/CSV (*.xlsx;*.xlsm;*.csv)|*.xlsx;*.xlsm;*.csv|Tất cả|*.*", CheckFileExists = true, Title = "Chọn file danh sách tài khoản" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var accounts = SpreadsheetReader.Read(dialog.FileName);
            _inputPath = dialog.FileName;
            Post("file", new { name = Path.GetFileName(dialog.FileName), count = accounts.Count });
            Post("status", new { text = "Đã chọn file", tone = "ready" });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "File không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Post("status", new { text = "File lỗi", tone = "bad" });
        }
    }

    private async Task StartAsync(string newPassword, int maxAttempts)
    {
        if (string.IsNullOrWhiteSpace(_inputPath)) { ShowUiError("Hãy chọn file danh sách trước khi bắt đầu."); return; }
        if (newPassword.Length < 8) { ShowUiError("Mật khẩu mới phải có ít nhất 8 ký tự."); return; }
        IReadOnlyList<AccountRecord> accounts;
        try { accounts = SpreadsheetReader.Read(_inputPath); }
        catch (Exception ex) { ShowUiError(ex.Message); return; }

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        Post("clear");
        Post("metrics", new { metricTotal = accounts.Count.ToString(), metricSuccess = "0", metricFailed = "0", metricCurrent = "0" });
        Post("status", new { text = "Đang chạy", tone = "busy" });
        AppendLog($"Đã đọc {accounts.Count} tài khoản từ file Excel.");
        var options = new WorkflowOptions(newPassword, "HỆ THỐNG NHẬP LIỆU", TimeSpan.FromSeconds(45), Math.Clamp(maxAttempts, 1, 5), true);
        try
        {
            using var automation = new WindowsAppAutomation(options.ApplicationTitleFragment);
            var success = 0; var failed = 0; var completed = 0;
            foreach (var account in accounts)
            {
                _cts.Token.ThrowIfCancellationRequested();
                Post("metrics", new { metricCurrent = $"{completed + 1}/{accounts.Count}", metricCurrentNote = $"Đơn vị hiện tại: {account.UnitCode}" });
                var result = await Task.Run(() => automation.ResetAsync(account, options, _cts.Token, AppendLog), _cts.Token);
                _logger.Write(result);
                if (result.Status is ResetStatus.Success or ResetStatus.AlreadyChanged) success++; else failed++;
                Post("metrics", new { metricSuccess = success.ToString(), metricFailed = failed.ToString() });
                Post("row", new { data = new { code = account.UnitCode, name = account.UnitName, status = StatusText(result.Status), tone = result.Status is ResetStatus.Success or ResetStatus.AlreadyChanged ? "success" : result.Status == ResetStatus.Failed ? "failed" : "current", step = StepText(result.FailureStep), attempts = result.Attempts, message = result.Message } });
                completed++;
                AppendLog($"{account.Username}: {StatusText(result.Status)} – {result.Message}");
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
            var settings = UpdateConfiguration.LoadOrCreate("VTVLPasswordResetTool", "PasswordResetTool-Setup.exe", UpdateManifestUrl);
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
            var path = await _updateService.DownloadAndVerifyAsync(result.Manifest, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VTVLPasswordResetTool", "updates"));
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

    private static string StatusText(ResetStatus status) => status switch
    {
        ResetStatus.Pending => "Đang chờ", ResetStatus.Success => "Thành công", ResetStatus.AlreadyChanged => "Đã đổi trước đó", ResetStatus.InvalidInput => "Dữ liệu đầu vào không hợp lệ", ResetStatus.WrongTemporaryPassword => "Sai mật khẩu tạm", ResetStatus.PasswordChangeFailed => "Đổi mật khẩu thất bại", ResetStatus.AccountLocked => "Tài khoản bị khóa", ResetStatus.CaptchaRequired => "Cần xác nhận CAPTCHA", ResetStatus.NetworkError => "Lỗi mạng", ResetStatus.AppNotFound => "Không tìm thấy ứng dụng", ResetStatus.UiNotRecognized => "Không nhận diện được giao diện", _ => "Thất bại"
    };

    private static string StepText(string? step) => step switch
    {
        "attach_app" => "Kết nối ứng dụng", "logout_existing_session" => "Đăng xuất phiên cũ", "login_with_temporary_password" => "Đăng nhập bằng mật khẩu tạm", "detect_password_change_page" => "Kiểm tra màn đổi mật khẩu", "change_password" => "Đổi mật khẩu mới", "wait_for_workspace" => "Chờ vào Trang làm việc", "logout_for_verification" => "Đăng xuất để xác minh", "verify_with_new_password" => "Xác minh bằng mật khẩu mới", _ => string.IsNullOrWhiteSpace(step) ? "Chưa xác định" : "Bước kỹ thuật"
    };
}
