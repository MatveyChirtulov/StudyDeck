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

    /// <summary>Подпись для экрана колоды. В базу не записывается.</summary>
    public string DueLabel { get; set; } = string.Empty;

    /// <summary>Черновик правки на самой карточке. В базу не записывается.</summary>
    public bool IsInlineEditing { get; set; }

    public bool ShowReadOnly { get; set; } = true;

    public string DraftQuestion { get; set; } = string.Empty;

    public string DraftAnswer { get; set; } = string.Empty;
}
