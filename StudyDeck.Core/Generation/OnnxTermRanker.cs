using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;

namespace StudyDeck.Generation;

/// <summary>
/// Локальная модель rubert-tiny2 оценивает, насколько слово выделяется в предложении.
/// Модель не пишет новый текст: она только расставляет веса по словам.
/// </summary>
public sealed class OnnxTermRanker : IDisposable
{
    private const int MaxTokens = 96;
    private readonly InferenceSession _session;
    private readonly BertTokenizer _tokenizer;
    private readonly string _inputIds;
    private readonly string _attention;
    private readonly string? _tokenTypes;
    private readonly string _embeddings;
    private readonly object _gate = new();

    private OnnxTermRanker(InferenceSession session, BertTokenizer tokenizer, string embeddings)
    {
        _session = session;
        _tokenizer = tokenizer;
        _embeddings = embeddings;
        _inputIds = Name(session, "input_ids");
        _attention = Name(session, "attention_mask");
        _tokenTypes = session.InputMetadata.Keys.FirstOrDefault(key =>
            key.Contains("token_type", StringComparison.OrdinalIgnoreCase));
    }

    public static string? LastError { get; private set; }

    public static OnnxTermRanker? TryLoad()
    {
        try
        {
            var directory = LocalModel.FindDirectory();
            if (directory is null)
            {
                LastError = "Файлы модели не найдены.";
                return null;
            }

            var tokenizer = BertTokenizer.Create(
                Path.Combine(directory, LocalModel.VocabName),
                new BertOptions { LowerCaseBeforeTokenization = true });
            using var options = new SessionOptions
            {
                GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
                IntraOpNumThreads = 2
            };
            var session = new InferenceSession(Path.Combine(directory, LocalModel.FileName), options);
            var embeddings = session.OutputMetadata.Keys.FirstOrDefault(key =>
                key.Contains("token", StringComparison.OrdinalIgnoreCase)
                || key.Contains("hidden", StringComparison.OrdinalIgnoreCase))
                ?? session.OutputMetadata.Keys.FirstOrDefault();
            if (embeddings is null)
            {
                session.Dispose();
                LastError = "У модели нет выходного тензора.";
                return null;
            }

            return new OnnxTermRanker(session, tokenizer, embeddings);
        }
        catch (Exception exception)
        {
            LastError = exception.ToString();
            return null;
        }
    }

    public IReadOnlyDictionary<string, float> Score(string sentence, IReadOnlyList<string> surfaces)
    {
        var scores = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(sentence) || surfaces.Count == 0)
        {
            return scores;
        }

        var text = sentence.ToLowerInvariant().Replace('ё', 'е');
        string? normalized = null;
        var tokens = _tokenizer.EncodeToTokens(text, out normalized, considerPreTokenization: true, considerNormalization: true);
        if (tokens.Count < 3)
        {
            return scores;
        }

        if (tokens.Count > MaxTokens)
        {
            tokens = tokens.Take(MaxTokens - 1).Append(tokens[^1]).ToList();
        }

        var length = tokens.Count;
        var ids = new DenseTensor<long>(new[] { 1, length });
        var mask = new DenseTensor<long>(new[] { 1, length });
        var types = new DenseTensor<long>(new[] { 1, length });
        for (var i = 0; i < length; i++)
        {
            ids[0, i] = tokens[i].Id;
            mask[0, i] = 1;
        }

        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor(_inputIds, ids),
            NamedOnnxValue.CreateFromTensor(_attention, mask)
        };
        if (_tokenTypes is not null)
        {
            inputs.Add(NamedOnnxValue.CreateFromTensor(_tokenTypes, types));
        }

        lock (_gate)
        {
            using var results = _session.Run(inputs);
            var tensor = results.First(result => result.Name == _embeddings).AsTensor<float>();
            if (tensor.Rank != 3 || tensor.Dimensions[1] < length)
            {
                return scores;
            }

            var hidden = tensor.Dimensions[2];
            var mean = Mean(tensor, length, hidden);
            foreach (var surface in surfaces.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var range = Find(text, surface);
                if (range is null)
                {
                    continue;
                }

                var vector = MeanOf(tensor, tokens, range.Value, hidden);
                if (vector is null)
                {
                    continue;
                }

                scores[surface] = 1f - Cosine(vector, mean);
            }
        }

        return scores;
    }

    public void Dispose() => _session.Dispose();

    private static float[] Mean(Tensor<float> tensor, int length, int hidden)
    {
        var mean = new float[hidden];
        var used = 0;
        for (var token = 1; token < length - 1; token++)
        {
            Add(mean, tensor, token);
            used++;
        }

        Scale(mean, Math.Max(used, 1));
        return mean;
    }

    private static float[]? MeanOf(Tensor<float> tensor, IReadOnlyList<EncodedToken> tokens, (int Start, int End) range, int hidden)
    {
        var mean = new float[hidden];
        var used = 0;
        for (var i = 0; i < tokens.Count; i++)
        {
            var offset = tokens[i].Offset;
            var start = offset.Start.Value;
            var end = offset.End.Value;
            if (end <= range.Start || start >= range.End || tokens[i].Value is "[CLS]" or "[SEP]" or "[PAD]")
            {
                continue;
            }

            Add(mean, tensor, i);
            used++;
        }

        if (used == 0)
        {
            return null;
        }

        Scale(mean, used);
        return mean;
    }

    private static void Add(float[] target, Tensor<float> tensor, int token)
    {
        for (var h = 0; h < target.Length; h++)
        {
            target[h] += tensor[0, token, h];
        }
    }

    private static void Scale(float[] vector, int count)
    {
        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] /= count;
        }
    }

    private static float Cosine(float[] left, float[] right)
    {
        double dot = 0;
        double leftNorm = 0;
        double rightNorm = 0;
        for (var i = 0; i < left.Length; i++)
        {
            dot += left[i] * right[i];
            leftNorm += left[i] * left[i];
            rightNorm += right[i] * right[i];
        }

        var denom = Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm);
        return denom == 0 ? 0 : (float)(dot / denom);
    }

    private static (int Start, int End)? Find(string text, string surface)
    {
        var needle = surface.ToLowerInvariant().Replace('ё', 'е');
        var start = text.IndexOf(needle, StringComparison.Ordinal);
        return start < 0 ? null : (start, start + needle.Length);
    }

    private static string Name(InferenceSession session, string expected)
        => session.InputMetadata.Keys.FirstOrDefault(key => key.Equals(expected, StringComparison.OrdinalIgnoreCase))
           ?? session.InputMetadata.Keys.First();
}
