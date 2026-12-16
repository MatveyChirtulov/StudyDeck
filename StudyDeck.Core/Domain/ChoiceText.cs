namespace StudyDeck.Domain;

/// <summary>Отделяет текст вопроса от строки «Варианты:», которую добавляет импорт.</summary>
public static class ChoiceText
{
    public const string Marker = "\nВарианты: ";

    public static ChoicePrompt Split(string? question)
    {
        if (string.IsNullOrEmpty(question))
        {
            return new ChoicePrompt(string.Empty, []);
        }

        var index = question.LastIndexOf(Marker, StringComparison.Ordinal);
        if (index < 0)
        {
            return new ChoicePrompt(question, []);
        }

        var options = question[(index + Marker.Length)..]
            .Split("; ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new ChoicePrompt(question[..index], options);
    }
}

public sealed record ChoicePrompt(string Prompt, IReadOnlyList<string> Options);
