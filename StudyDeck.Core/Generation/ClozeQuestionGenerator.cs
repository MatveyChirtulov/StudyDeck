using System.Text.RegularExpressions;
using StudyDeck.Domain;
using StudyDeck.Interfaces;

namespace StudyDeck.Generation;

/// <summary>Карточки с пропуском ключевого слова: токены, стоп-слова, TF-IDF и стемминг.</summary>
public sealed class ClozeQuestionGenerator : IQuestionGenerator
{
    public const int MaxCandidates = 20;
    private const int MinimumWordLength = 4;
    private static readonly Lazy<OnnxTermRanker?> Ranker = new(OnnxTermRanker.TryLoad);

    public bool LastRunUsedModel { get; private set; }

    private static readonly Regex SentenceSplit = new(@"(?<=[\.!\?])\s+|\n+", RegexOptions.Compiled);
    private static readonly Regex Words = new(@"\p{L}+", RegexOptions.Compiled);

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "этот", "эта", "эти", "этих", "этим", "этом", "этого", "этому", "этими",
        "тот", "та", "те", "того", "тому", "тем", "тех", "теми",
        "такой", "такая", "такие", "такое", "таких", "таким",
        "который", "которая", "которые", "которое", "которого", "которой", "которых", "которым",
        "быть", "был", "была", "были", "было", "будет", "будут", "есть",
        "если", "когда", "чтобы", "потому", "поэтому", "также", "тоже", "только",
        "можно", "нельзя", "очень", "уже", "ещё", "еще", "себя", "свой", "своя", "свои", "своё",
        "меня", "тебя", "него", "неё", "нее", "них", "нам", "вам",
        "между", "через", "после", "перед", "около", "просто", "сразу", "снова",
        "тогда", "здесь", "туда", "сюда", "вот", "либо", "будто", "хотя", "пока",
        "зато", "ведь", "лишь", "почти", "например", "однако", "значит", "именно",
        "является", "являются", "являлся", "была", "будет"
    };

    public IReadOnlyList<CardCandidate> Generate(string text) => Generate(text, useLocalModel: true);

    public IReadOnlyList<CardCandidate> Generate(string text, bool useLocalModel)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            LastRunUsedModel = false;
            return [];
        }

        var sentences = SentenceSplit.Split(text)
            .Select(sentence => sentence.Trim())
            .Where(sentence => sentence.Length > 0)
            .ToList();

        var analyzed = sentences.Select(Analyze).ToList();
        var documentFrequency = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var sentence in analyzed)
        {
            foreach (var stem in sentence.Counts.Keys)
            {
                documentFrequency[stem] = documentFrequency.GetValueOrDefault(stem) + 1;
            }
        }

        var ranked = new List<ScoredCard>();
        var modelUsed = false;
        for (var index = 0; index < analyzed.Count; index++)
        {
            IReadOnlyDictionary<string, float> modelScores = new Dictionary<string, float>();
            var ranker = useLocalModel ? Ranker.Value : null;
            if (ranker is not null)
            {
                try
                {
                    modelScores = ranker.Score(
                        analyzed[index].Sentence,
                        analyzed[index].Surfaces.Values.ToList());
                    modelUsed |= modelScores.Count > 0;
                }
                catch (Exception exception)
                {
                    System.Diagnostics.Debug.WriteLine(exception);
                }
            }

            var best = ChooseTerm(analyzed[index], documentFrequency, analyzed.Count, modelScores);
            if (best is null)
            {
                continue;
            }

            var question = BlankOut(analyzed[index].Sentence, best.Surface);
            if (question is null)
            {
                continue;
            }

            ranked.Add(new ScoredCard(best.Score, new CardCandidate
            {
                Question = question,
                Answer = best.Surface
            }));
        }

        var cards = ranked
            .OrderByDescending(card => card.Score)
            .Select(card => card.Candidate)
            .GroupBy(card => card.Question, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Take(MaxCandidates)
            .ToList();

        var pool = analyzed
            .SelectMany(sentence => sentence.Surfaces)
            .GroupBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(group => group.First().Value)
            .ToList();
        AddChoices(cards, pool);
        LastRunUsedModel = modelUsed;
        return cards;
    }

    private static SentenceAnalysis Analyze(string sentence)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var surfaces = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match match in Words.Matches(sentence))
        {
            var surface = match.Value;
            if (!IsContentWord(surface))
            {
                continue;
            }

            var stem = RussianSnowballStemmer.Stem(surface);
            if (stem.Length < 3 || StopWords.Contains(stem))
            {
                continue;
            }

            counts[stem] = counts.GetValueOrDefault(stem) + 1;
            surfaces.TryAdd(stem, surface);
        }

        return new SentenceAnalysis(sentence, counts, surfaces);
    }

    private static ChosenTerm? ChooseTerm(
        SentenceAnalysis sentence,
        Dictionary<string, int> documentFrequency,
        int sentenceCount,
        IReadOnlyDictionary<string, float> modelScores)
    {
        ChosenTerm? best = null;
        foreach (var (stem, count) in sentence.Counts)
        {
            var surface = sentence.Surfaces[stem];
            var tf = 1 + Math.Log(count);
            var idf = Math.Log((sentenceCount + 1.0) / (documentFrequency[stem] + 1.0)) + 1;
            var model = modelScores.TryGetValue(surface, out var weight) ? weight : 0;
            var score = tf * idf * Math.Min(surface.Length, 12) * (1 + Math.Max(model, 0));
            if (best is null || score > best.Score)
            {
                best = new ChosenTerm(surface, score);
            }
        }

        return best;
    }

    private static void AddChoices(List<CardCandidate> cards, List<string> pool)
    {
        if (pool.Count < 4)
        {
            return;
        }

        foreach (var card in cards)
        {
            var others = pool
                .Where(answer => !answer.Equals(card.Answer, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (others.Count < 3)
            {
                continue;
            }

            var random = new Random(StableSeed(card.Question + "\n" + card.Answer));
            Shuffle(others, random);
            var options = others.Take(3).Append(card.Answer).ToList();
            Shuffle(options, random);
            card.Question = card.Question + "\nВарианты: " + string.Join("; ", options);
        }
    }

    private static void Shuffle<T>(IList<T> items, Random random)
    {
        for (var index = items.Count - 1; index > 0; index--)
        {
            var swap = random.Next(index + 1);
            (items[index], items[swap]) = (items[swap], items[index]);
        }
    }

    private static int StableSeed(string text)
    {
        unchecked
        {
            var hash = 17;
            foreach (var symbol in text)
            {
                hash = (hash * 31) + symbol;
            }

            return hash;
        }
    }

    private static string? BlankOut(string sentence, string surface)
    {
        var pattern = new Regex(
            $@"(?<!\p{{L}}){Regex.Escape(surface)}(?!\p{{L}})",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var replaced = pattern.Replace(sentence, "_____", 1);
        return replaced == sentence ? null : replaced;
    }

    private static bool IsContentWord(string surface)
    {
        if (surface.Length < MinimumWordLength)
        {
            return false;
        }

        var lower = surface.ToLowerInvariant().Replace('ё', 'е');
        return !StopWords.Contains(lower);
    }

    private sealed record SentenceAnalysis(
        string Sentence,
        Dictionary<string, int> Counts,
        Dictionary<string, string> Surfaces);

    private sealed record ChosenTerm(string Surface, double Score);

    private sealed record ScoredCard(double Score, CardCandidate Candidate);
}
