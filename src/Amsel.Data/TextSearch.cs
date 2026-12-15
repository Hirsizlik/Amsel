using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;
using Amsel.Data.TextSearchFilter;
using Amsel.Data.TextSearchFilter.Placeholder;

namespace Amsel.Data;

public partial class TextSearch
{
    private readonly FrozenSet<ICardFilter> filter;

    [GeneratedRegex("^\\w+(<|<=|>|>=|=|:|!=)(.+)$")]
    private static partial Regex GenericPattern { get; }
    [GeneratedRegex("^R(<|<=|>|>=|=|:|!=)([LCURM])$", RegexOptions.IgnoreCase)]
    private static partial Regex RarityPattern { get; }
    [GeneratedRegex("^Q(<|<=|>|>=|=|:|!=)(\\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex QuantityPattern { get; }
    [GeneratedRegex("^QO(<|<=|>|>=|=|:|!=)(\\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex QuantityOverallPattern { get; }
    [GeneratedRegex("^(F|BANNED|LEGAL)(=|:|!=)(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex FormatPattern { get; }
    [GeneratedRegex("^IS(=|:|!=)(COLLECTIBLE|BANNED)$", RegexOptions.IgnoreCase)]
    private static partial Regex IsPattern { get; }
    [GeneratedRegex("^(S|E|DRS)(=|:|!=)(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex SetPattern { get; }


    public static bool TryParse(
        string raw,
        ImmutableArray<FormatInformation> formatInformation,
        FrozenDictionary<uint, int> ownedByTitle,
        out TextSearch result)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            // empty search string is fine...
            result = new TextSearch([]);
            return true;
        }
        List<string> tokens = Tokenize(raw);
        if (tokens.Count == 0)
        {
            // ...but having no tokens after parsing is not
            result = new TextSearch([]);
            return false;
        }
        return TryParseOptions(tokens, formatInformation, ownedByTitle, out result);
    }

    private static bool TryParseOptions(
        List<string> tokens,
        ImmutableArray<FormatInformation> formatInformation,
        FrozenDictionary<uint, int> ownedByTitle,
        out TextSearch textSearch)
    {
        List<ICardFilter> filter = [];
        int currentParanthesesLevel = 0;
        foreach (string token in tokens)
        {
            if (token == "(")
            {
                filter.Add(new ParanthesesPlaceholderFilter(ParanthesesKind.Start, currentParanthesesLevel));
                currentParanthesesLevel++;
            }
            else if (token == ")")
            {
                currentParanthesesLevel--;
                filter.Add(new ParanthesesPlaceholderFilter(ParanthesesKind.End, currentParanthesesLevel));
            }
            else if (token.Equals("OR", StringComparison.OrdinalIgnoreCase))
            {
                filter.Add(new OrPlaceholderFilter());
            }
            else if (!GenericPattern.IsMatch(token))
            {
                filter.Add(new NameFilter(token.Trim('"')));
            }
            else if (RarityPattern.Match(token) is { Success: true } rarityMatch)
            {
                var op = FilterOperatorExtension.FromString(rarityMatch.Groups[1].Value);
                char rarityChar = rarityMatch.Groups[2].Value[0];
                filter.Add(new RarityFilter(
                    RarityExtension.FromChar(rarityChar),
                    op
                ));
            }
            else if (QuantityPattern.Match(token) is { Success: true } quantityMatch)
            {
                var op = FilterOperatorExtension.FromString(quantityMatch.Groups[1].Value);
                int quantity = int.Parse(quantityMatch.Groups[2].Value);
                filter.Add(new QuantityFilter(
                    quantity,
                    op
                ));
            }
            else if (QuantityOverallPattern.Match(token) is { Success: true } quantityOverallMatch)
            {
                var op = FilterOperatorExtension.FromString(quantityOverallMatch.Groups[1].Value);
                int quantity = int.Parse(quantityOverallMatch.Groups[2].Value);
                filter.Add(new QuantityOverallFilter(
                    quantity,
                    op,
                    ownedByTitle
                ));
            }
            else if (FormatPattern.Match(token) is { Success: true } formatMatch)
            {
                FormatFilterType type = Enum.TryParse<FormatFilterType>(formatMatch.Groups[1].Value, true, out var result)
                    ? result
                    : FormatFilterType.Any;
                var op = FilterOperatorExtension.FromString(formatMatch.Groups[2].Value);
                string formatName = formatMatch.Groups[3].Value.Trim('"');
                FormatInformation? format = formatInformation
                    .FirstOrDefault(f => f.Name.Equals(formatName, StringComparison.OrdinalIgnoreCase));
                if (format == null)
                {
                    textSearch = new TextSearch([]);
                    return false;
                }
                filter.Add(new FormatFilter(format, op, type));
            }
            else if (IsPattern.Match(token) is { Success: true } isMatch)
            {
                var op = FilterOperatorExtension.FromString(isMatch.Groups[1].Value);
                var type = Enum.Parse<IsFilterType>(isMatch.Groups[2].Value, true);
                filter.Add(new IsFilter(type, op, formatInformation));
            }
            else if (SetPattern.Match(token) is { Success: true } setMatch)
            {
                SetKind kind = setMatch.Groups[1].Value.ToUpperInvariant() switch
                {
                    "S" => SetKind.Any,
                    "E" => SetKind.Expansion,
                    "DRS" => SetKind.DigitalReleaseSet,
                    _ => throw new ArgumentException("Invalid SetKind")
                };
                var op = FilterOperatorExtension.FromString(setMatch.Groups[2].Value);
                string setCode = setMatch.Groups[3].Value.Trim('"');
                filter.Add(new SetFilter(setCode, op, kind));
            }
            else
            {
                textSearch = new TextSearch([]);
                return false;
            }
        }

        if (!ReplacePlaceholderFilter(filter))
        {
            textSearch = new TextSearch([]);
            return false;
        }

        if (filter.Any(f => f is IPlaceholderFilter))
        {
            textSearch = new TextSearch([]);
            Console.Error.WriteLine($"Search \"{string.Join(' ', tokens)}\" contains PlaceholderFilter");
            return false;
        }

        textSearch = new TextSearch(filter);
        return true;
    }

    private static bool ReplacePlaceholderFilter(List<ICardFilter> filter)
    {
        for (int i = 0; i < filter.Count; ++i)
        {
            if (filter[i] is ParanthesesPlaceholderFilter {Kind: ParanthesesKind.Start} ps)
            {
                List<ICardFilter> subfilter = [];
                int endIndex = -1;
                for (int j = i+1; j < filter.Count; ++j)
                {
                    if (filter[j] is ParanthesesPlaceholderFilter {Kind: ParanthesesKind.End} pe
                        && pe.Level == ps.Level)
                    {
                        endIndex = j;
                    } else
                    {
                        subfilter.Add(filter[j]);
                    }
                }
                if (subfilter.Count == 0)
                    return false;

                if (!ReplacePlaceholderFilter(subfilter))
                    return false;
                filter[i] = new GroupFilter<ICardFilter>(subfilter, GroupOperator.All);
                filter.RemoveRange(i + 1, endIndex - i);
                --i;
            }
        }

        for (int i = 0; i < filter.Count; ++i)
        {
            if (filter[i] is OrPlaceholderFilter)
            {
                // disallow "or" at start or end of chain
                if (i == 0 || i+1 == filter.Count)
                    return false;

                var l = filter[i-1];
                var r = filter[i+1];
                // disallow "or" placeholder to the right (not possible to the left)
                if (r is OrPlaceholderFilter)
                    return false;

                filter[i] = new GroupFilter<ICardFilter>(new([filter[i-1], filter[i+1]]), GroupOperator.Any);
                filter.Remove(l);
                filter.Remove(r);
                --i;
            }
        }
        return true;
    }

    private static List<string> Tokenize(string raw)
    {
        StringBuilder currentWord = new();
        bool inQuotes = false;
        int inParanthesesLevel = 0;
        List<string> words = [];
        void AddCurrentWord()
        {
            if (currentWord.Length > 0)
            {
                words.Add(currentWord.ToString());
                currentWord.Clear();
            }
        }
        foreach (char c in raw)
        {

            if (c == '"')
            {
                inQuotes = !inQuotes;
                currentWord.Append(c);
            }
            else if (c == '(' && !inQuotes)
            {
                AddCurrentWord();
                inParanthesesLevel++;
                currentWord.Append(c);
                AddCurrentWord();
            }
            else if (c == ')' && !inQuotes)
            {
                if (inParanthesesLevel == 0)
                    return [];
                AddCurrentWord();
                inParanthesesLevel--;
                currentWord.Append(c);
                AddCurrentWord();
            }
            else if (c == ' ' && !inQuotes)
            {
                AddCurrentWord();
            }
            else
            {
                currentWord.Append(c);
            }
        }
        if (inQuotes || inParanthesesLevel != 0)
        {
            // missing closing " or missing parantheses
            return [];
        }
        AddCurrentWord(); // the last word if not already added
        return words;
    }

    public static TextSearch Empty()
    {
        return new TextSearch([]);
    }

    private TextSearch(IEnumerable<ICardFilter> filter)
    {
        this.filter = filter.ToFrozenSet();
    }

    public bool FilterCard(CardStats card)
    {
        bool result = true;
        foreach (var f in filter)
        {
            result &= f.Apply(card);
        }
        return result;
    }

    public override bool Equals(object? obj)
    {
        if (obj is not TextSearch tObj)
        {
            return false;
        }
        return filter.SetEquals(tObj.filter);
    }

    public override int GetHashCode()
    {
        HashCode hc = new();
        foreach (var f in filter)
        {
            hc.Add(f);
        }
        return hc.ToHashCode();
    }
}
