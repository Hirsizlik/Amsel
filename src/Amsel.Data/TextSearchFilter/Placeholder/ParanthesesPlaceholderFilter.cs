namespace Amsel.Data.TextSearchFilter.Placeholder;

internal enum ParanthesesKind
{
    Start,
    End,
}

internal class ParanthesesPlaceholderFilter(ParanthesesKind kind, int level = 0) : IPlaceholderFilter
{
    public ParanthesesKind Kind { get; init; } = kind;
    public int Level { get; init; } = level;

    public override bool Equals(object? other)
    {
        if (other is not ParanthesesPlaceholderFilter fOther)
        {
            return false;
        }

        return Kind == fOther.Kind && Level == fOther.Level;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, Level);
    }
}
