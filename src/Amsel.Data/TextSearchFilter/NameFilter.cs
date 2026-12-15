namespace Amsel.Data.TextSearchFilter;

internal class NameFilter(string name) : ICardFilter, ISetFilter
{
    private readonly string name = name.ToLowerInvariant();

    public bool Apply(CardStats s)
    {
        return s.Info.Name.Contains(name, StringComparison.OrdinalIgnoreCase);
    }

    public bool Apply(SetInformation s)
    {
        return s.Name?.Contains(name, StringComparison.OrdinalIgnoreCase) ?? false;
    }

    public override bool Equals(object? other)
    {
        if (other is not NameFilter fOther)
        {
            return false;
        }

        return name.Equals(fOther.name);
    }

    public override int GetHashCode()
    {
        return name.GetHashCode();
    }
}
