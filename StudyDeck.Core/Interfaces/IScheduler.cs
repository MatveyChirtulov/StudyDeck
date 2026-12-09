using StudyDeck.Domain;

namespace StudyDeck.Interfaces;

/// <summary>Планировщик интервального повторения SM-2.</summary>
public interface IScheduler
{
    /// <summary>Вычисляет новое состояние карточки после оценки пользователя.</summary>
    ReviewState Schedule(ReviewState currentState, ReviewRating rating, DateTime reviewDateUtc);
}
