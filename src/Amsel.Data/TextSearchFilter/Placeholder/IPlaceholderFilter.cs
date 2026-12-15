namespace Amsel.Data.TextSearchFilter.Placeholder;

internal interface IPlaceholderFilter : ICardFilter, ISetFilter
{
    bool ICardFilter.Apply(CardStats s)
    {
        throw new ArgumentException("PlaceholderFilter can't be used to filter cards");
    }

    bool ISetFilter.Apply(SetInformation s)
    {
        throw new ArgumentException("PlaceholderFilter can't be used to filter sets");
    }
}
