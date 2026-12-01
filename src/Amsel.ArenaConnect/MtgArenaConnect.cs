using Amsel.Data;
using System.Diagnostics;
using System.Runtime.InteropServices;
using HackF5.UnitySpy;
using HackF5.UnitySpy.Detail;
using HackF5.UnitySpy.Offsets;
using HackF5.UnitySpy.ProcessFacade;
using System.Collections.Immutable;
using System.Collections.Frozen;

namespace Amsel.ArenaConnect;

public class MtgArenaConnect : IMtgArenaConnect
{
    private static readonly FrozenSet<string> formatKeys = FrozenSet.Create(["Standard", "Historic", "HistoricBrawl",
        "Brawl", "HistoricBrawlRanked", "Explorer", "Alchemy", "Timeless", "HistoricPauper", "HistoricArtisan"]);

    private readonly Process mtgaProcess;
    private readonly IAssemblyImage assemblyImageCore;
    private readonly IAssemblyImage assemblyImageSharedClientCore;
    private readonly string? mtgaPrefix; // always null on Windows, only needed for Wine/Proton

    public MtgArenaConnect()
    {
        mtgaProcess = GetProcess();
        var data = CreateAssemblyImages(mtgaProcess);
        assemblyImageCore = data.Core;
        assemblyImageSharedClientCore = data.SharedClientCore;
        if (data.ExePath != null)
        {
            mtgaPrefix = data.ExePath[..data.ExePath.IndexOf("MTGA/")];
        }
    }

    private static NotSupportedException PlatformNotSupported()
    {
        return new NotSupportedException("Platform not supported");
    }

