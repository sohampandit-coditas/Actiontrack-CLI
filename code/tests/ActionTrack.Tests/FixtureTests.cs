namespace ActionTrack.Tests;

public sealed class FixtureTests
{
    [Fact]
    public void Sample_notes_folder_holds_all_36_files()
    {
        string notesFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "notes");

        Assert.Equal(36, Directory.GetFiles(notesFolder).Length);
    }
}
