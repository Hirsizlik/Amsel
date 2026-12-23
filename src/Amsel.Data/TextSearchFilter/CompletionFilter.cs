namespace Amsel.Data.TextSearchFilter;

internal enum CompletionUnit
{
    Absolute,
    Percentage,
    Total,
}

internal enum Count
{
    x1,
    x4,
}

internal class CompletionFilter(int amount, FilterOperator op, Rarity? rarity, CompletionUnit unit, Count count) : ISetFilter
{
    private readonly int amount = amount;
    private readonly FilterOperator op = op;
    private readonly Rarity? rarity = rarity;
    private readonly CompletionUnit unit = unit;
    private readonly Count count = count;

    private int GetValue(SetInformation s)
    {
        if (count != Count.x1 && count != Count.x4)
        {
            throw new ArgumentException("Unknown Count");
        }
        bool unique = count == Count.x1;
        if (rarity == null)
        {
            return unit switch
            {
                CompletionUnit.Absolute => unique 
                    ? s.Statistic.TotalOwnedUnique
                    : s.Statistic.TotalOwned,
                CompletionUnit.Percentage => unique
                    ? (int)s.Statistic.PercentOwnedUnique
                    : (int)s.Statistic.PercentOwned,
                CompletionUnit.Total => s.Statistic.CardCount * (unique ? 1 : 4),
                _ => throw new ArgumentException("Unknown CompletionUnit")
            };
        }
        else
        {
            var v = rarity.Value;
            return unit switch
            {
                CompletionUnit.Absolute => unique 
                    ? s.Statistic.GetAmountUnique(v) 
                    : s.Statistic.GetAmountTotal(v),
                CompletionUnit.Percentage => unique 
                    ? (int)s.Statistic.GetPercentUnique(v)
                    : (int)s.Statistic.GetPercentTotal(v),
                CompletionUnit.Total => s.Statistic.GetCardCount(v) * (unique ? 1 : 4),
                _ => throw new ArgumentException("Unknown CompletionUnit")
            };
        }
    }

    public bool Apply(SetInformation s)
    {
        return op.Apply(GetValue(s), amount);
    }

    public override bool Equals(object? o)
    {
        if (o is not CompletionFilter other)
        {
            return false;
        }

        return amount == other.amount && op == other.op && rarity == other.rarity && unit == other.unit && count == other.count;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(amount, op, rarity, unit);
    }
}
