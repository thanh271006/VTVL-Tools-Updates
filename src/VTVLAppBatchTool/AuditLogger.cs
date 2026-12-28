using System.Text;
using System.Text.Json;
namespace VTVLAppBatchTool;

public sealed class AuditLogger
{
    private readonly string _dir;
    private readonly string _json;
    private readonly string _csv;
    private readonly object _gate = new();
    public AuditLogger()
    {
        _dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VTVLAppBatchTool", "logs");
        Directory.CreateDirectory(_dir);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        _json = Path.Combine(_dir, $"app-batch-{stamp}.jsonl");
        _csv = Path.Combine(_dir, $"app-batch-{stamp}.csv");
    }
    public string DirectoryPath => _dir;
    public void Write(WorkResult r)
    {
        var safe = new { r.Unit.UnitCode, r.Unit.UnitName, r.Unit.Username, r.Unit.InputFile, r.Status, r.StartedAt, r.FinishedAt, r.Duration, r.Message, r.Step, r.Attempts, r.DiagnosticsPath };
        var fields = new[] { r.Unit.UnitCode, r.Unit.UnitName, r.Unit.Username, r.Unit.InputFile, r.Status.ToString(), r.StartedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), r.FinishedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), r.Duration, r.Message, r.Step ?? "", r.Attempts.ToString(), r.DiagnosticsPath ?? "" };
        lock (_gate)
        {
            File.AppendAllText(_json, JsonSerializer.Serialize(safe) + Environment.NewLine, Encoding.UTF8);
            if (!File.Exists(_csv)) File.AppendAllText(_csv, "UnitCode,UnitName,Username,InputFile,Status,StartedAt,FinishedAt,Duration,Message,Step,Attempts,DiagnosticsPath" + Environment.NewLine, Encoding.UTF8);
            File.AppendAllText(_csv, string.Join(",", fields.Select(Escape)) + Environment.NewLine, Encoding.UTF8);
        }
    }
    private static string Escape(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}
