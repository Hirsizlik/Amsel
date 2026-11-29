using Amsel.ArenaConnect;
using Amsel.Avalonia.Models;
using Amsel.Data;
using Avalonia.Markup.Xaml.MarkupExtensions;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Amsel.Avalonia.ViewModels;

public partial class CardListViewModel : ViewModelBase
{
    private readonly ArenaLoader loader;
    private readonly MtgArenaAssetsFactory arenaAssetsFactory;

    private IMtgArenaAssets? arenaAssets;
    private TextSearch textSearch = TextSearch.Empty();

    [ObservableProperty]
    public partial DecoratedSetInformation SetWithSymbol { get; set; } = DecoratedSetInformation.Empty;

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    [ObservableProperty]
    public partial string SetSearch { get; set; } = "";

    [ObservableProperty]
    public partial DecoratedSetInformation[]? Sets { get; set; }

    [ObservableProperty]
    public partial DecoratedCardStats[]? Cards { get; set; }

    [ObservableProperty]
    public partial bool SearchError { get; set; } = false;

    public CardListViewModel(ArenaLoader loader, MtgArenaAssetsFactory arenaAssetsFactory)
    {
        this.loader = loader;
        this.arenaAssetsFactory = arenaAssetsFactory;
    }

    public Task LoadAsync()
    {
        arenaAssets = arenaAssetsFactory.Create();
        Sets = FilterSets(null);
        Cards = FilterCards();
        return Task.CompletedTask;
    }

    public void OnSearch()
    {
        if (TextSearch.TryParse(Search, loader.FormatInfo, loader.OwnedPerTitle, out var result))
        {
            SearchError = false;
            textSearch = result;
        }
        else
        {
            SearchError = true;
            textSearch = TextSearch.Empty();
        }
        Cards = FilterCards();
    }

    public void OnSearchClear()
    {
        Search = "";
        OnSearch();
    }

    partial void OnSetWithSymbolChanged(DecoratedSetInformation value)
    {
        Cards = FilterCards();
    }

    partial void OnSetSearchChanged(string value)
    {
        Sets = FilterSets(value);
    }

    private DecoratedCardStats[] FilterCards()
    {
        ArgumentNullException.ThrowIfNull(arenaAssets);
        var cardsEnumerable = loader.Cards.AsEnumerable();
        SetWithSymbol ??= DecoratedSetInformation.Empty;
        if (SetWithSymbol != DecoratedSetInformation.Empty)
        {
            var code = SetWithSymbol.Set.Code;
            cardsEnumerable = cardsEnumerable
                .Where(c => c.Info.ExpansionCode == code || c.Info.DigitalReleaseSet == code);
        }

        cardsEnumerable = cardsEnumerable.Where(textSearch.FilterCard);

        return cardsEnumerable.Select(c => new DecoratedCardStats(
                c,
                loader.SetInformation.First(s => s.Key == c.Info.ExpansionCode).Value,
                loader.SetInformation.FirstOrDefault(s => s.Key == c.Info.DigitalReleaseSet).Value,
                arenaAssets,
                loader.OwnedPerTitle,
                loader.FormatInfo))
            .ToArray();
    }

    private DecoratedSetInformation[] FilterSets(string? search)
    {
        ArgumentNullException.ThrowIfNull(arenaAssets);

        var e = loader.SetInformation
            .Select(s => new DecoratedSetInformation(s.Value, arenaAssets, loader.FormatInfo));

        if (!string.IsNullOrWhiteSpace(search))
        {
            e = e.Where(s => s.Set.Code.Contains(search, StringComparison.OrdinalIgnoreCase)
                || (s.Set.Name?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        else
        {
            e = e.Prepend(DecoratedSetInformation.Empty);
        }

        return e
            .OrderBy(s => s.Set.Code)
            .ToArray();
    }
}
