namespace StudyDeck.Domain;

/// <summary>Состояние карточки в алгоритме интервального повторения SM-2.</summary>
public class ReviewState
{
    public int Id { get; set; }

    public int CardId { get; set; }

    /// <summary>Количество последовательных успешных повторений.</summary>
    public int Repetition { get; set; }

    /// <summary>Коэффициент лёгкости SM-2; диапазон от 1.3 и выше.</summary>
    public double EaseFactor { get; set; } = 2.5;

    /// <summary>Текущий интервал в днях.</summary>
    public int IntervalDays { get; set; }

    /// <summary>Дата следующего показа карточки.</summary>
    public DateTime NextReviewDateUtc { get; set; } = DateTime.UtcNow.Date;
}
