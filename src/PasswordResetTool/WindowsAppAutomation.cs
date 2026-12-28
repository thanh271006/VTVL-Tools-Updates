using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.UIA3;
using System.Diagnostics;

namespace PasswordResetTool;

/// <summary>
/// Adapter dành cho Desktop App VTVL chạy trực tiếp trên Windows.
/// Không sử dụng tọa độ cố định: ưu tiên tên điều khiển và loại điều khiển UIA.
/// </summary>
public sealed class WindowsAppAutomation : IDisposable
{
    private readonly UIA3Automation _automation = new();
    private readonly string _titleFragment;
    private Window? _window;
    private string _currentStep = "initializing";
    private readonly string _diagnosticsDirectory;

    public WindowsAppAutomation(string titleFragment = "HỆ THỐNG NHẬP LIỆU")
    {
        _titleFragment = titleFragment;
        _diagnosticsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VTVLPasswordResetTool", "diagnostics");
        Directory.CreateDirectory(_diagnosticsDirectory);
    }

    public void Dispose() => _automation.Dispose();

    public async Task<ResetResult> ResetAsync(AccountRecord account, WorkflowOptions options, CancellationToken token, Action<string>? progress = null)
    {
        var started = DateTimeOffset.Now;
        var attempts = 0;
        try
        {
            for (attempts = 1; attempts <= options.MaxAttempts; attempts++)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    progress?.Invoke($"Đang xử lý {account.Username} (lần thử {attempts})");
                    _currentStep = "attach_app";
                    AttachOrThrow(options.UiTimeout);
                    _currentStep = "logout_existing_session";
                    await EnsureLoggedOutAsync(options.UiTimeout, token, progress);
                    _currentStep = "login_with_temporary_password";
                    await LoginAsync(account.Username, account.TemporaryPassword, options.UiTimeout, token, progress);

                    _currentStep = "detect_password_change_page";
                    if (IsPasswordChangePage())
                    {
                        progress?.Invoke("Phát hiện màn bắt buộc đổi mật khẩu");
                        _currentStep = "change_password";
                        await ChangePasswordAsync(account.TemporaryPassword, options.NewPassword, options.UiTimeout, token);
                    }
                    else if (LooksLikeWorkspace(account.Username))
                    {
                        return NewResult(account, ResetStatus.AlreadyChanged, started, attempts, "Tài khoản đã đăng nhập được; không xuất hiện màn đổi mật khẩu.");
                    }
                    else
                    {
                        return NewResult(account, ResetStatus.UiNotRecognized, started, attempts, "Không nhận diện được màn hình sau đăng nhập.");
                    }

                    _currentStep = "wait_for_workspace";
                    await WaitForWorkspaceAsync(account.Username, options.UiTimeout, token);
                    if (options.VerifyWithNewPassword)
                    {
                        _currentStep = "logout_for_verification";
                        await LogoutAsync(options.UiTimeout, token);
                        _currentStep = "verify_with_new_password";
                        await LoginAsync(account.Username, options.NewPassword, options.UiTimeout, token, progress);
                        if (!LooksLikeWorkspace(account.Username))
                            return NewResult(account, ResetStatus.PasswordChangeFailed, started, attempts, "Đổi mật khẩu xong nhưng đăng nhập xác minh không vào được Trang làm việc.");
                    }
                    return NewResult(account, ResetStatus.Success, started, attempts, "Đổi mật khẩu và xác minh thành công.");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex) when (attempts < options.MaxAttempts)
                {
                    progress?.Invoke($"Lỗi tạm thời: {SanitizeError(ex.Message)}. Sẽ thử lại.");
                    await Task.Delay(TimeSpan.FromSeconds(Math.Min(8, attempts * 2)), token);
                }
                catch (Exception ex)
                {
                    var status = Classify(ex);
                    var message = SanitizeError(ex.Message, account.TemporaryPassword, options.NewPassword);
                    var diagnostics = CaptureDiagnostics(account, status, ex);
                    return FailureResult(account, status, started, attempts, message, ex, diagnostics);
                }
            }
            var exhaustedDiagnostics = CaptureDiagnostics(account, ResetStatus.Failed, new InvalidOperationException("Hết số lần thử."));
            return FailureResult(account, ResetStatus.Failed, started, attempts, "Hết số lần thử.", null, exhaustedDiagnostics);
        }
        catch (OperationCanceledException)
        {
            var stoppedDiagnostics = CaptureDiagnostics(account, ResetStatus.Failed, new OperationCanceledException("Đã dừng theo yêu cầu người dùng."));
            return FailureResult(account, ResetStatus.Failed, started, attempts, "Đã dừng theo yêu cầu người dùng.", null, stoppedDiagnostics);
        }
    }

    private ResetResult NewResult(AccountRecord account, ResetStatus status, DateTimeOffset started, int attempts, string message)
        => new(account, status, started, DateTimeOffset.Now, message, attempts);

    private ResetResult FailureResult(AccountRecord account, ResetStatus status, DateTimeOffset started, int attempts, string message, Exception? ex, string? diagnostics)
    {
        var full = diagnostics is null ? message : $"{message} | Chẩn đoán: {diagnostics}";
        return new ResetResult(account, status, started, DateTimeOffset.Now, full, attempts, _currentStep, ex?.GetType().Name, diagnostics);
    }

    private void AttachOrThrow(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            var desktop = _automation.GetDesktop();
            var candidates = desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window));
            foreach (var candidate in candidates)
            {
                var name = candidate.Properties.Name.ValueOrDefault ?? string.Empty;
                if (name.Contains(_titleFragment, StringComparison.OrdinalIgnoreCase))
                {
                    _window = candidate.AsWindow();
                    _window.SetForeground();
                    return;
                }
            }
            Thread.Sleep(500);
        }
        throw new InvalidOperationException("Không tìm thấy cửa sổ Desktop App VTVL. Hãy mở ứng dụng trước khi chạy.");
    }

    private async Task EnsureLoggedOutAsync(TimeSpan timeout, CancellationToken token, Action<string>? progress)
    {
        if (_window is null) throw new InvalidOperationException("Chưa kết nối cửa sổ ứng dụng.");
        if (IsLoginPage()) return;
        if (LooksLikeWorkspace(string.Empty))
        {
            progress?.Invoke("Tài khoản đang đăng nhập; thực hiện đăng xuất");
            await LogoutAsync(timeout, token);
            return;
        }
        await Task.Delay(500, token);
    }

    private async Task LoginAsync(string username, string password, TimeSpan timeout, CancellationToken token, Action<string>? progress)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            token.ThrowIfCancellationRequested();
            var edits = FindEditBoxes();
            if (edits.Length == 2 && FindButton("Đăng nhập", "Login") is not null)
            {
                SetText(edits[0], username);
                SetText(edits[1], password);
                var button = FindButton("Đăng nhập", "Login");
                if (button is null) throw new InvalidOperationException("Không tìm thấy nút Đăng nhập.");
                button.Click();
                await Task.Delay(900, token);
                if (HasCredentialError()) throw new InvalidOperationException("Tên đăng nhập hoặc mật khẩu không đúng.");
                return;
            }
            await Task.Delay(400, token);
        }
        throw new TimeoutException("Không thấy màn hình đăng nhập.");
    }

    private async Task ChangePasswordAsync(string current, string next, TimeSpan timeout, CancellationToken token)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            token.ThrowIfCancellationRequested();
            var edits = FindEditBoxes();
            if (edits.Length == 3 && FindButton("Lưu mật khẩu mới", "Lưu", "Save") is not null)
            {
                SetText(edits[0], current);
                SetText(edits[1], next);
                SetText(edits[2], next);
                var save = FindButton("Lưu mật khẩu mới", "Lưu", "Save");
                if (save is null) throw new InvalidOperationException("Không tìm thấy nút Lưu mật khẩu mới.");
                save.Click();
                await Task.Delay(900, token);
                if (IsPasswordChangePage()) throw new InvalidOperationException("Màn đổi mật khẩu vẫn còn sau khi bấm lưu.");
                return;
            }
            await Task.Delay(400, token);
        }
        throw new TimeoutException("Không thấy màn hình đổi mật khẩu.");
    }

    private async Task LogoutAsync(TimeSpan timeout, CancellationToken token)
    {
        if (_window is null) throw new InvalidOperationException("Chưa kết nối cửa sổ ứng dụng.");
        var accountButton = FindButton("Cán bộ kê khai", "Tài khoản")
            ?? FindAnyButtonNearTopRight();
        if (accountButton is not null) accountButton.Click();
        await Task.Delay(250, token);
        var logout = FindButton("Đăng xuất", "Đang xuất", "Logout");
        if (logout is null) throw new InvalidOperationException("Không tìm thấy mục Đăng xuất sau khi mở menu tài khoản.");
        logout.Click();
        await Task.Delay(800, token);
    }

    private async Task WaitForWorkspaceAsync(string expectedUsername, TimeSpan timeout, CancellationToken token)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            token.ThrowIfCancellationRequested();
            if (LooksLikeWorkspace(expectedUsername)) return;
            await Task.Delay(400, token);
        }
        throw new TimeoutException("Chưa vào được Trang làm việc sau khi đổi mật khẩu.");
    }

    private bool IsLoginPage()
    {
        return FindEditBoxes().Length == 2 && FindButton("Đăng nhập", "Login") is not null;
    }

    private bool IsPasswordChangePage()
    {
        var text = string.Join(" ", _window!.FindAllDescendants().Select(e => e.Properties.Name.ValueOrDefault).Where(s => !string.IsNullOrWhiteSpace(s)));
        return FindEditBoxes().Length >= 3 && (text.Contains("Đổi mật khẩu", StringComparison.OrdinalIgnoreCase) || text.Contains("Bắt buộc đổi mật khẩu", StringComparison.OrdinalIgnoreCase));
    }

    private bool LooksLikeWorkspace(string expectedUsername)
    {
        var text = GetUiText();
        var hasWorkspace = text.Contains("Trang làm việc", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Nhập 09 biểu", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Đồng bộ dữ liệu", StringComparison.OrdinalIgnoreCase);
        if (!hasWorkspace) return false;
        return string.IsNullOrWhiteSpace(expectedUsername)
            || text.Contains(expectedUsername, StringComparison.OrdinalIgnoreCase)
            || text.Contains("Chào đồng chí", StringComparison.OrdinalIgnoreCase);
    }

    private bool HasCredentialError()
    {
        var text = GetUiText();
        return text.Contains("sai mật khẩu", StringComparison.OrdinalIgnoreCase)
            || text.Contains("không đúng", StringComparison.OrdinalIgnoreCase)
            || text.Contains("đăng nhập thất bại", StringComparison.OrdinalIgnoreCase)
            || text.Contains("invalid username", StringComparison.OrdinalIgnoreCase)
            || text.Contains("invalid password", StringComparison.OrdinalIgnoreCase);
    }

    private string GetUiText()
    {
        if (_window is null) return string.Empty;
        return string.Join(" ", _window.FindAllDescendants()
            .SelectMany(e => new[] { e.Properties.Name.ValueOrDefault, e.Properties.HelpText.ValueOrDefault })
            .Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    private AutomationElement[] FindEditBoxes()
        => (_window?.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit)) ?? [])
            .Where(IsVisibleEnabled)
            .OrderBy(e => e.BoundingRectangle.Top)
            .ToArray();

    private static bool IsVisibleEnabled(AutomationElement element)
    {
        return !element.Properties.IsOffscreen.ValueOrDefault
            && element.Properties.IsEnabled.ValueOrDefault
            && element.BoundingRectangle.Width > 0
            && element.BoundingRectangle.Height > 0;
    }

    private AutomationElement? FindButton(params string[] names)
    {
        var buttons = (_window?.FindAllDescendants(cf => cf.ByControlType(ControlType.Button)) ?? [])
            .Where(IsVisibleEnabled)
            .ToArray();
        var exact = buttons.Where(button => names.Any(candidate => string.Equals(button.Properties.Name.ValueOrDefault, candidate, StringComparison.OrdinalIgnoreCase))).ToArray();
        if (exact.Length > 1)
            throw new InvalidOperationException($"Có {exact.Length} nút trùng nhãn: {string.Join(" / ", names)}.");
        if (exact.Length == 1) return exact[0];

        var partial = buttons.Where(button =>
        {
            var name = button.Properties.Name.ValueOrDefault ?? string.Empty;
            return names.Any(candidate => name.Contains(candidate, StringComparison.OrdinalIgnoreCase));
        }).ToArray();
        if (partial.Length > 1)
            throw new InvalidOperationException($"Có {partial.Length} nút gần giống nhãn: {string.Join(" / ", names)}.");
        return partial.SingleOrDefault();
    }

    private AutomationElement? FindAnyButtonNearTopRight()
    {
        var buttons = (_window?.FindAllDescendants(cf => cf.ByControlType(ControlType.Button)) ?? [])
            .Where(IsVisibleEnabled)
            .Where(b => b.BoundingRectangle.Top < 180)
            .ToArray();
        return buttons.OrderByDescending(b => b.BoundingRectangle.Right).ThenBy(b => b.BoundingRectangle.Top).FirstOrDefault();
    }

    private static void SetText(AutomationElement element, string value)
    {
        var box = element.AsTextBox();
        if (box.IsReadOnly) throw new InvalidOperationException("Ô nhập đang ở trạng thái chỉ đọc.");
        box.Text = value;
    }

    private string? CaptureDiagnostics(AccountRecord account, ResetStatus status, Exception? exception)
    {
        try
        {
            var safeUser = string.Concat(account.Username.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
            var prefix = $"{DateTime.Now:yyyyMMdd-HHmmss}_{safeUser}_{status}";
            var treePath = Path.Combine(_diagnosticsDirectory, prefix + ".ui.txt");
            var lines = new List<string>
            {
                $"Time: {DateTimeOffset.Now:O}",
                $"Step: {_currentStep}",
                $"Status: {status}",
                $"Exception: {exception?.GetType().FullName}",
                $"Message: {SanitizeError(exception?.Message ?? string.Empty, account.TemporaryPassword)}"
            };
            if (_window is not null)
            {
                lines.Add($"Window: {_window.Properties.Name.ValueOrDefault}");
                foreach (var element in _window.FindAllDescendants())
                {
                    var name = element.Properties.Name.ValueOrDefault;
                    var help = element.Properties.HelpText.ValueOrDefault;
                    if (!string.IsNullOrWhiteSpace(name) || !string.IsNullOrWhiteSpace(help))
                        lines.Add($"{element.ControlType}: name={name}; help={help}");
                }
                _window.CaptureToFile(Path.Combine(_diagnosticsDirectory, prefix + ".png"));
            }
            File.WriteAllLines(treePath, lines);
            return treePath;
        }
        catch { return null; }
    }

    private static string SanitizeError(string message, params string[] secrets)
    {
        var safe = message.Replace("password", "credential", StringComparison.OrdinalIgnoreCase);
        foreach (var secret in secrets.Where(s => !string.IsNullOrEmpty(s))) safe = safe.Replace(secret, "[redacted]", StringComparison.Ordinal);
        return safe;
    }

    private static ResetStatus Classify(Exception ex)
    {
        var text = ex.Message.ToLowerInvariant();
        if (text.Contains("không tìm thấy cửa sổ")) return ResetStatus.AppNotFound;
        if (text.Contains("captcha")) return ResetStatus.CaptchaRequired;
        if (text.Contains("mật khẩu") || text.Contains("password")) return ResetStatus.PasswordChangeFailed;
        if (text.Contains("network") || text.Contains("mạng") || text.Contains("timeout")) return ResetStatus.NetworkError;
        return ResetStatus.Failed;
    }
}
