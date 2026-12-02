namespace ActionTrack.Core.People;

/// <summary>How an owner string related to the roster (REQ-PPL-2).</summary>
public enum OwnerKind
{
    /// <summary>Matched exactly one roster person.</summary>
    Resolved,

    /// <summary>Matched two or more roster people, so nobody can be chosen.</summary>
    Ambiguous,

    /// <summary>Matched nobody in the roster; kept as written.</summary>
    Unknown,

    /// <summary>The line named no one.</summary>
    None,
}

/// <summary>The outcome of resolving an owner. <see cref="Person"/> is set only when <see cref="Kind"/> is Resolved.</summary>
public sealed record OwnerResolution(OwnerKind Kind, string OwnerText, Person? Person)
{
    public static OwnerResolution NoOwner { get; } = new(OwnerKind.None, string.Empty, null);
}
