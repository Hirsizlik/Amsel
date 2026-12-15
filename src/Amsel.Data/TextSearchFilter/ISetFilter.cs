namespace Amsel.Data.TextSearchFilter;

internal interface ISetFilter
{
    bool Apply(SetInformation s);
    // also must implement Equals
}
