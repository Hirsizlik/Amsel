namespace Amsel.Data.TextSearchFilter;

internal enum GroupOperator
{
    Any,
    All,
}

internal class GroupFilter<T>(List<T> filter, GroupOperator op) : ICardFilter, ISetFilter
{
    public List<T> Filter {get; init; } = filter;

    public bool Apply(CardStats s)
    {
        return op switch
        {
            GroupOperator.Any => Filter.Cast<ICardFilter>().Any(f => f.Apply(s)),
            GroupOperator.All => Filter.Cast<ICardFilter>().All(f => f.Apply(s)),
            _ => throw new ArgumentException("Invalid op")
        };
    }

    public bool Apply(SetInformation s)
    {
        return op switch
        {
            GroupOperator.Any => Filter.Cast<ISetFilter>().Any(f => f.Apply(s)),
            GroupOperator.All => Filter.Cast<ISetFilter>().All(f => f.Apply(s)),
            _ => throw new ArgumentException("Invalid op")
        };
    }

    public override bool Equals(object? other)
    {
        if (other is not GroupFilter<T> fOther)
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
