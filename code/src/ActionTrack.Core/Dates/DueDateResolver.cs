using System.Globalization;
using System.Text.RegularExpressions;

namespace ActionTrack.Core.Dates;

/// <summary>Turns a due-date phrase such as "Friday" or "end of next week" into a real date (REQ-DATE).</summary>
public static partial class DueDateResolver
{
    private const int DaysPerWeek = 7;
    private const int MidMonthDay = 15;
    private static readonly int FridayOffsetFromMonday = (int)DayOfWeek.Friday - 1;

    private static readonly Dictionary<string, int> MonthNumbers = BuildMonthNumbers();
    private static readonly Dictionary<string, DayOfWeek> Weekdays = BuildWeekdays();

    /// <summary>The date the phrase means for a meeting held on <paramref name="meetingDate"/>, or null when the phrase is not recognised or is not a real date.</summary>
    public static DateOnly? Resolve(string phrase, DateOnly meetingDate)
    {
        string text = Normalise(phrase);
        if (text.Length == 0)
        {
            return null;
        }

        return ResolveIsoDate(text)
            ?? ResolveDayAndMonth(text, meetingDate)
            ?? ResolveMidMonth(text, meetingDate)
            ?? ResolveRelativeWords(text, meetingDate)
            ?? ResolveNextWeekday(text, meetingDate)
            ?? ResolveWeekday(text, meetingDate);
    }

    private static string Normalise(string phrase)
    {
        string trimmed = phrase.Trim().TrimEnd('.', ',', ';', '!').Trim().ToLowerInvariant();
        return WhitespaceRun().Replace(trimmed, " ");
    }

    private static DateOnly? ResolveIsoDate(string text) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
            ? date
            : null;

    private static DateOnly? ResolveDayAndMonth(string text, DateOnly meetingDate)
    {
        Match dayFirst = DayThenMonth().Match(text);
        if (dayFirst.Success)
        {
            return BuildDate(dayFirst, dayGroup: "day", monthGroup: "month", meetingDate);
        }

        Match monthFirst = MonthThenDay().Match(text);
        return monthFirst.Success ? BuildDate(monthFirst, dayGroup: "day", monthGroup: "month", meetingDate) : null;
    }

    private static DateOnly? BuildDate(Match match, string dayGroup, string monthGroup, DateOnly meetingDate)
    {
        if (!MonthNumbers.TryGetValue(match.Groups[monthGroup].Value, out int month))
        {
            return null;
        }

        int year = match.Groups["year"].Success ? int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture) : meetingDate.Year;
        int day = int.Parse(match.Groups[dayGroup].Value, CultureInfo.InvariantCulture);

        return IsRealDate(year, month, day) ? new DateOnly(year, month, day) : null;
    }

    private static bool IsRealDate(int year, int month, int day) =>
        month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month);

    private static DateOnly? ResolveMidMonth(string text, DateOnly meetingDate)
    {
        Match match = MidMonth().Match(text);
        return match.Success && MonthNumbers.TryGetValue(match.Groups["month"].Value, out int month)
            ? new DateOnly(meetingDate.Year, month, MidMonthDay)
            : null;
    }

    private static DateOnly? ResolveRelativeWords(string text, DateOnly meetingDate) => text switch
    {
        "end of next week" => MondayOfWeek(meetingDate).AddDays(DaysPerWeek + FridayOffsetFromMonday),
        "end of month" => new DateOnly(meetingDate.Year, meetingDate.Month, DateTime.DaysInMonth(meetingDate.Year, meetingDate.Month)),
        "eod tomorrow" => meetingDate.AddDays(1),
        "eod" or "end of day" => meetingDate,
        "tomorrow" => meetingDate.AddDays(1),
        _ => null,
    };

    private static DateOnly? ResolveNextWeekday(string text, DateOnly meetingDate)
    {
        Match match = NextWeekday().Match(text);
        if (!match.Success || !Weekdays.TryGetValue(match.Groups["weekday"].Value, out DayOfWeek weekday))
        {
            return null;
        }

        return MondayOfWeek(meetingDate).AddDays(DaysPerWeek + DaysAfterMonday(weekday));
    }

    private static DateOnly? ResolveWeekday(string text, DateOnly meetingDate)
    {
        if (!Weekdays.TryGetValue(text, out DayOfWeek weekday))
        {
            return null;
        }

        int daysUntil = (DaysAfterMonday(weekday) - DaysAfterMonday(meetingDate.DayOfWeek) + DaysPerWeek) % DaysPerWeek;
        return meetingDate.AddDays(daysUntil);
    }

    private static DateOnly MondayOfWeek(DateOnly date) => date.AddDays(-DaysAfterMonday(date.DayOfWeek));

    private static int DaysAfterMonday(DayOfWeek day) => ((int)day + DaysPerWeek - 1) % DaysPerWeek;

    private static Dictionary<string, int> BuildMonthNumbers()
    {
        string[] fullNames = CultureInfo.InvariantCulture.DateTimeFormat.MonthNames;
        Dictionary<string, int> numbers = new();
        for (int month = 1; month <= 12; month++)
        {
            string fullName = fullNames[month - 1].ToLowerInvariant();
            numbers[fullName] = month;
            numbers[fullName[..3]] = month;
        }

        numbers["sept"] = 9;
        return numbers;
    }

    private static Dictionary<string, DayOfWeek> BuildWeekdays()
    {
        Dictionary<string, DayOfWeek> days = new();
        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            string fullName = day.ToString().ToLowerInvariant();
            days[fullName] = day;
            days[fullName[..3]] = day;
        }

        days["tues"] = DayOfWeek.Tuesday;
        days["thur"] = DayOfWeek.Thursday;
        days["thurs"] = DayOfWeek.Thursday;
        return days;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRun();

    [GeneratedRegex(@"^(?:[a-z]+,?\s+)?(?<day>\d{1,2})(?:st|nd|rd|th)?\s+(?<month>[a-z]+)(?:\s+(?<year>\d{4}))?$")]
    private static partial Regex DayThenMonth();

    [GeneratedRegex(@"^(?:[a-z]+,?\s+)?(?<month>[a-z]+)\s+(?<day>\d{1,2})(?:st|nd|rd|th)?(?:,?\s+(?<year>\d{4}))?$")]
    private static partial Regex MonthThenDay();

    [GeneratedRegex(@"^mid[-\s]?(?<month>[a-z]+)$")]
    private static partial Regex MidMonth();

    [GeneratedRegex(@"^next\s+(?<weekday>[a-z]+)$")]
    private static partial Regex NextWeekday();
}
