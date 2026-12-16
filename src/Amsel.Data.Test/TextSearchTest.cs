using System.Collections.Frozen;
using System.Collections.Immutable;
using Amsel.Data.TextSearchFilter;

namespace Amsel.Data.Test;

public class TextSearchTest
{

    private static readonly FrozenDictionary<uint, int> o = FrozenDictionary.Create<uint, int>([]);

    private static CardStats WithName(string name)
    {
        return new CardStats(new CardInfo(0, name, "", "", 0, null, Rarity.Unknown, true, 0, []), 0, true);
    }

    private static CardStats WithRarity(Rarity rarity)
    {
        return new CardStats(new CardInfo(0, "", "", "", 0, null, rarity, true, 0, []), 0, true);
    }

    private static CardStats WithQuantity(int quantity)
    {
        return new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.Unknown, true, 0, []), quantity, true);
    }

    [Test]
    public void TestNameSingleWord()
    {
        Assert.That(TextSearch.TryParse("Test", [], o, out ICardFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(WithName("my little test")), Is.True);
            Assert.That(ts.Apply(WithName("MY BIG TEST")), Is.True);
            Assert.That(ts.Apply(WithName("nope no te_st")), Is.False);
        }
    }

    [Test]
    public void TestNameWithColon()
    {
        Assert.That(TextSearch.TryParse("Protection:", [], o, out ICardFilter ts1), Is.True);
        Assert.That(TextSearch.TryParse(":", [], o, out ICardFilter ts2), Is.True);
        var c = WithName("Circle of Protection: Black");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts1.Apply(c), Is.True);
            Assert.That(ts2.Apply(c), Is.True);
        }
    }

    [Test]
    public void TestNameInQuotes()
    {
        Assert.That(TextSearch.TryParse("\"My Test\"", [], o, out ICardFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(WithName("my test")), Is.True);
            Assert.That(ts.Apply(WithName("my other test")), Is.False);
            Assert.That(ts.Apply(WithName("my testing")), Is.True);
        }
    }

    [Test]
    public void TestNameBrokenQuotes()
    {
        Assert.That(TextSearch.TryParse("\"My Test", [], o, out ICardFilter ts), Is.False);
    }

    [Test]
    public void TestNameMultipeWords()
    {
        Assert.That(TextSearch.TryParse("My Test", [], o, out ICardFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(WithName("my test")), Is.True);
            Assert.That(ts.Apply(WithName("testing myriads")), Is.True);
            Assert.That(ts.Apply(WithName("your test")), Is.False);
        }
    }

    private static void AssertRarity(string search, IEnumerable<Rarity> hitList)
    {
        Assert.That(TextSearch.TryParse(search, [], o, out ICardFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            foreach (Rarity r in hitList)
            {
                Assert.That(ts.Apply(WithRarity(r)), Is.True, r.ToString());
            }
            foreach (Rarity r in Enum.GetValues<Rarity>().Except(hitList))
            {
                Assert.That(ts.Apply(WithRarity(r)), Is.False, r.ToString());
            }
        }
    }

    [Test]
    public void TestRarityEqual()
    {
        AssertRarity("r=L", [Rarity.Land]);
        AssertRarity("r=C", [Rarity.Common]);
        AssertRarity("r=U", [Rarity.Uncommon]);
        AssertRarity("r=R", [Rarity.Rare]);
        AssertRarity("r=M", [Rarity.MythicRare]);

        AssertRarity("r:L", [Rarity.Land]);
        AssertRarity("r:C", [Rarity.Common]);
        AssertRarity("r:U", [Rarity.Uncommon]);
        AssertRarity("r:R", [Rarity.Rare]);
        AssertRarity("r:M", [Rarity.MythicRare]);
    }

    [Test]
    public void TestRarityGreater()
    {
        AssertRarity("r>U", [Rarity.Rare, Rarity.MythicRare]);
    }

    [Test]
    public void TestRarityGreaterEqual()
    {
        AssertRarity("r>=R", [Rarity.Rare, Rarity.MythicRare]);
    }

    [Test]
    public void TestRarityLesser()
    {
        AssertRarity("r<U", [Rarity.Unknown, Rarity.Land, Rarity.Common]);
        AssertRarity("r<r", [Rarity.Unknown, Rarity.Land, Rarity.Common, Rarity.Uncommon]);
    }

    [Test]
    public void TestRarityLesserEqual()
    {
        AssertRarity("r<=C", [Rarity.Unknown, Rarity.Land, Rarity.Common]);
    }

    [Test]
    public void TestRarityNotEqual()
    {
        AssertRarity("r!=U", [Rarity.Unknown, Rarity.Land, Rarity.Common, Rarity.Rare, Rarity.MythicRare]);
    }

    private static void AssertQuantiy(string search, bool zero, bool two, bool four)
    {
        Assert.That(TextSearch.TryParse(search, [], o, out ICardFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(WithQuantity(0)), zero ? Is.True : Is.False);
            Assert.That(ts.Apply(WithQuantity(2)), two ? Is.True : Is.False);
            Assert.That(ts.Apply(WithQuantity(4)), four ? Is.True : Is.False);
        }
    }

    [Test]
    public void TestQuantityEqual()
    {
        AssertQuantiy("q=2", false, true, false);
        AssertQuantiy("q:2", false, true, false);
    }

    [Test]
    public void TestQuantityNotEqual()
    {
        AssertQuantiy("q!=2", true, false, true);
    }

    [Test]
    public void TestQuantityGreater()
    {
        AssertQuantiy("q>2", false, false, true);
    }

    [Test]
    public void TestQuantityGreaterEqual()
    {
        AssertQuantiy("q>=2", false, true, true);
    }

    [Test]
    public void TestQuantityLesser()
    {
        AssertQuantiy("q<2", true, false, false);
    }

    [Test]
    public void TestQuantityLesserEqual()
    {
        AssertQuantiy("q<=2", true, true, false);
    }

    [Test]
    public void TestQuantityOverall()
    {
        FrozenDictionary<uint, int> dict = FrozenDictionary.Create(KeyValuePair.Create<uint, int>(100, 8));
        Assert.That(TextSearch.TryParse("qo>0", [], dict, out ICardFilter t1), Is.True);
        Assert.That(TextSearch.TryParse("qo<=4", [], dict, out ICardFilter t2), Is.True);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(t1.Apply(new CardStats(
                new CardInfo(0, "", "", "", 0, null, Rarity.Unknown, true, 100, []), 0, false)), Is.True);
            Assert.That(t2.Apply(new CardStats(
                new CardInfo(0, "", "", "", 0, null, Rarity.Unknown, true, 100, []), 0, false)), Is.False);
        }
    }

    [Test]
    public void TestComboFilter()
    {
        Assert.That(TextSearch.TryParse("my r>U q>2 test", [], o, out ICardFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(
                new CardStats(new CardInfo(0, "testing mythic rare myr", "", "", 0, null,
                Rarity.MythicRare, true, 1, []), 3, true)),
                Is.True);
            Assert.That(ts.Apply(
                new CardStats(new CardInfo(0, "testing common myr", "", "", 0, null,
                Rarity.Common, true, 2, []), 3, true)),
                Is.False);
            Assert.That(ts.Apply(
                new CardStats(new CardInfo(0, "testing not enough myr", "", "", 0, null,
                Rarity.Common, true, 3, []), 2, true)),
                Is.False);
            Assert.That(ts.Apply(
                new CardStats(new CardInfo(0, "test frog", "", "", 0, null,
                Rarity.Rare, true, 4, []), 4, true)),
                Is.False);
        }
    }

    [Test]
    public void TestEquals()
    {
        Assume.That(TextSearch.TryParse("my r>U q>2 test", [], o, out ICardFilter tsOrig), Is.True);
        Assume.That(TextSearch.TryParse("q>2 r>U test my", [], o, out ICardFilter tsOtherOrder), Is.True);
        Assume.That(TextSearch.TryParse("MY R>U Q>2 TEST", [], o, out ICardFilter tsBlockCase), Is.True);
        Assume.That(TextSearch.TryParse("q>=2 r>=U myr test", [], o, out ICardFilter tsNotEqual1), Is.True);
        Assume.That(TextSearch.TryParse("my test", [], o, out ICardFilter tsNotEqual2), Is.True);
        Assume.That(TextSearch.TryParse("my r>U q>2 test too", [], o, out ICardFilter tsNotEqual3), Is.True);
        Assume.That(TextSearch.TryParse("", [], o, out ICardFilter tsEmpty), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(tsOrig, Is.EqualTo(tsOtherOrder));
            Assert.That(tsOrig, Is.EqualTo(tsBlockCase));
            Assert.That(tsOrig, Is.Not.EqualTo(tsNotEqual1));
            Assert.That(tsOrig, Is.Not.EqualTo(tsNotEqual2));
            Assert.That(tsOrig, Is.Not.EqualTo(tsNotEqual3));
            Assert.That(tsOrig, Is.Not.EqualTo(tsEmpty));
        }
    }

    [Test]
    public void TestInvalid()
    {
        Assert.That(TextSearch.TryParse("x=1", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("xxx:1", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("q:U", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("qq:3", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("r<7", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("f=Standard", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("is<banned", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("is:invalid", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("or q=3", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("r=r or", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("r=r or or q=3", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("()", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParse("(())", [], o, out ICardFilter _), Is.False);
    }

    [Test]
    public void TestFormat()
    {
        ImmutableArray<FormatInformation> format = [new FormatInformation(new FormatData("Ignored by filter", [], [2],
            FrozenDictionary.Create([KeyValuePair.Create<uint, Quota>(5, new Quota(1))]), [4], [1, 5]), "Format")];
        Assert.That(TextSearch.TryParse("f=Format", format, o, out ICardFilter tsInFormat), Is.True);
        Assert.That(TextSearch.TryParse("f!=Format", format, o, out ICardFilter tsNotInFormat), Is.True);
        Assert.That(TextSearch.TryParse("legal=Format", format, o, out ICardFilter tsLegal), Is.True);
        Assert.That(TextSearch.TryParse("legal!=Format", format, o, out ICardFilter tsNotLegal), Is.True);
        Assert.That(TextSearch.TryParse("banned=Format", format, o, out ICardFilter tsBanned), Is.True);
        Assert.That(TextSearch.TryParse("banned!=Format", format, o, out ICardFilter tsNotBanned), Is.True);
        using (Assert.EnterMultipleScope())
        {
            // legal
            Assert.That(tsInFormat.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.True);
            Assert.That(tsNotInFormat.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.False);

            Assert.That(tsLegal.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.True);
            Assert.That(tsNotLegal.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.False);

            Assert.That(tsBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.False);
            Assert.That(tsNotBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.True);

            // banned
            Assert.That(tsInFormat.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 2, []), 3, true)),
                Is.True);
            Assert.That(tsNotInFormat.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 2, []), 3, true)),
                Is.False);

            Assert.That(tsLegal.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 2, []), 3, true)),
                Is.False);
            Assert.That(tsNotLegal.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 2, []), 3, true)),
                Is.True);

            Assert.That(tsBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 2, []), 3, true)),
                Is.True);
            Assert.That(tsNotBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 2, []), 3, true)),
                Is.False);

            // not in format
            Assert.That(tsInFormat.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 3, []), 3, true)),
                Is.False);
            Assert.That(tsNotInFormat.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 3, []), 3, true)),
                Is.True);

            Assert.That(tsLegal.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 3, []), 3, true)),
                Is.False);
            Assert.That(tsNotLegal.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 3, []), 3, true)),
                Is.True);

            Assert.That(tsBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 3, []), 3, true)),
                Is.False);
            Assert.That(tsNotBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 3, []), 3, true)),
                Is.True);
        }
    }

    [Test]
    public void TestMultiWordFormat()
    {
        ImmutableArray<FormatInformation> format = [new FormatInformation(new FormatData("Ignored", [], [2],
            FrozenDictionary.Create([KeyValuePair.Create<uint, Quota>(5, new Quota(1))]), [4], [1, 5]), "Standard Brawl")];
        Assert.That(TextSearch.TryParse("f=\"Standard Brawl\"", format, o, out ICardFilter _), Is.True);
        Assert.That(TextSearch.TryParse("f=\"Standard\"", format, o, out ICardFilter _), Is.False);
        // f=Standard plus "Brawl" in name
        Assert.That(TextSearch.TryParse("f=Standard Brawl", format, o, out ICardFilter _), Is.False);
    }

    [Test]
    public void TestGroupAll()
    {
        Assert.That(TextSearch.TryParse("(My Test)", [], o, out ICardFilter ts), Is.True);
        Assert.That(ts.Apply(WithName("My Testing")), Is.True);
        Assert.That(ts.Apply(WithName("Test My")), Is.True);
        Assert.That(ts.Apply(WithName("My")), Is.False);
    }

    [Test]
    public void TestGroupAnyName()
    {
        Assert.That(TextSearch.TryParse("My or Test", [], o, out ICardFilter ts), Is.True);
        Assert.That(ts.Apply(WithName("My Testing")), Is.True);
        Assert.That(ts.Apply(WithName("Test My")), Is.True);
        Assert.That(ts.Apply(WithName("My")), Is.True);
    }

    [Test]
    public void TestGroupAny()
    {
        Assert.That(TextSearch.TryParse("My or r>r", [], o, out ICardFilter tsOr), Is.True);
        Assert.That(tsOr.Apply(WithName("My Testing")), Is.True);
        Assert.That(tsOr.Apply(WithRarity(Rarity.MythicRare)), Is.True);

        Assert.That(tsOr.Apply(WithRarity(Rarity.Common)), Is.False);

        // same without or
        Assert.That(TextSearch.TryParse("My r>r", [], o, out ICardFilter tsAnd), Is.True);
        Assert.That(tsAnd.Apply(WithName("My Testing")), Is.False);
        Assert.That(tsAnd.Apply(WithRarity(Rarity.MythicRare)), Is.False);
    }

    [Test]
    public void TestGroupMixed()
    {
        Assert.That(TextSearch.TryParse("(My (r=r or q=3) Test)", [], o, out ICardFilter ts), Is.True);
        // name must contain "my" and "test", and either be rare or own three copies
        Assert.That(ts.Apply(
            new CardStats(new CardInfo(0, "Test My", "", "", 0, null, Rarity.Rare, true, 3, []), 0, true)),
            Is.True);
        Assert.That(ts.Apply(
            new CardStats(new CardInfo(0, "Test My", "", "", 0, null, Rarity.MythicRare, true, 3, []), 3, true)),
            Is.True);
        Assert.That(ts.Apply(
            new CardStats(new CardInfo(0, "My", "", "", 0, null, Rarity.Rare, true, 3, []), 3, true)),
            Is.False);
        Assert.That(ts.Apply(
            new CardStats(new CardInfo(0, "My Test", "", "", 0, null, Rarity.MythicRare, true, 3, []), 0, true)),
            Is.False);
    }

    [Test]
    public void TestIsBannedFilter()
    {
        ImmutableArray<FormatInformation> format = [new FormatInformation(new FormatData("name", [], [2],
            FrozenDictionary.Create([KeyValuePair.Create<uint, Quota>(5, new Quota(1))]), [4], [1, 5]), "name")];

        Assert.That(TextSearch.TryParse("is=banned", format, o, out ICardFilter tsBanned), Is.True);
        Assert.That(TextSearch.TryParse("is!=banned", format, o, out ICardFilter tsNotBanned), Is.True);
        using (Assert.EnterMultipleScope())
        {
            // legal
            Assert.That(tsNotBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.True);
            Assert.That(tsBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.False);

            // banned
            Assert.That(tsNotBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 2, []), 3, true)),
                Is.False);
            Assert.That(tsBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 2, []), 3, true)),
                Is.True);

            // not in legal list (not banned)
            Assert.That(tsNotBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 3, []), 3, true)),
                Is.True);
            Assert.That(tsBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 3, []), 3, true)),
                Is.False);

            // banned as Commander (same as banned)
            Assert.That(tsNotBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 4, []), 3, true)),
                Is.False);
            Assert.That(tsBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 4, []), 3, true)),
                Is.True);

            // restricted (same as banned)
            Assert.That(tsNotBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 5, []), 3, true)),
                Is.False);
            Assert.That(tsBanned.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 5, []), 3, true)),
               Is.True);
        }
    }

    [Test]
    public void TestIsCollectible()
    {
        Assert.That(TextSearch.TryParse("is=collectible", [], o, out ICardFilter tsCollectible), Is.True);
        Assert.That(TextSearch.TryParse("Is!=Collectible", [], o, out ICardFilter tsNotCollectible), Is.True);
        using (Assert.EnterMultipleScope())
        {
            // collectible
            Assert.That(tsCollectible.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.True);
            Assert.That(tsNotCollectible.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.False);

            // not collectible
            Assert.That(tsCollectible.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, false)),
                Is.False);
            Assert.That(tsNotCollectible.Apply(
                new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.MythicRare, true, 1, []), 3, false)),
                Is.True);
        }
    }

    [Test]
    public void TestSet()
    {
        Assert.That(TextSearch.TryParse("s=WOE", [], o, out ICardFilter tsAny), Is.True);
        Assert.That(TextSearch.TryParse("e=WOE", [], o, out ICardFilter tsExpansion), Is.True);
        Assert.That(TextSearch.TryParse("drs=CUBE", [], o, out ICardFilter tsDigitalReleaseSet), Is.True);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(tsAny.Apply(
                new CardStats(new CardInfo(0, "", "WOE", "CUBE-52.60", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.True);
            Assert.That(tsExpansion.Apply(
                new CardStats(new CardInfo(0, "", "WOE", "CUBE-52.60", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.True);
            Assert.That(tsDigitalReleaseSet.Apply(
                new CardStats(new CardInfo(0, "", "WOE", "CUBE-52.60", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.True);

            Assert.That(tsAny.Apply(
                new CardStats(new CardInfo(0, "", "ELD", "CUBE-52.60", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.False);
            Assert.That(tsExpansion.Apply(
                new CardStats(new CardInfo(0, "", "ELD", "CUBE-52.60", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.False);
            Assert.That(tsDigitalReleaseSet.Apply(
                new CardStats(new CardInfo(0, "", "WOE", "AHA1", 0, null, Rarity.MythicRare, true, 1, []), 3, true)),
                Is.False);
        }
    }
}
