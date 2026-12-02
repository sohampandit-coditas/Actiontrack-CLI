using ActionTrack.Core.Items;
using ActionTrack.Core.People;
using ActionTrack.Core.Storage;

namespace ActionTrack.Tests.Storage;

/// <summary>Covers REQ-STO-1 and the stable-output rule of REQ-NFR-5.</summary>
public sealed class DataStoreTests
{
    private static ActionItem SampleItem(string id, DateOnly? due = null, DateTimeOffset? doneAt = null) =>
        new(id, "Priya N.", OwnerKind.Resolved, "Priya Nair", "send revised quote to Acme", due, "Friday",
            [new Mention("2026-09-08-quote-portal-weekly.md", new DateOnly(2026, 9, 8), false, due)], false, doneAt);

    [Fact]
    public void A_missing_file_loads_as_no_items()
    {
        using TempFolder folder = new();

        Assert.Empty(new DataStore(folder.File("none.json")).Load());
    }

    [Fact]
    public void Saved_items_load_back_with_every_field()
    {
        using TempFolder folder = new();
        DataStore store = new(folder.File("items.json"));
        DateTimeOffset doneAt = new(2026, 12, 2, 9, 30, 0, TimeSpan.Zero);

        store.Save([SampleItem("AT-aaaaaa", new DateOnly(2026, 9, 11), doneAt)]);
        ActionItem loaded = Assert.Single(store.Load());

        Assert.Equal("AT-aaaaaa", loaded.Id);
        Assert.Equal(OwnerKind.Resolved, loaded.OwnerKind);
        Assert.Equal("Priya Nair", loaded.PersonName);
        Assert.Equal(new DateOnly(2026, 9, 11), loaded.DueDate);
        Assert.Equal("Friday", loaded.DuePhrase);
        Assert.Equal(doneAt, loaded.CliDoneAt);
        Assert.Equal("2026-09-08-quote-portal-weekly.md", Assert.Single(loaded.Mentions).File);
    }

    [Fact]
    public void Dates_and_enums_are_stored_as_readable_text_AC_DATE_6()
    {
        using TempFolder folder = new();
        DataStore store = new(folder.File("items.json"));

        store.Save([SampleItem("AT-aaaaaa", new DateOnly(2026, 9, 11))]);
        string json = File.ReadAllText(store.FilePath);

        Assert.Contains("\"dueDate\": \"2026-09-11\"", json);
        Assert.Contains("\"ownerKind\": \"resolved\"", json);
    }

    [Fact]
    public void Items_are_written_sorted_by_id_whatever_order_they_arrive_in()
    {
        using TempFolder folder = new();
        DataStore store = new(folder.File("items.json"));

        store.Save([SampleItem("AT-ccc"), SampleItem("AT-aaa"), SampleItem("AT-bbb")]);

        Assert.Equal(["AT-aaa", "AT-bbb", "AT-ccc"], store.Load().Select(item => item.Id));
    }

    [Fact]
    public void Saving_creates_the_folder_and_leaves_no_temp_file_behind()
    {
        using TempFolder folder = new();
        DataStore store = new(Path.Combine(folder.Path, "nested", "items.json"));

        store.Save([SampleItem("AT-aaaaaa")]);

        Assert.True(File.Exists(store.FilePath));
        Assert.False(File.Exists(store.FilePath + ".tmp"));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{ \"version\": 99, \"items\": [] }")]
    [InlineData("null")]
    public void A_damaged_file_is_reported_with_its_name_and_not_overwritten(string content)
    {
        using TempFolder folder = new();
        string path = folder.File("items.json");
        File.WriteAllText(path, content);

        DataFileException error = Assert.Throws<DataFileException>(() => new DataStore(path).Load());

        Assert.StartsWith(path, error.Message);
        Assert.Equal(content, File.ReadAllText(path));
    }
}
