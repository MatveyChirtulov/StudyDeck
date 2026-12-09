namespace StudyDeck.Domain;

/// <summary>Карточка «вопрос → ответ».</summary>
public class Card
{
    public int Id { get; set; }

    public int DeckId { get; set; }

    public string Question { get; set; } = string.Empty;

    public string Answer { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Текущее состояние интервального повторения.</summary>
    public ReviewState ReviewState { get; set; } = new();
}
