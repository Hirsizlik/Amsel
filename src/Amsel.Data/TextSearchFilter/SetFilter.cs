namespace Amsel.Data.TextSearchFilter;

internal enum SetKind
{
    Any,
    Expansion,
    DigitalReleaseSet
} 

internal class SetFilter(string code, FilterOperator op, SetKind kind) : ICardFilter, ISetFilter
{
    private readonly string code = code.ToUpperInvariant();
    private readonly FilterOperator op = op;
    private readonly SetKind kind = kind;

    public bool Apply(CardStats c)
    {
        return op.Apply(kind switch
        {
            SetKind.Any => c.Info.ExpansionCode.Contains(code, StringComparison.OrdinalIgnoreCase)
                || c.Info.DigitalReleaseSet.Contains(code, StringComparison.OrdinalIgnoreCase),
            SetKind.Expansion => c.Info.ExpansionCode.Contains(code, StringComparison.OrdinalIgnoreCase),
            SetKind.DigitalReleaseSet => c.Info.DigitalReleaseSet.Contains(code, StringComparison.OrdinalIgnoreCase),
            _ => throw new ArgumentException("Invalid SetKind")
        });
    }

    public bool Apply(SetInformation s)
    {
        if (kind != SetKind.Any)
        {
            throw new ArgumentException("SetKind.Any must be used for SetInformations");
        }
        return s.Code.Contains(code, StringComparison.OrdinalIgnoreCase);
    }

    public override bool Equals(object? obj)
    {
        if (obj is not SetFilter other)
        {
            return false;
        }

        return code == other.code && op == other.op && kind == other.kind;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(code, op, kind);
    }
}
