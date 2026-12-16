using System.Text;

namespace Amsel.Data;

internal static class TextSearchTokenizer
{
    internal static List<string> Tokenize(string raw)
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
}
