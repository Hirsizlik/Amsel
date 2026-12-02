namespace Amsel.Data.TextSearchFilter.Placeholder;

internal interface IPlaceholderFilter : ICardFilter
{
    bool ICardFilter.Apply(CardStats s)
    {
        throw new ArgumentException("PlaceholderFilter can't be used to filter cards");
    }
}
