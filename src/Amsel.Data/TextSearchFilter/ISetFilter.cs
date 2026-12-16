namespace Amsel.Data.TextSearchFilter;

public interface ISetFilter
{
    bool Apply(SetInformation s);
    // also must implement Equals

    static ISetFilter Empty { get; } = new EmptyFilter();
}
