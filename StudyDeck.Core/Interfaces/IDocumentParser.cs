namespace StudyDeck.Interfaces;

public interface IDocumentParser
{
    Task<DocumentParseResult> ParseAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default);
}

public sealed class DocumentParseResult
{
    public bool IsValid { get; init; }

    public string Text { get; init; } = string.Empty;

    public string? Error { get; init; }

    public static DocumentParseResult Success(string text) => new() { IsValid = true, Text = text };

    public static DocumentParseResult Fail(string error) => new() { IsValid = false, Error = error };
}
