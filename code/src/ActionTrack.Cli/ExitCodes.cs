namespace ActionTrack.Cli;

/// <summary>Process exit codes (REQ-NFR-2).</summary>
public static class ExitCodes
{
    public const int Success = 0;
    public const int RuntimeFailure = 1;
    public const int UsageError = 2;
}

/// <summary>A bad option value or environment setting. Reported as a usage error.</summary>
public sealed class UsageException(string message) : Exception(message);
