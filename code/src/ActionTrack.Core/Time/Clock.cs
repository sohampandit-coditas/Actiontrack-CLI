namespace ActionTrack.Core.Time;

/// <summary>Today's date. Exists so overdue logic can be tested and demoed with `--today` (D10).</summary>
public interface IClock
{
    DateOnly Today { get; }
}

/// <summary>The computer's current local date.</summary>
public sealed class SystemClock : IClock
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}

/// <summary>A fixed date chosen by the caller.</summary>
public sealed class FixedClock(DateOnly today) : IClock
{
    public DateOnly Today => today;
}
