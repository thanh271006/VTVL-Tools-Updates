namespace VTVLAppBatchTool;

public sealed record UnitWorkItem(
    string UnitCode,
    string UnitName,
    string Username,
    string Password,
    string InputFile,
    string? PackageCode = null,
    string? Notes = null);

public enum WorkStatus
{
    Pending,
    Success,
    InvalidInput,
    AppNotFound,
    LoginFailed,
    SyncFailed,
    DeleteFailed,
    ImportFailed,
    ValidationFailed,
    SubmitFailed,
    UiNotRecognized,
    NetworkError,
    Failed
}

public sealed record WorkResult(
    UnitWorkItem Unit,
    WorkStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt,
    string Message,
    string? Step = null,
    int Attempts = 0,
    string? DiagnosticsPath = null)
{
    public string Duration => (FinishedAt - StartedAt).ToString(@"mm\:ss");
}
