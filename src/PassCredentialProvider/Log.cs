namespace PassCredentialProvider;

/// <summary>
/// File-only logging. In plugin mode stdout/stdin carry the NuGet protocol,
/// so nothing may be written there. Secrets are never logged.
/// </summary>
internal static class Log
{
    static readonly string? path = Environment.GetEnvironmentVariable("NUGET_PASS_LOG_PATH");
    static readonly object gate = new();

    public static void Info(string message) => Write("INFO", message);
    public static void Error(string message) => Write("ERROR", message);

    static void Write(string level, string message)
    {
        if (string.IsNullOrEmpty(path))
            return;

        try
        {
            lock (gate)
                File.AppendAllText(path, $"{DateTimeOffset.Now:O} [{level}] {message}{Environment.NewLine}");
        }
        catch
        {
            // Logging must never break authentication.
        }
    }
}
