using SQLite;

namespace StudyDeck.Data;

[Table("decks")]
public class DeckTable
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}

[Table("cards")]
public class CardTable
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int DeckId { get; set; }

    [NotNull]
    public string Question { get; set; } = string.Empty;

    [NotNull]
    public string Answer { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}

[Table("review_states")]
public class ReviewStateTable
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int CardId { get; set; }

    public int Repetition { get; set; }

    public double EaseFactor { get; set; }

    public int IntervalDays { get; set; }

    [Indexed]
    public DateTime NextReviewDateUtc { get; set; }
}

[Table("review_logs")]
public class ReviewLogTable
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int CardId { get; set; }

    public int Rating { get; set; }

    public DateTime ReviewedAtUtc { get; set; }

    public int IntervalDaysAfter { get; set; }

    public double EaseFactorAfter { get; set; }
}
