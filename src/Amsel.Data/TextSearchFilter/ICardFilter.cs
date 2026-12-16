namespace Amsel.Data.TextSearchFilter;

public interface ICardFilter
{
    bool Apply(CardStats c);
    // also must implement Equals

    static ICardFilter Empty { get; } = new EmptyFilter();
}
