namespace ActionTrack.Core.Followup;

/// <summary>The mail connection cannot be set up, e.g. credentials are missing. The message says what to do.</summary>
public sealed class DraftClientUnavailableException(string message) : Exception(message);
