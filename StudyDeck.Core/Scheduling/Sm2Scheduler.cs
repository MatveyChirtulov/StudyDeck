using StudyDeck.Domain;
using StudyDeck.Interfaces;

namespace StudyDeck.Scheduling;

/// <summary>
/// Реализация алгоритма SM-2.
/// Again сбрасывает прогресс; Hard слабо увеличивает интервал;
/// Good и Easy увеличивают интервал согласно коэффициенту лёгкости.
/// </summary>
public class Sm2Scheduler : IScheduler
{
    public const double MinimumEaseFactor = 1.3;
    public const int MinimumIntervalDays = 1;

    public ReviewState Schedule(ReviewState currentState, ReviewRating rating, DateTime reviewDateUtc)
    {
        ArgumentNullException.ThrowIfNull(currentState);

        var next = new ReviewState
        {
            CardId = currentState.CardId,
            Repetition = currentState.Repetition,
            EaseFactor = currentState.EaseFactor,
            IntervalDays = currentState.IntervalDays
        };

        switch (rating)
        {
            case ReviewRating.Again:
                next.Repetition = 0;
                next.IntervalDays = 0;
                next.EaseFactor = Math.Max(MinimumEaseFactor, next.EaseFactor - 0.20);
                next.NextReviewDateUtc = reviewDateUtc.Date;
                break;

            case ReviewRating.Hard:
                next.Repetition = 0;
                next.IntervalDays = Math.Max(MinimumIntervalDays, (int)Math.Round(next.IntervalDays * 1.2));
                next.EaseFactor = Math.Max(MinimumEaseFactor, next.EaseFactor - 0.15);
                next.NextReviewDateUtc = reviewDateUtc.Date.AddDays(next.IntervalDays);
                break;

            case ReviewRating.Good:
            case ReviewRating.Easy:
                next.Repetition += 1;
                if (rating == ReviewRating.Easy)
                {
                    next.EaseFactor += 0.10;
                }

                next.EaseFactor = Math.Max(MinimumEaseFactor, next.EaseFactor);
                next.IntervalDays = next.Repetition switch
                {
                    1 => 1,
                    2 => 6,
                    _ => Math.Max(MinimumIntervalDays, (int)Math.Round(next.IntervalDays * next.EaseFactor))
                };

                next.NextReviewDateUtc = reviewDateUtc.Date.AddDays(next.IntervalDays);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(rating), rating, "Неизвестная оценка повторения.");
        }

        return next;
    }
}
