using ActionTrack.Core.People;

namespace ActionTrack.Core.Items;

/// <summary>One checkbox line broken into owner, task and due date. Not yet merged with other mentions of the same item.</summary>
/// <param name="OwnerNotParsed">True when the line had no " to ", so no owner could be read.</param>
/// <param name="ByPhraseNotUnderstood">True when the text ends in a "by ..." phrase that could not be resolved.</param>
public sealed record ParsedMention(
    int LineNumber,
    bool Completed,
    OwnerResolution Owner,
    string Task,
    string? DuePhrase,
    DateOnly? DueDate,
    bool OwnerNotParsed,
    bool ByPhraseNotUnderstood);
