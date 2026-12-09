namespace StudyDeck.Domain;

/// <summary>Колода карточек по одной теме.</summary>
public class Deck
{
    public int Id { get; set; }

    /// <summary>Название колоды. Обязательное, непустое.</summary>
    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
