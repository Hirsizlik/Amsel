namespace Amsel.Data.TextSearchFilter;

internal enum GroupOperator
{
    Any,
    All,
}

internal class GroupFilter(List<ICardFilter> filter, GroupOperator op) : ICardFilter
{
    public List<ICardFilter> Filter {get; init; } = filter;

    public bool Apply(CardStats s)
    {
        return op switch
        {
            GroupOperator.Any => Filter.Any(f => f.Apply(s)),
            GroupOperator.All => Filter.All(f => f.Apply(s)),
            _ => throw new ArgumentException("Invalid op")
        };
    }

    public override bool Equals(object? other)
    {
        if (other is not GroupFilter fOther)
        {
            return false;
        }

        return Filter.SequenceEqual(fOther.Filter);
    }

    public override int GetHashCode()
    {
        return Filter.GetHashCode();
    }
}
