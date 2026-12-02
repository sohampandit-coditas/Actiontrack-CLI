using ActionTrack.Core.Items;
using ActionTrack.Core.People;

namespace ActionTrack.Tests.Items;

/// <summary>Covers REQ-DUP-1 (key), REQ-STO-2 (id), AC-DUP-1a, AC-STO-2a.</summary>
public sealed class ItemKeyAndIdTests
{
    private static readonly PersonResolver Resolver = new(Roster.LoadOrEmpty(TestPaths.RosterFile));

    [Fact]
    public void Wording_differences_in_articles_case_and_punctuation_do_not_change_the_key()
    {
        OwnerResolution owner = Resolver.Resolve("Priya N.");

        string first = ItemKey.From(owner, "send the revised quote to Acme");
        string second = ItemKey.From(owner, "Send revised quote to Acme.");

        Assert.Equal(first, second);
    }

    [Fact]
    public void Different_tasks_give_different_keys()
    {
        OwnerResolution owner = Resolver.Resolve("Karan");

        Assert.NotEqual(ItemKey.From(owner, "freeze invoice edits"), ItemKey.From(owner, "export invoices"));
    }

    [Fact]
    public void A_resolved_Priya_and_an_ambiguous_Priya_are_different_items_AC_DUP_1a()
    {
        string resolved = ItemKey.From(Resolver.Resolve("Priya N."), "send revised quote to Acme");
        string ambiguous = ItemKey.From(Resolver.Resolve("Priya"), "send revised quote to Acme");

        Assert.NotEqual(resolved, ambiguous);
    }

    [Fact]
    public void Full_name_and_name_with_initial_resolve_to_the_same_key()
    {
        string withInitial = ItemKey.From(Resolver.Resolve("Priya N."), "write the plan");
        string withFullName = ItemKey.From(Resolver.Resolve("Priya Nair"), "write the plan");

        Assert.Equal(withInitial, withFullName);
    }

    [Fact]
    public void Ids_look_like_AT_dash_six_hex_characters_and_repeat_AC_STO_2a()
    {
        string[] keys = ["a|one", "a|two", "b|three"];

        Dictionary<string, string> first = ItemId.AssignUnique(keys);
        Dictionary<string, string> second = ItemId.AssignUnique(keys.Reverse().ToArray());

        Assert.Equal(first, second);
        Assert.All(first.Values, id => Assert.Matches("^AT-[0-9a-f]{6}$", id));
        Assert.Equal(3, first.Values.Distinct().Count());
    }

    [Fact]
    public void Keys_whose_short_ids_collide_get_longer_ids_while_the_others_keep_six()
    {
        // Fake hash: "clash-*" keys share their first 6 characters but differ at the 7th and 8th.
        static string FakeHash(string key) => key.StartsWith("clash", StringComparison.Ordinal)
            ? "abcdef" + (key.EndsWith('1') ? "01" : "02") + "ffffffff"
            : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key))).ToLowerInvariant();

        Dictionary<string, string> ids = ItemId.AssignUnique(["clash-1", "clash-2", "plain"], FakeHash);

        Assert.Equal("AT-abcdef01", ids["clash-1"]);
        Assert.Equal("AT-abcdef02", ids["clash-2"]);
        Assert.Equal(9, ids["plain"].Length);
    }

    [Fact]
    public void Two_keys_that_collide_in_the_full_hash_are_reported_not_merged()
    {
        Assert.Throws<InvalidOperationException>(() => ItemId.AssignUnique(["x", "y"], _ => "aaaaaaaaaaaa"));
    }
}
