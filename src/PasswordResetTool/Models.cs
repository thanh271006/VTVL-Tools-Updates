namespace PasswordResetTool;

public sealed record AccountRecord(
    string UnitCode,
    string UnitName,
    string Username,
    string TemporaryPassword,
    string? Notes = null);

public enum ResetStatus
{
    Pending,
    Success,
    AlreadyChanged,
    InvalidInput,
    WrongTemporaryPassword,
    PasswordChangeFailed,
    AccountLocked,
    CaptchaRequired,
    NetworkError,
    AppNotFound,
    UiNotRecognized,
    Failed
}

public sealed record ResetResult(
    AccountRecord Account,
    ResetStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt,
    string Message,
    int Attempts = 0,
    string? FailureStep = null,
    string? ExceptionType = null,
    string? DiagnosticsPath = null)
{
    public string Duration => (FinishedAt - StartedAt).ToString(@"mm\:ss");
}

public sealed record WorkflowOptions(
    string NewPassword,
    string ApplicationTitleFragment,
    TimeSpan UiTimeout,
    int MaxAttempts,
    bool VerifyWithNewPassword);
