namespace ActionTrack.Tests;

/// <summary>
/// Tests that change ACTIONTRACK_TODAY, or run a command without --today, share this collection.
/// It runs on its own so nothing else sees a half-set environment variable.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EnvironmentCollection
{
    public const string Name = "environment";
}
