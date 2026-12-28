using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace VTVLAppBatchTool;

public sealed class AppAutomation : IDisposable
{
    private readonly UIA3Automation _automation = new();
    private readonly string _titleFragment;
    private readonly string _diagnosticsDir;
    private Window? _window;
    private string _step = "initializing";
    public AppAutomation(string titleFragment = "HỆ THỐNG NHẬP LIỆU")
    {
        _titleFragment = titleFragment;
        _diagnosticsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VTVLAppBatchTool", "diagnostics");
        Directory.CreateDirectory(_diagnosticsDir);
    }
    public void Dispose() => _automation.Dispose();

    public async Task<WorkResult> RunAsync(UnitWorkItem unit, TimeSpan timeout, int maxAttempts, CancellationToken token, Action<string>? progress = null)
    {
        var started = DateTimeOffset.Now;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                _step = "attach_app"; Attach(timeout);
                _step = "logout_existing_session"; await EnsureLoginScreen(timeout, token);
                _step = "login"; await Login(unit.Username, unit.Password, timeout, token);
                _step = "sync_from_server"; await ClickAndWait(["Đồng bộ dữ liệu", "Cập nhật từ máy chủ"], timeout, token);
                _step = "delete_forms"; await DeleteForms(timeout, token, progress);
                _step = "import_excel"; await ImportExcel(unit.InputFile, timeout, token);
                _step = "commit_import"; await ClickAndWait(["Kết chuyển dữ liệu vào hồ sơ", "Kết chuyển", "Tiếp tục"], timeout, token);
                _step = "validate_all"; await ValidateAndSend(timeout, token);
                _step = "logout_after_submit"; await Logout(timeout, token);
                return Result(unit, WorkStatus.Success, started, attempt, "Đã đồng bộ, xóa, nạp, kiểm tra, giao nộp và đăng xuất.");
            }
            catch (OperationCanceledException)
            {
                return Failure(unit, WorkStatus.Failed, started, attempt, "Đã dừng theo yêu cầu.", null, null);
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                progress?.Invoke($"{unit.UnitCode}: lỗi tạm thời ở {_step}: {Sanitize(ex.Message)}; thử lại.");
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), token);
            }
            catch (Exception ex)
            {
                var status = Classify(ex, _step);
                var diag = Capture(unit, status, ex);
                return Failure(unit, status, started, attempt, Sanitize(ex.Message), ex, diag);
            }
        }
        return Failure(unit, WorkStatus.Failed, started, maxAttempts, "Hết số lần thử.", null, Capture(unit, WorkStatus.Failed, null));
    }

    private WorkResult Result(UnitWorkItem u, WorkStatus s, DateTimeOffset start, int attempts, string msg) => new(u, s, start, DateTimeOffset.Now, msg, _step, attempts);
    private WorkResult Failure(UnitWorkItem u, WorkStatus s, DateTimeOffset start, int attempts, string msg, Exception? ex, string? diag) => new(u, s, start, DateTimeOffset.Now, diag is null ? msg : $"{msg} | Chẩn đoán: {diag}", _step, attempts, diag);

    private void Attach(TimeSpan timeout)
    {
        var end = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < end)
        {
            var desktop = _automation.GetDesktop();
            foreach (var element in desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window)))
            {
                var name = element.Properties.Name.ValueOrDefault ?? "";
                if (name.Contains(_titleFragment, StringComparison.OrdinalIgnoreCase)) { _window = element.AsWindow(); _window.SetForeground(); return; }
            }
            Thread.Sleep(400);
        }
        throw new InvalidOperationException("Không tìm thấy cửa sổ Desktop App VTVL.");
    }

    private async Task EnsureLoginScreen(TimeSpan timeout, CancellationToken token)
    {
        if (_window is null) throw new InvalidOperationException("Chưa kết nối Desktop App.");
        if (IsLoginScreen()) return;
        if (HasWorkspace()) { await Logout(timeout, token); return; }
        throw new InvalidOperationException("Giao diện hiện tại không phải màn đăng nhập hoặc Trang làm việc.");
    }

    private async Task Login(string username, string password, TimeSpan timeout, CancellationToken token)
    {
        var end = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < end)
        {
            token.ThrowIfCancellationRequested();
            var edits = VisibleEdits();
            if (edits.Length == 2)
            {
                SetText(edits[0], username); SetText(edits[1], password);
                var login = FindButton("Đăng nhập", "Login") ?? throw new InvalidOperationException("Không thấy nút Đăng nhập.");
                login.Click(); await Task.Delay(900, token);
                if (HasLoginError()) throw new InvalidOperationException("Tên đăng nhập hoặc mật khẩu không đúng.");
                return;
            }
            await Task.Delay(300, token);
        }
        throw new TimeoutException("Không thấy màn hình đăng nhập.");
    }

    private async Task ClickAndWait(string[] labels, TimeSpan timeout, CancellationToken token)
    {
        var element = FindClickable(labels) ?? throw new InvalidOperationException($"Không tìm thấy thao tác: {string.Join(" / ", labels)}");
        element.Click(); await Task.Delay(700, token); await ConfirmIfPresent(token);
    }

    private async Task DeleteForms(TimeSpan timeout, CancellationToken token, Action<string>? progress)
    {
        await ClickAndWait(["Nhập 09 biểu"], timeout, token);
        var tabs = new[] { "D2", "Dự báo", "D1", "C3", "C2", "B2 chi tiết", "B1", "A2", "C1", "A1" };
        foreach (var tab in tabs)
        {
            token.ThrowIfCancellationRequested();
            progress?.Invoke($"Xóa dữ liệu biểu {tab}");
            var tabElement = FindClickable([tab]);
            if (tabElement is null) throw new InvalidOperationException($"Không tìm thấy tab biểu {tab}.");
            tabElement.Click(); await Task.Delay(250, token);
            var selectAll = FindButton("Chọn tất cả", "Select all");
            if (selectAll is not null) selectAll.Click(); else SendKeys.SendWait("^a");
            await Task.Delay(150, token);
            var delete = FindButton("Xóa dòng", "Xoá dòng", "Xóa");
            if (delete is null) throw new InvalidOperationException($"Không tìm thấy nút Xóa dòng ở biểu {tab}.");
            delete.Click(); await Task.Delay(300, token); await ConfirmIfPresent(token); await Task.Delay(450, token);
        }
    }

    private async Task ImportExcel(string path, TimeSpan timeout, CancellationToken token)
    {
        await ClickAndWait(["Nhập từ Excel"], timeout, token);
        await Task.Delay(400, token);
        var dialog = FindExternalDialog();
        if (dialog is null) throw new InvalidOperationException("Không tìm thấy hộp chọn file Excel.");
        var edits = dialog.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit)).Where(IsVisible).ToArray();
        if (edits.Length == 0) throw new InvalidOperationException("Hộp chọn file không có ô nhập đường dẫn.");
        edits[0].AsTextBox().Text = path;
        var open = dialog.FindAllDescendants(cf => cf.ByControlType(ControlType.Button)).FirstOrDefault(b => (b.Properties.Name.ValueOrDefault ?? "").Contains("Open", StringComparison.OrdinalIgnoreCase) || (b.Properties.Name.ValueOrDefault ?? "").Contains("Mở", StringComparison.OrdinalIgnoreCase));
        if (open is null) throw new InvalidOperationException("Không tìm thấy nút Mở trong hộp chọn file.");
        open.Click(); await Task.Delay(1000, token);
    }

    private async Task ValidateAndSend(TimeSpan timeout, CancellationToken token)
    {
        await ClickAndWait(["Kiểm tra và gửi"], timeout, token);
        await ClickAndWait(["Kiểm tra toàn bộ dữ liệu", "Kiểm tra toàn bộ"], timeout, token);
        await Task.Delay(700, token);
        var text = UiText();
        if (text.Contains("chưa đạt", StringComparison.OrdinalIgnoreCase) || text.Contains("lỗi dữ liệu", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Kiểm tra toàn bộ còn lỗi dữ liệu.");
        await ClickAndWait(["Gửi dữ liệu lên máy chủ", "Giao nộp hồ sơ", "Giao nộp hồ sơ kê khai", "Gửi"], timeout, token);
        await Task.Delay(1000, token);
    }

    private async Task ConfirmIfPresent(CancellationToken token)
    {
        var text = UiText();
        var looksLikeConfirmation = text.Contains("xác nhận", StringComparison.OrdinalIgnoreCase)
            || text.Contains("bạn có chắc", StringComparison.OrdinalIgnoreCase)
            || text.Contains("kết chuyển dữ liệu", StringComparison.OrdinalIgnoreCase);
        if (!looksLikeConfirmation) return;
        var confirm = FindButton("Xác nhận", "Đồng ý", "Có", "Tiếp tục", "Kết chuyển dữ liệu vào hồ sơ");
        if (confirm is null) throw new InvalidOperationException("Có hộp xác nhận nhưng không nhận diện được nút xác nhận.");
        confirm.Click(); await Task.Delay(600, token);
    }

    private async Task Logout(TimeSpan timeout, CancellationToken token)
    {
        var account = FindButton("Cán bộ kê khai", "Tài khoản") ?? TopRightButton();
        if (account is null) throw new InvalidOperationException("Không tìm thấy menu tài khoản để đăng xuất.");
        account.Click(); await Task.Delay(200, token);
        var logout = FindButton("Đăng xuất", "Đang xuất", "Logout") ?? throw new InvalidOperationException("Không thấy nút Đăng xuất.");
        logout.Click(); await Task.Delay(600, token);
    }

    private bool IsLoginScreen() => VisibleEdits().Length == 2 && FindButton("Đăng nhập", "Login") is not null;
    private bool HasWorkspace() => UiText().Contains("Trang làm việc", StringComparison.OrdinalIgnoreCase) || UiText().Contains("Nhập 09 biểu", StringComparison.OrdinalIgnoreCase);
    private bool HasLoginError() { var t = UiText(); return t.Contains("sai mật khẩu", StringComparison.OrdinalIgnoreCase) || t.Contains("không đúng", StringComparison.OrdinalIgnoreCase) || t.Contains("đăng nhập thất bại", StringComparison.OrdinalIgnoreCase); }
    private string UiText() => string.Join(" ", (_window?.FindAllDescendants() ?? []).SelectMany(e => new[] { e.Properties.Name.ValueOrDefault, e.Properties.HelpText.ValueOrDefault }).Where(s => !string.IsNullOrWhiteSpace(s)));
    private AutomationElement[] VisibleEdits() => (_window?.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit)) ?? []).Where(IsVisible).OrderBy(e => e.BoundingRectangle.Top).ToArray();
    private AutomationElement? FindButton(params string[] labels) => FindClickable(labels, ControlType.Button);
    private AutomationElement? FindClickable(string[] labels, ControlType? type = null)
    {
        var elements = (_window?.FindAllDescendants() ?? []).Where(IsVisible).Where(e => type is null || e.ControlType == type.Value).ToArray();
        var exact = elements.Where(e => labels.Any(l => string.Equals(e.Properties.Name.ValueOrDefault, l, StringComparison.OrdinalIgnoreCase))).ToArray();
        if (exact.Length > 1)
            throw new InvalidOperationException($"Có {exact.Length} điều khiển trùng nhãn: {string.Join(" / ", labels)}.");
        if (exact.Length == 1) return exact[0];

        var partial = elements.Where(e => labels.Any(l => (e.Properties.Name.ValueOrDefault ?? "").Contains(l, StringComparison.OrdinalIgnoreCase))).ToArray();
        if (partial.Length > 1)
            throw new InvalidOperationException($"Có {partial.Length} điều khiển gần giống nhãn: {string.Join(" / ", labels)}.");
        return partial.SingleOrDefault();
    }
    private AutomationElement? FindExternalDialog()
    {
        var desktop = _automation.GetDesktop();
        return desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window)).FirstOrDefault(w => { var n = w.Properties.Name.ValueOrDefault ?? ""; return n.Contains("Open", StringComparison.OrdinalIgnoreCase) || n.Contains("Mở", StringComparison.OrdinalIgnoreCase) || n.Contains("Chọn", StringComparison.OrdinalIgnoreCase); });
    }
    private AutomationElement? TopRightButton() => (_window?.FindAllDescendants(cf => cf.ByControlType(ControlType.Button)) ?? []).Where(IsVisible).Where(b => b.BoundingRectangle.Top < 180).OrderByDescending(b => b.BoundingRectangle.Right).FirstOrDefault();
    private static bool IsVisible(AutomationElement e) => !e.Properties.IsOffscreen.ValueOrDefault && e.Properties.IsEnabled.ValueOrDefault && e.BoundingRectangle.Width > 0 && e.BoundingRectangle.Height > 0;
    private static void SetText(AutomationElement e, string value) => e.AsTextBox().Text = value;
    private static WorkStatus Classify(Exception ex, string step) => step.Contains("login") ? WorkStatus.LoginFailed : step.Contains("sync") ? WorkStatus.SyncFailed : step.Contains("delete") ? WorkStatus.DeleteFailed : step.Contains("import") || step.Contains("commit") ? WorkStatus.ImportFailed : step.Contains("validate") || step.Contains("submit") ? WorkStatus.SubmitFailed : WorkStatus.UiNotRecognized;
    private static string Sanitize(string value) => value.Replace("password", "credential", StringComparison.OrdinalIgnoreCase);
    private string? Capture(UnitWorkItem u, WorkStatus status, Exception? ex)
    {
        try
        {
            var safe = string.Concat((u.UnitCode + "_" + u.Username).Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            var path = Path.Combine(_diagnosticsDir, $"{DateTime.Now:yyyyMMdd-HHmmss}_{safe}_{status}.ui.txt");
            var lines = new List<string> { $"Time: {DateTimeOffset.Now:O}", $"Step: {_step}", $"Status: {status}", $"Exception: {ex?.GetType().FullName}", $"Message: {Sanitize(ex?.Message ?? "")}" };
            if (_window is not null)
            {
                lines.Add($"Window: {_window.Properties.Name.ValueOrDefault}");
                foreach (var e in _window.FindAllDescendants()) lines.Add($"{e.ControlType}: {e.Properties.Name.ValueOrDefault}");
                _window.CaptureToFile(Path.ChangeExtension(path, ".png"));
            }
            File.WriteAllLines(path, lines); return path;
        }
        catch { return null; }
    }
}
