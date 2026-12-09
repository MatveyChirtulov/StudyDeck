namespace StudyDeck.Domain;

/// <summary>Запись журнала повторений.</summary>
public class ReviewLog
{
    public int Id { get; set; }

    public int CardId { get; set; }

    public ReviewRating Rating { get; set; }

    public DateTime ReviewedAtUtc { get; set; } = DateTime.UtcNow;

    public int IntervalDaysAfter { get; set; }

    public double EaseFactorAfter { get; set; }
}
