using System.Collections.Frozen;
using System.Collections.Immutable;
using Amsel.Data.TextSearchFilter;

namespace Amsel.Data.Test;

public class TextSearchTest
{

    private static readonly FrozenDictionary<uint, int> o = FrozenDictionary.Create<uint, int>([]);

    private static CardStats CardWithName(string name)
    {
        return new CardStats(new CardInfo(0, name, "", "", 0, null, Rarity.Unknown, true, 0, []), 0, true);
    }

    private static SetInformation SetWithName(string name, string code = "")
    {
        return new SetInformation(new SetStatistic(), null, code, name);
    }

    private static CardStats WithRarity(Rarity rarity, int quantity = 0)
    {
        return new CardStats(new CardInfo(0, "", "TEST", "", 0, null, rarity, true, 0, []), quantity, true);
    }

    private static CardStats WithQuantity(int quantity)
    {
        return new CardStats(new CardInfo(0, "", "", "", 0, null, Rarity.Unknown, true, 0, []), quantity, true);
    }

    [Test]
    public void TestCardNameSingleWord()
    {
        Assert.That(TextSearch.TryParseCardSearch("Test", [], o, out ICardFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(CardWithName("my little test")), Is.True);
            Assert.That(ts.Apply(CardWithName("MY BIG TEST")), Is.True);
            Assert.That(ts.Apply(CardWithName("nope no te_st")), Is.False);
        }
    }

    [Test]
    public void TestSetNameSingleWord()
    {
        Assert.That(TextSearch.TryParseSetSearch("Test", [], out ISetFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(SetWithName("my little test")), Is.True);
            Assert.That(ts.Apply(SetWithName("MY BIG TEST")), Is.True);
            Assert.That(ts.Apply(SetWithName("nope no te_st")), Is.False);
        }
    }

