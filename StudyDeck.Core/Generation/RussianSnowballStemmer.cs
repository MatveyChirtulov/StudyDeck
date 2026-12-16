namespace StudyDeck.Generation;

/// <summary>
/// Стеммер Snowball для русского: область RV и шаги perfective gerund, reflexive,
/// adjectival, verb, noun, derivational, tidy-up.
/// </summary>
public static class RussianSnowballStemmer
{
    private const string Vowels = "аеиоуыэюя";

    private static readonly Ending[] Perfective =
    [
        new("ившись", false), new("ывшись", false), new("вшись", true),
        new("ивши", false), new("ывши", false), new("вши", true),
        new("ив", false), new("ыв", false), new("в", true)
    ];

    private static readonly Ending[] Adjective =
    [
        new("ими", false), new("ыми", false), new("его", false), new("ого", false),
        new("ему", false), new("ому", false), new("ее", false), new("ие", false),
        new("ые", false), new("ое", false), new("ей", false), new("ий", false),
        new("ый", false), new("ой", false), new("ем", false), new("им", false),
        new("ым", false), new("ом", false), new("их", false), new("ых", false),
        new("ую", false), new("юю", false), new("ая", false), new("яя", false),
        new("ою", false), new("ею", false)
    ];

    private static readonly Ending[] Participle =
    [
        new("ующ", false), new("ивш", false), new("ывш", false),
        new("ющ", true), new("вш", true), new("нн", true), new("ем", true), new("щ", true)
    ];

    private static readonly Ending[] Reflexive = [new("ся", false), new("сь", false)];

    private static readonly Ending[] Verb =
    [
        new("ейте", false), new("уйте", false), new("ешь", true), new("нно", true),
        new("ила", false), new("ыла", false), new("ена", false), new("ите", false),
        new("или", false), new("ыли", false), new("ило", false), new("ыло", false),
        new("ено", false), new("ует", false), new("уют", false), new("ены", false),
        new("ить", false), new("ыть", false), new("ишь", false), new("ете", true),
        new("йте", true), new("ла", true), new("на", true), new("ли", true),
        new("ло", true), new("но", true), new("ет", true), new("ют", true),
        new("ны", true), new("ть", true), new("ей", false), new("уй", false),
        new("ил", false), new("ыл", false), new("им", false), new("ым", false),
        new("ен", false), new("ит", false), new("ыт", false), new("ую", false),
        new("ем", true), new("ят", false), new("ю", false), new("й", true),
        new("л", true), new("н", true)
    ];

    private static readonly Ending[] Noun =
    [
        new("иями", false), new("ями", false), new("ами", false), new("ией", false),
        new("иям", false), new("ием", false), new("иях", false), new("иею", false),
        new("ев", false), new("ов", false), new("ие", false), new("ье", false),
        new("еи", false), new("ии", false), new("ей", false), new("ой", false),
        new("ий", false), new("ям", false), new("ем", false), new("ам", false),
        new("ом", false), new("ах", false), new("ях", false), new("ию", false),
        new("ью", false), new("ия", false), new("ья", false), new("и", false),
        new("й", false), new("о", false), new("у", false), new("ы", false),
        new("ь", false), new("ю", false), new("я", false), new("а", false),
        new("е", false)
    ];

    public static string Stem(string word)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return string.Empty;
        }

        var value = word.Replace('ё', 'е').ToLowerInvariant();
        if (!value.Any(IsRussianLetter))
        {
            return value;
        }

        var rv = RegionAfterFirstVowel(value);
        var r2 = SecondRegion(value);
        if (!TryPerfectiveGerund(ref value, rv))
        {
            TryCut(ref value, rv, Reflexive);
            if (!TryAdjectival(ref value, rv) && !TryCut(ref value, rv, Verb))
            {
                TryCut(ref value, rv, Noun);
            }
        }

        TryCut(ref value, rv, [new("и", false)]);
        TryCut(ref value, r2, [new("ость", false), new("ост", false)]);
        Tidy(ref value, rv);
        return value;
    }

    private static bool TryPerfectiveGerund(ref string word, int regionStart)
        => TryCut(ref word, regionStart, Perfective);

    private static bool TryAdjectival(ref string word, int regionStart)
    {
        if (!TryCut(ref word, regionStart, Adjective))
        {
            return false;
        }

        TryCut(ref word, regionStart, Participle);
        return true;
    }

    private static bool TryCut(ref string word, int regionStart, Ending[] endings)
    {
        foreach (var ending in endings)
        {
            if (word.Length <= ending.Text.Length || !word.EndsWith(ending.Text, StringComparison.Ordinal))
            {
                continue;
            }

            var cut = word.Length - ending.Text.Length;
            if (cut < regionStart || !ContainsVowel(word.AsSpan(0, cut)))
            {
                continue;
            }

            if (ending.NeedsAorYa)
            {
                var mark = cut - 1;
                if (mark < regionStart)
                {
                    continue;
                }

                var previous = word[mark];
                if (previous != 'а' && previous != 'я')
                {
                    continue;
                }
            }

            word = word[..cut];
            return true;
        }

        return false;
    }

    private static void Tidy(ref string word, int regionStart)
    {
        if (TryCut(ref word, regionStart, [new("ейше", false), new("ейш", false)]))
        {
            UndoubleN(ref word, regionStart);
            return;
        }

        if (word.Length >= 2 && word[^1] == 'н' && word[^2] == 'н')
        {
            UndoubleN(ref word, regionStart);
            return;
        }

        TryCut(ref word, regionStart, [new("ь", false)]);
    }

    private static void UndoubleN(ref string word, int regionStart)
    {
        if (word.Length >= 2 && word[^1] == 'н' && word[^2] == 'н' && word.Length - 1 >= regionStart)
        {
            word = word[..^1];
        }
    }

    private static int RegionAfterFirstVowel(string word)
    {
        for (var i = 0; i < word.Length; i++)
        {
            if (IsVowel(word[i]))
            {
                return i + 1;
            }
        }

        return word.Length;
    }

    private static int SecondRegion(string word)
    {
        var r1 = FirstRegion(word, 0);
        return FirstRegion(word, r1);
    }

    private static int FirstRegion(string word, int start)
    {
        for (var i = start; i < word.Length - 1; i++)
        {
            if (IsVowel(word[i]) && !IsVowel(word[i + 1]))
            {
                return i + 2;
            }
        }

        return word.Length;
    }

    private static bool ContainsVowel(ReadOnlySpan<char> text)
    {
        foreach (var letter in text)
        {
            if (IsVowel(letter))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsVowel(char letter) => Vowels.Contains(letter);

    private static bool IsRussianLetter(char letter)
        => letter is >= 'а' and <= 'я' or 'ё';

    private readonly record struct Ending(string Text, bool NeedsAorYa);
}
