namespace Amsel.Data.TextSearchFilter;

internal class EmptyFilter : ICardFilter, ISetFilter
{
    public bool Apply(CardStats s)
    {
        return true;
    }

    public bool Apply(SetInformation s)
    {
        return true;
    }

    public override bool Equals(object? other)
    {
        return other is NameFilter;
    }

    public override int GetHashCode()
    {
        return 31;
    }
}
