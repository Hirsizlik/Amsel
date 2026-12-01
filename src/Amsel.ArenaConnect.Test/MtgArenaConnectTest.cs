namespace Amsel.ArenaConnect.Test;

public class MtgArenaConnectTest
{
    private IMtgArenaConnect mac;

    [OneTimeSetUp]
    public void Init()
    {
        mac = new MtgArenaConnect();
    }

    [Test]
    public void TestGetCardsOwnedFromInventory()
    {
        var c = mac.GetCardsOwnedFromInventory();
        Assert.That(c, Is.Not.Empty);
    }

    [Test]
    public void TestGetClientLocalizationDatabasePath()
    {
        var s = mac.GetClientLocalizationDatabasePath();
        Assert.That(s, Is.Not.Empty);
    }

    [Test]
    public void TestGetCardDatabasePath()
    {
        var s = mac.GetCardDatabasePath();
        Assert.That(s, Is.Not.Empty);
    }

    [Test]
    public void TestGetSetMetadata()
    {
        var s = mac.GetSetMetadata();
        Assert.That(s, Is.Not.Empty);
    }

    [Test]
    public async Task TestGetFormatDataAsync()
    {
        var s = await mac.GetFormatDataAsync();
        Assert.That(s, Is.Not.Empty);
    }

    [Test]
    public void TestGetDataDirPath()
    {
        var s = mac.GetDataDirPath();
        Assert.That(s, Is.Not.Empty);
    }

    [Test]
    public void TestGetNonCollectibleCards()
    {
        var nc = mac.GetNonCollectibleCards();
        Assert.That(nc, Is.Not.Empty);
    }
}
