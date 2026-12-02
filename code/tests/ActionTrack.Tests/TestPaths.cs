namespace ActionTrack.Tests;

/// <summary>Locations of the copied fixture files next to the test assembly.</summary>
internal static class TestPaths
{
    public static string NotesFolder => Path.Combine(AppContext.BaseDirectory, "Fixtures", "notes");

    public static string RosterFile => Path.Combine(AppContext.BaseDirectory, "Fixtures", "people.json");

    public static string Note(string fileName) => Path.Combine(NotesFolder, fileName);
}
