using System.Text;
using System.Text.Json;

namespace PasswordResetTool;

public sealed class AuditLogger
{
    private readonly string _directory;
    private readonly object _gate = new();
    private readonly string _jsonlPath;
    private readonly string _csvPath;

    public AuditLogger(string? directory = null)
    {
        _directory = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VTVLPasswordResetTool", "logs");
        Directory.CreateDirectory(_directory);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        _jsonlPath = Path.Combine(_directory, $"password-reset-{stamp}.jsonl");
        _csvPath = Path.Combine(_directory, $"password-reset-{stamp}.csv");
    }

    public string DirectoryPath => _directory;

    public void Write(ResetResult result)
    {
        var safe = new
        {
            result.Account.UnitCode,
            result.Account.UnitName,
            result.Account.Username,
            result.Status,
            result.StartedAt,
            result.FinishedAt,
            result.Duration,
            result.Message,
            result.Attempts,
            result.FailureStep,
            result.ExceptionType,
            result.DiagnosticsPath
        };
        lock (_gate)
        {
            File.AppendAllText(_jsonlPath, JsonSerializer.Serialize(safe) + Environment.NewLine, Encoding.UTF8);
            if (!File.Exists(_csvPath)) File.AppendAllText(_csvPath, "UnitCode,UnitName,Username,Status,StartedAt,FinishedAt,Duration,Message,Attempts,FailureStep,ExceptionType,DiagnosticsPath" + Environment.NewLine, Encoding.UTF8);
            var fields = new[]
            {
                result.Account.UnitCode, result.Account.UnitName, result.Account.Username, result.Status.ToString(),
                result.StartedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), result.FinishedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                result.Duration, result.Message, result.Attempts.ToString(), result.FailureStep ?? "", result.ExceptionType ?? "", result.DiagnosticsPath ?? ""
            };
            File.AppendAllText(_csvPath, string.Join(",", fields.Select(value => CsvEscape(value))) + Environment.NewLine, Encoding.UTF8);
        }
    }

    private static string CsvEscape(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}