    [Test]
    public void TestCardNameWithColon()
    {
        Assert.That(TextSearch.TryParseCardSearch("Protection:", [], o, out ICardFilter ts1), Is.True);
        Assert.That(TextSearch.TryParseCardSearch(":", [], o, out ICardFilter ts2), Is.True);
        var c = CardWithName("Circle of Protection: Black");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts1.Apply(c), Is.True);
            Assert.That(ts2.Apply(c), Is.True);
        }
    }

    [Test]
    public void TestCardNameInQuotes()
    {
        Assert.That(TextSearch.TryParseCardSearch("\"My Test\"", [], o, out ICardFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(CardWithName("my test")), Is.True);
            Assert.That(ts.Apply(CardWithName("my other test")), Is.False);
            Assert.That(ts.Apply(CardWithName("my testing")), Is.True);
        }
    }

    [Test]
    public void TestNameBrokenQuotes()
    {
        Assert.That(TextSearch.TryParseCardSearch("\"My Test", [], o, out ICardFilter ts), Is.False);
        Assert.That(TextSearch.TryParseSetSearch("\"My Test", [], out ISetFilter ts2), Is.False);
    }

    [Test]
    public void TestCardNameMultipeWords()
    {
        Assert.That(TextSearch.TryParseCardSearch("My Test", [], o, out ICardFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(CardWithName("my test")), Is.True);
            Assert.That(ts.Apply(CardWithName("testing myriads")), Is.True);
            Assert.That(ts.Apply(CardWithName("your test")), Is.False);
        }
    }

    [Test]
    public void TestSetNameMultipeWords()
    {
        Assert.That(TextSearch.TryParseSetSearch("My Test", [], out ISetFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(SetWithName("my test")), Is.True);
            Assert.That(ts.Apply(SetWithName("testing myriads")), Is.True);
            Assert.That(ts.Apply(SetWithName("your test")), Is.False);
        }
    }

    private static void AssertRarity(string search, IEnumerable<Rarity> hitList)
    {
        Assert.That(TextSearch.TryParseCardSearch(search, [], o, out ICardFilter ts), Is.True);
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
        Assert.That(TextSearch.TryParseCardSearch(search, [], o, out ICardFilter ts), Is.True);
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
        Assert.That(TextSearch.TryParseCardSearch("qo>0", [], dict, out ICardFilter t1), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("qo<=4", [], dict, out ICardFilter t2), Is.True);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(t1.Apply(new CardStats(
                new CardInfo(0, "", "", "", 0, null, Rarity.Unknown, true, 100, []), 0, false)), Is.True);
            Assert.That(t2.Apply(new CardStats(
                new CardInfo(0, "", "", "", 0, null, Rarity.Unknown, true, 100, []), 0, false)), Is.False);
        }
    }

    [Test]
    public void TestCardComboFilter()
    {
        Assert.That(TextSearch.TryParseCardSearch("my r>U q>2 test", [], o, out ICardFilter ts), Is.True);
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
    public void TestSetComboFilter()
    {
        Assert.That(TextSearch.TryParseSetSearch("Rivals s=rix Ixalan", [], out ISetFilter ts), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ts.Apply(
                SetWithName("Ixalan", "XLN")),
                Is.False);
            Assert.That(ts.Apply(
                SetWithName("Rivals of Ixalan", "RIX")),
                Is.True);
            Assert.That(ts.Apply(
                SetWithName("Rivals of Ikoria", "RIX")),
                Is.False);
        }
    }

    [Test]
    public void TestCardEquals()
    {
        Assume.That(TextSearch.TryParseCardSearch("my r>U q>2 test", [], o, out ICardFilter tsOrig), Is.True);
        Assume.That(TextSearch.TryParseCardSearch("q>2 r>U test my", [], o, out ICardFilter tsOtherOrder), Is.True);
        Assume.That(TextSearch.TryParseCardSearch("MY R>U Q>2 TEST", [], o, out ICardFilter tsBlockCase), Is.True);
        Assume.That(TextSearch.TryParseCardSearch("q>=2 r>=U myr test", [], o, out ICardFilter tsNotEqual1), Is.True);
        Assume.That(TextSearch.TryParseCardSearch("my test", [], o, out ICardFilter tsNotEqual2), Is.True);
        Assume.That(TextSearch.TryParseCardSearch("my r>U q>2 test too", [], o, out ICardFilter tsNotEqual3), Is.True);
        Assume.That(TextSearch.TryParseCardSearch("", [], o, out ICardFilter tsEmpty), Is.True);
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
    public void TestSetEquals()
    {
        Assume.That(TextSearch.TryParseCardSearch("my s=rix test", [], o, out ICardFilter tsOrig), Is.True);
        Assume.That(TextSearch.TryParseCardSearch("s=rix test my", [], o, out ICardFilter tsOtherOrder), Is.True);
        Assert.That(tsOrig, Is.EqualTo(tsOtherOrder));
    }

    [Test]
    public void TestInvalid()
    {
        Assert.That(TextSearch.TryParseCardSearch("x=1", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("xxx:1", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("q:U", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("qq:3", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("r<7", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("f=Standard", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("is<banned", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("is:invalid", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("or q=3", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("r=r or", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("r=r or or q=3", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("()", [], o, out ICardFilter _), Is.False);
        Assert.That(TextSearch.TryParseCardSearch("(())", [], o, out ICardFilter _), Is.False);

        Assert.That(TextSearch.TryParseSetSearch("f=Standard", [], out ISetFilter _), Is.False);
    }

    [Test]
    public void TestCardFormat()
    {
        ImmutableArray<FormatInformation> format = [new FormatInformation(new FormatData("Ignored by filter", [], [2],
            FrozenDictionary.Create([KeyValuePair.Create<uint, Quota>(5, new Quota(1))]), [4], [1, 5]), "Format")];
        Assert.That(TextSearch.TryParseCardSearch("f=Format", format, o, out ICardFilter tsInFormat), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("f!=Format", format, o, out ICardFilter tsNotInFormat), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("legal=Format", format, o, out ICardFilter tsLegal), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("legal!=Format", format, o, out ICardFilter tsNotLegal), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("banned=Format", format, o, out ICardFilter tsBanned), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("banned!=Format", format, o, out ICardFilter tsNotBanned), Is.True);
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
    public void TestSetFormat()
    {
        var ixalanFormat = new FormatInformation(new FormatData("IxalanBlock",
            ["XLN", "RIX", "LCI"],
            [],
            FrozenDictionary.Create<uint, Quota>([]), [], []),
            "Ixalan Constructed");
        ImmutableArray<FormatInformation> format = [ixalanFormat];

        Assert.That(TextSearch.TryParseSetSearch("f=\"Ixalan Constructed\"", format, out ISetFilter tsInFormat), Is.True);
        Assert.That(TextSearch.TryParseSetSearch("f!=\"Ixalan Constructed\"", format, out ISetFilter tsNotInFormat), Is.True);

        using (Assert.EnterMultipleScope())
        {
            // legal
            Assert.That(tsInFormat.Apply(
                SetWithName("Ixalan", "XLN")),
                Is.True);
            Assert.That(tsNotInFormat.Apply(
                SetWithName("Ixalan", "XLN")),
                Is.False);

            Assert.That(tsInFormat.Apply(
                SetWithName("Dominaria", "DAR")),
                Is.False);
            Assert.That(tsNotInFormat.Apply(
                SetWithName("Dominaria", "DAR")),
                Is.True);
        }
    }

    [Test]
    public void TestMultiWordFormat()
    {
        ImmutableArray<FormatInformation> format = [new FormatInformation(new FormatData("Ignored", [], [2],
            FrozenDictionary.Create([KeyValuePair.Create<uint, Quota>(5, new Quota(1))]), [4], [1, 5]), "Standard Brawl")];
        Assert.That(TextSearch.TryParseCardSearch("f=\"Standard Brawl\"", format, o, out ICardFilter _), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("f=\"Standard\"", format, o, out ICardFilter _), Is.False);
        // f=Standard plus "Brawl" in name
        Assert.That(TextSearch.TryParseCardSearch("f=Standard Brawl", format, o, out ICardFilter _), Is.False);
    }

    [Test]
    public void TestGroupAll()
    {
        Assert.That(TextSearch.TryParseCardSearch("(My Test)", [], o, out ICardFilter ts), Is.True);
        Assert.That(ts.Apply(CardWithName("My Testing")), Is.True);
        Assert.That(ts.Apply(CardWithName("Test My")), Is.True);
        Assert.That(ts.Apply(CardWithName("My")), Is.False);

        Assert.That(TextSearch.TryParseSetSearch("(My Test)", [], out ISetFilter sf), Is.True);
        Assert.That(sf.Apply(SetWithName("My Testing")), Is.True);
        Assert.That(sf.Apply(SetWithName("Test My")), Is.True);
        Assert.That(sf.Apply(SetWithName("My")), Is.False);
    }

    [Test]
    public void TestGroupAnyName()
    {
        Assert.That(TextSearch.TryParseCardSearch("My or Test", [], o, out ICardFilter ts), Is.True);
        Assert.That(ts.Apply(CardWithName("My Testing")), Is.True);
        Assert.That(ts.Apply(CardWithName("Test My")), Is.True);
        Assert.That(ts.Apply(CardWithName("My")), Is.True);

        Assert.That(TextSearch.TryParseSetSearch("My or Test", [], out ISetFilter sf), Is.True);
        Assert.That(sf.Apply(SetWithName("My Testing")), Is.True);
        Assert.That(sf.Apply(SetWithName("Test My")), Is.True);
        Assert.That(sf.Apply(SetWithName("My")), Is.True);
    }

    [Test]
    public void TestGroupAny()
    {
        Assert.That(TextSearch.TryParseCardSearch("My or r>r", [], o, out ICardFilter tsOr), Is.True);
        Assert.That(tsOr.Apply(CardWithName("My Testing")), Is.True);
        Assert.That(tsOr.Apply(WithRarity(Rarity.MythicRare)), Is.True);

        Assert.That(tsOr.Apply(WithRarity(Rarity.Common)), Is.False);

        // same without or
        Assert.That(TextSearch.TryParseCardSearch("My r>r", [], o, out ICardFilter tsAnd), Is.True);
        Assert.That(tsAnd.Apply(CardWithName("My Testing")), Is.False);
        Assert.That(tsAnd.Apply(WithRarity(Rarity.MythicRare)), Is.False);
    }

    [Test]
    public void TestGroupMixed()
    {
        Assert.That(TextSearch.TryParseCardSearch("(My (r=r or q=3) Test)", [], o, out ICardFilter ts), Is.True);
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
    public void TestCardIsBannedFilter()
    {
        ImmutableArray<FormatInformation> format = [new FormatInformation(new FormatData("name", [], [2],
            FrozenDictionary.Create([KeyValuePair.Create<uint, Quota>(5, new Quota(1))]), [4], [1, 5]), "name")];

        Assert.That(TextSearch.TryParseCardSearch("is=banned", format, o, out ICardFilter tsBanned), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("is!=banned", format, o, out ICardFilter tsNotBanned), Is.True);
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
    public void TestCardIsCollectible()
    {
        Assert.That(TextSearch.TryParseCardSearch("is=collectible", [], o, out ICardFilter tsCollectible), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("Is!=Collectible", [], o, out ICardFilter tsNotCollectible), Is.True);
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
    public void TestCardSet()
    {
        Assert.That(TextSearch.TryParseCardSearch("s=WOE", [], o, out ICardFilter tsAny), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("e=WOE", [], o, out ICardFilter tsExpansion), Is.True);
        Assert.That(TextSearch.TryParseCardSearch("drs=CUBE", [], o, out ICardFilter tsDigitalReleaseSet), Is.True);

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

    [Test]
    public void TestSetSetCode()
    {
        Assert.That(TextSearch.TryParseSetSearch("s=WOE", [], out ISetFilter tsAny), Is.True);
        Assert.That(TextSearch.TryParseSetSearch("e=WOE", [], out ISetFilter tsExpansion), Is.True);
        Assert.That(tsAny, Is.EqualTo(tsExpansion));
        Assert.That(TextSearch.TryParseSetSearch("drs=CUBE", [], out ISetFilter _), Is.False);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(tsAny.Apply(
                SetWithName("Wilds of Eldraine", "WOE")),
                Is.True);
            Assert.That(tsAny.Apply(
                SetWithName("Alchemy: Eldraine", "Y24-WOE")),
                Is.True);
            Assert.That(tsAny.Apply(
                SetWithName("Alchemy 2024", "Y24")),
                Is.False);
        }
    }

    [Test]
    public void TestSetCompletion()
    {
        Assert.That(TextSearch.TryParseSetSearch("CA1=3", [], out ISetFilter tsAbsoluteUnique), Is.True);
        Assert.That(TextSearch.TryParseSetSearch("CA1R=1", [], out ISetFilter tsAbsoluteUniqueRare), Is.True);
        Assert.That(TextSearch.TryParseSetSearch("CP4>26", [], out ISetFilter tsPercentageSet), Is.True);
        Assert.That(TextSearch.TryParseSetSearch("CP1>70", [], out ISetFilter tsPercentageUnique), Is.True);
        Assert.That(TextSearch.TryParseSetSearch("CT4=16", [], out ISetFilter tsTotalSet), Is.True);
        Assert.That(TextSearch.TryParseSetSearch("CT4R=8", [], out ISetFilter tsTotalSetRare), Is.True);

        using (Assert.EnterMultipleScope())
        {
            var cards1 = ImmutableArray.Create([
                WithRarity(Rarity.Common, 1),
                WithRarity(Rarity.Uncommon, 2),
                WithRarity(Rarity.Rare, 3),
                WithRarity(Rarity.Rare, 0)]);
            var statistic1 = SetStatistic.CreateStatistics(cards1).First().Value;
            var set1 = new SetInformation(statistic1, null, "", "");
            Assert.That(tsAbsoluteUnique.Apply(set1),
                Is.True);
            Assert.That(tsAbsoluteUniqueRare.Apply(set1),
                Is.True);
            Assert.That(tsPercentageSet.Apply(set1),
                Is.True);
            Assert.That(tsPercentageUnique.Apply(set1),
                Is.True);
            Assert.That(tsTotalSet.Apply(set1),
                Is.True);
            Assert.That(tsTotalSetRare.Apply(set1),
                Is.True);

            var cards2 = ImmutableArray.Create([WithRarity(Rarity.Unknown, 1), WithRarity(Rarity.MythicRare, 0)]);
            var statistic2 = SetStatistic.CreateStatistics(cards2).First().Value;
            var set2 = new SetInformation(statistic2, null, "", "");
            Assert.That(tsAbsoluteUnique.Apply(set2),
                Is.False);
            Assert.That(tsAbsoluteUniqueRare.Apply(set2),
                Is.False);
            Assert.That(tsPercentageSet.Apply(set2),
                Is.False);
            Assert.That(tsPercentageUnique.Apply(set2),
                Is.False);
            Assert.That(tsTotalSet.Apply(set2),
                Is.False);
            Assert.That(tsTotalSetRare.Apply(set2),
                Is.False);
        }
    }
}
