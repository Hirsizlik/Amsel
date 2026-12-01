using System.Collections.Frozen;
using System.Collections.Immutable;
using Amsel.Data;

namespace Amsel.ArenaConnect;

public interface IMtgArenaConnect
{
    Dictionary<uint, CardOwned> GetCardsOwnedFromInventory();
    string GetCardDatabasePath();
    Dictionary<string, SetMetadata> GetSetMetadata();
    string GetClientLocalizationDatabasePath();
    Task<ImmutableArray<FormatData>> GetFormatDataAsync();
    string GetDataDirPath();
    FrozenSet<uint> GetNonCollectibleCards();
}
