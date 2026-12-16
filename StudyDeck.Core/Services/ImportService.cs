using StudyDeck.Domain;
using StudyDeck.Generation;
using StudyDeck.Interfaces;

namespace StudyDeck.Services;

/// <summary>Готовит черновики из файла. В колоду их не записывает.</summary>
public class ImportService
{
    public const string NoCardsMessage =
        "Из текста не получилось составить карточки. Карточки не созданы.";

    private readonly IDocumentParser _parser;
    private readonly IQuestionGenerator _generator;

    public ImportService(IDocumentParser parser, IQuestionGenerator generator)
    {
        _parser = parser;
        _generator = generator;
    }

    public Task<ImportPreparation> PrepareAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default)
        => PrepareAsync(content, fileName, useLocalModel: true, cancellationToken);

    public async Task<ImportPreparation> PrepareAsync(
        Stream content,
        string fileName,
        bool useLocalModel,
        CancellationToken cancellationToken = default)
    {
        var parsed = await _parser.ParseAsync(content, fileName, cancellationToken);
        if (!parsed.IsValid)
        {
            return ImportPreparation.Fail(parsed.Error ?? DocumentParseResult.Fail("Файл не разобран.").Error!);
        }

        var drafts = _generator is ClozeQuestionGenerator cloze
            ? cloze.Generate(parsed.Text, useLocalModel)
            : _generator.Generate(parsed.Text);
        var modelUsed = _generator is ClozeQuestionGenerator used && used.LastRunUsedModel;
        return drafts.Count == 0
            ? ImportPreparation.Fail(NoCardsMessage)
            : ImportPreparation.Success(drafts, modelUsed);
    }
}

public sealed class ImportPreparation
{
    public bool IsValid { get; init; }

    public bool ModelUsed { get; init; }

    public string? Error { get; init; }

    public IReadOnlyList<CardCandidate> Drafts { get; init; } = [];

    public static ImportPreparation Success(IReadOnlyList<CardCandidate> drafts, bool modelUsed) => new()
    {
        IsValid = true,
        Drafts = drafts,
        ModelUsed = modelUsed
    };

    public static ImportPreparation Fail(string error) => new()
    {
        IsValid = false,
        Error = error
    };
}
