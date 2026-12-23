using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Amsel.Data.TextSearchFilter;
using Amsel.Data.TextSearchFilter.Placeholder;

namespace Amsel.Data;

public static partial class TextSearch
{
    [GeneratedRegex("^(\\w+)(<=|<|>=|>|=|:|!=)(.+)$")]
    private static partial Regex GenericOptionPattern { get; }
    [GeneratedRegex("^R(<|<=|>|>=|=|:|!=)[LCURM]$", RegexOptions.IgnoreCase)]
    private static partial Regex RarityPattern { get; }
    [GeneratedRegex("^Q(<|<=|>|>=|=|:|!=)\\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex QuantityPattern { get; }
    [GeneratedRegex("^QO(<|<=|>|>=|=|:|!=)\\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex QuantityOverallPattern { get; }
    [GeneratedRegex("^(F|BANNED|LEGAL)(=|:|!=).+$", RegexOptions.IgnoreCase)]
    private static partial Regex CardFormatPattern { get; }
    [GeneratedRegex("^(F|LEGAL)(=|:|!=).+$", RegexOptions.IgnoreCase)]
    private static partial Regex SetFormatPattern { get; }
    [GeneratedRegex("^IS(=|:|!=)(COLLECTIBLE|BANNED)$", RegexOptions.IgnoreCase)]
    private static partial Regex IsPattern { get; }
    [GeneratedRegex("^(S|E|DRS)(=|:|!=).+$", RegexOptions.IgnoreCase)]
    private static partial Regex CardSetPattern { get; }
    [GeneratedRegex("^(S|E)(=|:|!=).+$", RegexOptions.IgnoreCase)]
    private static partial Regex SetSetPattern { get; }
    [GeneratedRegex("^C((?:A|P|T)(1|4)(?:[CURM])?)(<=|<|>=|>|=|:|!=)\\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex CompletionPattern { get; }

    public static bool TryParseCardSearch(
        string raw,
        ImmutableArray<FormatInformation> formatInformation,
        FrozenDictionary<uint, int> ownedByTitle,
        out ICardFilter resultFilter)
    {
        if (TryCommonParseWithPlaceholder<ICardFilter>(raw, out var phFilter))
        {
            if (!TryParseCardOptions(phFilter, formatInformation, ownedByTitle, out var afterParsing))
            {
                resultFilter = ICardFilter.Empty;
                return false;
            }
            return TryParseFinish(afterParsing, out resultFilter);
        }
        else
        {
            resultFilter = ICardFilter.Empty;
            return false;
        }
    }

    public static bool TryParseSetSearch(
        string raw,
        ImmutableArray<FormatInformation> formatInformation,
        out ISetFilter resultFilter)
    {
        if (TryCommonParseWithPlaceholder<ISetFilter>(raw, out var phFilter))
        {
            if(!TryParseSetOptions(phFilter, formatInformation, out var afterParsing))
            {
                resultFilter = ISetFilter.Empty;
                return false;
            }
            return TryParseFinish(afterParsing, out resultFilter);
        }
        else
        {
            resultFilter = ISetFilter.Empty;
            return false;
        }
    }

    private static bool TryCommonParseWithPlaceholder<T>(string raw, out List<T> result) where T: class
    {
        result = [];
        if (string.IsNullOrWhiteSpace(raw))
        {
            // empty search string is fine...
            return true;
        }
        List<string> tokens = TextSearchTokenizer.Tokenize(raw);
        if (tokens.Count == 0)
        {
            // ...but having no tokens after parsing is not
            return false;
        }

        int currentParanthesesLevel = 0;
        foreach (string token in tokens) {
            if (token == "(")
            {
                result.Add(Cast<T>(new ParanthesesPlaceholderFilter(ParanthesesKind.Start, currentParanthesesLevel)));
                currentParanthesesLevel++;
            }
            else if (token == ")")
            {
                currentParanthesesLevel--;
                result.Add(Cast<T>(new ParanthesesPlaceholderFilter(ParanthesesKind.End, currentParanthesesLevel)));
            }
            else if (token.Equals("OR", StringComparison.OrdinalIgnoreCase))
            {
                result.Add(Cast<T>(new OrPlaceholderFilter()));
            }
            else if (GenericOptionPattern.Match(token) is { Success: true } match)
            {
                var op = FilterOperatorExtension.FromString(match.Groups[2].Value);
                result.Add(Cast<T>(new UnparsedOptionFilter(token, match.Groups[1].Value, op, match.Groups[3].Value)));
            }
            else
            {
                result.Add(Cast<T>(new NameFilter(token.Trim('"'))));
            }
        }
        return true;
    }

    private static bool TryParseFinish<T>(List<T> filter, out T resultFilter) where T: class
    {
        if (!ReplacePlaceholderFilter(filter))
        {
            resultFilter = Cast<T>(new EmptyFilter());
            return false;
        }

        if (filter.Any(f => f is IPlaceholderFilter))
        {
            resultFilter = Cast<T>(new EmptyFilter());
            Console.Error.WriteLine($"Search \"{string.Join(' ', filter)}\" contains PlaceholderFilter");
            return false;
        }

        resultFilter = filter.Count == 1 
            ? filter[0] 
            : Cast<T>(new GroupFilter<T>(filter, GroupOperator.All));
        return true;
    }

    private static T Cast<T>(object c) where T : class => (T) c;

    private static bool TryLoadFormatFromName(
        this ImmutableArray<FormatInformation> formats,
        string name,
        [NotNullWhen(true)] out FormatInformation? result)
    {
        result = formats.FirstOrDefault(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return result != null;
    }

    private static bool TryParseCardOptions(
        List<ICardFilter> placeholderedFilter,
        ImmutableArray<FormatInformation> formatInformation,
        FrozenDictionary<uint, int> ownedByTitle,
        out List<ICardFilter> filter)
    {
        filter = [];
        foreach (ICardFilter cf in placeholderedFilter)
        {
            if (cf is not UnparsedOptionFilter uf)
            {
                filter.Add(cf);
                continue;
            }
            
            if (RarityPattern.IsMatch(uf.Token))
            {
                char rarityChar = uf.Value[0];
                filter.Add(new RarityFilter(
                    RarityExtension.FromChar(rarityChar),
                    uf.Op
                ));
            }
            else if (QuantityPattern.IsMatch(uf.Token))
            {
                int quantity = int.Parse(uf.Value);
                filter.Add(new QuantityFilter(
                    quantity,
                    uf.Op
                ));
            }
            else if (QuantityOverallPattern.IsMatch(uf.Token))
            {
                int quantity = int.Parse(uf.Value);
                filter.Add(new QuantityOverallFilter(
                    quantity,
                    uf.Op,
                    ownedByTitle
                ));
            }
            else if (CardFormatPattern.IsMatch(uf.Token))
            {
                FormatFilterType type = Enum.TryParse<FormatFilterType>(uf.Name, true, out var result)
                    ? result
                    : FormatFilterType.Any;
                string formatName = uf.Value.Trim('"');
                if (!formatInformation.TryLoadFormatFromName(formatName, out var format))
                {
                    filter = [];
                    return false;
                }
                filter.Add(new FormatFilter(format, uf.Op, type));
            }
            else if (IsPattern.IsMatch(uf.Token))
            {
                var type = Enum.Parse<IsFilterType>(uf.Value, true);
                filter.Add(new IsFilter(type, uf.Op, formatInformation));
            }
            else if (CardSetPattern.IsMatch(uf.Token))
            {
                SetKind kind = uf.Name.ToUpperInvariant() switch
                {
                    "S" => SetKind.Any,
                    "E" => SetKind.Expansion,
                    "DRS" => SetKind.DigitalReleaseSet,
                    _ => throw new ArgumentException("Invalid SetKind")
                };
                string setCode = uf.Value.Trim('"');
                filter.Add(new SetFilter(setCode, uf.Op, kind));
            }
            else
            {
                filter = [];
                return false;
            }
        }
        return true;
    }

    private static bool TryParseSetOptions(
        List<ISetFilter> placeholderedFilter,
        ImmutableArray<FormatInformation> formatInformation,
        out List<ISetFilter> filter)
    {
        filter = [];
        foreach (ISetFilter cf in placeholderedFilter)
        {
            if (cf is not UnparsedOptionFilter uf)
            {
                filter.Add(cf);
                continue;
            }
            
            if (SetFormatPattern.IsMatch(uf.Token))
            {
                string formatName = uf.Value.Trim('"');
                if (!formatInformation.TryLoadFormatFromName(formatName, out var format))
                {
                    filter = [];
                    return false;
                }
                filter.Add(new FormatFilter(format, uf.Op, FormatFilterType.Any));
            }
            else if (SetSetPattern.IsMatch(uf.Token))
            {
                string setCode = uf.Value.Trim('"');
                filter.Add(new SetFilter(setCode, uf.Op, SetKind.Any));
            }
            else if (CompletionPattern.IsMatch(uf.Token))
            {
                var upper = uf.Name.ToUpper();
                CompletionUnit u = upper[1] switch
                {
                    'A' => CompletionUnit.Absolute,
                    'P' => CompletionUnit.Percentage,
                    'T' => CompletionUnit.Total,
                    _ => throw new ArgumentException($"Invalid CompletionUnit {uf.Name[1]}")
                };
                Count c = upper[2] switch
                {
                    '1' => Count.x1,
                    '4' => Count.x4,
                    _ => throw new ArgumentException($"Invalid Count {uf.Name[2]}")
                };
                Rarity? r = upper.Length > 3 ? RarityExtension.FromChar(upper[3]) : null;
                filter.Add(new CompletionFilter(int.Parse(uf.Value), uf.Op, r, u, c));
            }
            else
            {
                filter = [];
                return false;
            }
        }
        return true;
    }

    private static bool ReplacePlaceholderFilter<T>(List<T> filter) where T: class
    {
        for (int i = 0; i < filter.Count; ++i)
        {
            if (filter[i] is ParanthesesPlaceholderFilter { Kind: ParanthesesKind.Start } ps)
            {
                List<T> subfilter = [];
                int endIndex = -1;
                for (int j = i + 1; j < filter.Count; ++j)
                {
                    if (filter[j] is ParanthesesPlaceholderFilter { Kind: ParanthesesKind.End } pe
                        && pe.Level == ps.Level)
                    {
                        endIndex = j;
                    }
                    else
                    {
                        subfilter.Add(filter[j]);
                    }
                }
                if (subfilter.Count == 0)
                    return false;

                if (!ReplacePlaceholderFilter(subfilter))
                    return false;
                filter[i] = Cast<T>(new GroupFilter<T>(subfilter, GroupOperator.All));
                filter.RemoveRange(i + 1, endIndex - i);
                --i;
            }
        }

        for (int i = 0; i < filter.Count; ++i)
        {
            if (filter[i] is OrPlaceholderFilter)
            {
                // disallow "or" at start or end of chain
                if (i == 0 || i + 1 == filter.Count)
                    return false;

                var l = filter[i - 1];
                var r = filter[i + 1];
                // disallow "or" placeholder to the right (not possible to the left)
                if (r is OrPlaceholderFilter)
                    return false;

                filter[i] = Cast<T>(new GroupFilter<T>(new([filter[i - 1], filter[i + 1]]), GroupOperator.Any));
                filter.Remove(l);
                filter.Remove(r);
                --i;
            }
        }
        return true;
    }
}
