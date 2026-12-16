namespace Amsel.Data.TextSearchFilter.Placeholder;

internal class UnparsedOptionFilter(string token, string optionName, FilterOperator op, string optionValue)
    : IPlaceholderFilter
{
    public string Token { get; } = token;
    public string Name { get; } = optionName;
    public FilterOperator Op { get; } = op;
    public string Value { get; } = optionValue;

    public override bool Equals(object? other)
    {
        if (other is not UnparsedOptionFilter fOther)
        {
            return  false;
        }
        return Token == fOther.Token && Name == fOther.Name && Op == fOther.Op && Value == fOther.Value;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Token, Name, Op, Value);
    }
}
