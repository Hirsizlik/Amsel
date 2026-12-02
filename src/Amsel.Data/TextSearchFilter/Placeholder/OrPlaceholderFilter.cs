namespace Amsel.Data.TextSearchFilter.Placeholder;

internal class OrPlaceholderFilter() : IPlaceholderFilter
{
    public override bool Equals(object? other)
    {
        return other is OrPlaceholderFilter;
    }

    public override int GetHashCode()
    {
        return 4;
    }
}