    private static Process GetProcess()
    {
        Process[] processes = Process.GetProcesses();
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return processes.First(p => p.ProcessName == "MTGA");
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            foreach (Process process in processes.Where(p => p.ProcessName == "MTGA.exe"))
            {
                string maps = File.ReadAllText($"/proc/{process.Id}/maps");
                if (!string.IsNullOrWhiteSpace(maps))
                {
                    return process;
                }
            }
            throw new Exception("Process not found");
        }
        throw PlatformNotSupported();
    }

    private record AssemblyImageData(IAssemblyImage Core, IAssemblyImage SharedClientCore, string? ExePath);

    private static AssemblyImageData CreateAssemblyImages(Process mtgaProcess)
    {
        ProcessFacade processFacade;
        MonoLibraryOffsets monoLibraryOffsets;
        string? gameExecutableFilePath = null;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            string memPseudoFilePath = $"/proc/{mtgaProcess.Id}/mem";
            ProcessFacadeLinuxDirect processFacadeLinux = new(mtgaProcess.Id, memPseudoFilePath);
            gameExecutableFilePath = processFacadeLinux.GetModulePath(mtgaProcess.ProcessName);
            processFacade = processFacadeLinux;
            monoLibraryOffsets = MonoLibraryOffsets.GetOffsets(gameExecutableFilePath);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            ProcessFacadeWindows processFacadeWindows = new(mtgaProcess);
            monoLibraryOffsets = MonoLibraryOffsets.GetOffsets(processFacadeWindows.GetMainModuleFileName());
            processFacade = processFacadeWindows;
        }
        else
        {
            throw PlatformNotSupported();
        }

        var f = new UnityProcessFacade(processFacade, monoLibraryOffsets);

        return new AssemblyImageData(
            AssemblyImageFactory.Create(f, "Core"),
            AssemblyImageFactory.Create(f, "SharedClientCore"),
            gameExecutableFilePath);
    }

    public Dictionary<uint, CardOwned> GetCardsOwnedFromInventory()
    {
        Dictionary<uint, CardOwned> cards = [];
        object[] cardEntries = assemblyImageCore["WrapperController"]
            ["<Instance>k__BackingField"]
            ["<InventoryManager>k__BackingField"]
            ["InventoryServiceWrapper"]
            ["<Cards>k__BackingField"]
            ["_entries"];
        foreach (ManagedStructInstance cardInstance in cardEntries.Cast<ManagedStructInstance>())
        {
            int owned = cardInstance.GetValue<int>("value");
            if (owned > 0)
            {
                uint groupId = cardInstance.GetValue<uint>("key");
                cards.Add(groupId, new CardOwned(groupId, owned));
            }
        }
        return cards;
    }

    public string GetCardDatabasePath()
    {
        string connectionString = assemblyImageCore["WrapperController"]
            ["<Instance>k__BackingField"]
            ["<CardDatabase>k__BackingField"]
            ["<CardDataProvider>k__BackingField"]
            ["_baseCardDataProvider"]
            ["_dbConnection"]
            ["_connectionString"];

        return ExtractDbPath(connectionString);
    }

    public string GetClientLocalizationDatabasePath()
    {
        string connectionString = assemblyImageCore["WrapperController"]
            ["<Instance>k__BackingField"]
            ["<SceneLoader>k__BackingField"]
            ["_locManager"]
            ["_nestedProviders"]
            ["_items"]
            [0]
            ["_connectionString"];

        return ExtractDbPath(connectionString);
    }

    private string MapWinePathToRealPath(string winePath)
    {
        if (mtgaPrefix == null)
        {
            throw new Exception("Executable has no file path");
        }
        string wineRelPath = winePath[winePath.IndexOf("MTGA/")..].Replace('\\', '/');
        return mtgaPrefix + wineRelPath;
    }

    private string ExtractDbPath(string connectionString)
    {
        string dbPath = connectionString["Data Source=".Length..].Split(';')[0];
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return dbPath;
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return MapWinePathToRealPath(dbPath);
        }
        else
        {
            throw PlatformNotSupported();
        }
    }

    public Dictionary<string, SetMetadata> GetSetMetadata()
    {
        object[] collationsByMapping = assemblyImageCore["WrapperController"]
            ["<Instance>k__BackingField"]
            ["<SceneLoader>k__BackingField"]
            ["_setMetadataProvider"]
            ["_collationsByMapping"]
            ["_entries"];
        Dictionary<string, SetMetadata> result = [];
        foreach (ManagedStructInstance m in collationsByMapping.Cast<ManagedStructInstance>())
        {
            int collationId = m.GetValue<int>("key");
            if (collationId == 0)
                continue;
            ManagedClassInstance v = m.GetValue<ManagedClassInstance>("value");
            ManagedClassInstance set = v["Set"];
            string code = set["SetCode"];

            DateTime releaseDate = DateTime.FromBinary((long)set["ReleaseDate"]["_dateData"]);
            SetMetadata sm = new(collationId, code, releaseDate, true, null, null);
            result[code] = sm;
            foreach (ManagedClassInstance? related in set["RelatedSets"]["_items"])
            {
                if (related == null)
                    continue;
                string subCode = related["SetCode"];
                string subName = related["SetName"];
                result[subCode] = new SetMetadata(0, subCode, releaseDate, false, subName, code);
            }
        }
        return result;
    }

    private static IList<T> GatherValuesFromSlots<T>(dynamic o)
    {
        List<T> result = [];
        if (o is null || o["_slots"] is null)
            return result;
        foreach (ManagedStructInstance i in o["_slots"])
        {
            if (typeof(T) == typeof(uint) && i["value"] == 0)
                continue;
            result.Add((T)i["value"]);
        }
        return result;
    }

    private static FormatData GetFormatData(string name, ManagedClassInstance rawFormat)
    {
        List<string> legalSets = GatherValuesFromSlots<string>(rawFormat["_legalSets"]);
        List<uint> legalTitles = GatherValuesFromSlots<uint>(rawFormat["_legalTitleIds"]);
        List<uint> bannedTitles = GatherValuesFromSlots<uint>(rawFormat["_bannedTitleIds"]);
        List<uint> bannedAsCommander = GatherValuesFromSlots<uint>(rawFormat["_bannedAsCommanders"]);
        List<KeyValuePair<uint, Quota>> restrictedTitles = [];

        if (rawFormat["_restrictedTitleIds"] is not null && rawFormat["_restrictedTitleIds"]["_entries"] is not null)
        {
            foreach (ManagedStructInstance restrictedTitle in rawFormat["_restrictedTitleIds"]["_entries"])
            {
                uint titleId = (uint)restrictedTitle["key"];
                uint max = (uint)restrictedTitle["value"]["Max"];
                restrictedTitles.Add(new(titleId, new Quota(max)));
            }
        }

        return new FormatData
        (
            NameKey: name,
            LegalSets: legalSets.ToFrozenSet(),
            BannedTitleIds: bannedTitles.ToFrozenSet(),
            RestrictedTitleIds: restrictedTitles.ToFrozenDictionary(),
            BannedAsCommanderTitles: bannedAsCommander.ToFrozenSet(),
            LegalTitleIds: legalTitles.ToFrozenSet()
        );
    }

    public async Task<ImmutableArray<FormatData>> GetFormatDataAsync()
    {
        object[] rawFormats = assemblyImageCore["WrapperController"]
            ["<Instance>k__BackingField"]
            ["FormatManager"]
            ["_formats"]
            ["_items"];
        List<Task<FormatData>> resultTasks = [];
        foreach (ManagedClassInstance rawFormat in rawFormats.Cast<ManagedClassInstance>())
        {
            if (rawFormat == null)
                continue;

            string name = rawFormat["_formatName"];
            if (!formatKeys.Contains(name))
                continue;

            resultTasks.Add(Task.Run(() => GetFormatData(name, rawFormat)));
        }

        return [..await Task.WhenAll(resultTasks)];
    }

    public string GetDataDirPath()
    {
        string dataPath = assemblyImageCore["Wotc.Mtga.ClientPathUtilities"]
            ["_storageContext"]
            ["<LocalPersistedStoragePath>k__BackingField"];
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return dataPath;
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return MapWinePathToRealPath(dataPath);
        }
        else
        {
            throw PlatformNotSupported();
        }
    }

    public FrozenSet<uint> GetNonCollectibleCards()
    {
        object[] items = assemblyImageSharedClientCore["GreClient.CardData.CardUtilities"]
            ["NonCollectibleCardList"]
            ["_items"];

        List<uint> result = [];
        foreach (object rawItem in items)
        {
            result.Add((uint)rawItem);
        }
        return result.ToFrozenSet();
    }
}
