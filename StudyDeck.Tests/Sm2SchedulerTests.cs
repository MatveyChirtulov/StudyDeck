using StudyDeck.Domain;
using StudyDeck.Scheduling;

namespace StudyDeck.Tests;

/// <summary>
/// Спецификации UT-07…UT-10 из отчёта по лабораторной № 5.
/// Числа совпадают с правилами <see cref="Sm2Scheduler"/>.
/// </summary>
public class Sm2SchedulerTests
{
    private static readonly DateTime ReviewDate = new(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc);
    private readonly Sm2Scheduler _scheduler = new();

    [Fact]
    public void UT07_Again_OnNewCard_SetsShortIntervalAndLowersEase()
    {
        var state = NewCard();

        var before = Snapshot(state);
        var next = _scheduler.Schedule(state, ReviewRating.Again, ReviewDate);

        Assert.Equal(0, next.Repetition);
        Assert.Equal(0, next.IntervalDays);
        Assert.Equal(2.5, next.EaseFactor, precision: 2);
        Assert.Equal(new DateTime(2026, 12, 9), next.NextReviewDateUtc);
        AssertUnchanged(state, before);
    }

    [Fact]
    public void UT08_Good_OnNewCard_SchedulesNextDay()
    {
        var next = _scheduler.Schedule(NewCard(), ReviewRating.Good, ReviewDate);

        Assert.Equal(1, next.Repetition);
        Assert.Equal(1, next.IntervalDays);
        Assert.Equal(2.5, next.EaseFactor, precision: 2);
        Assert.Equal(new DateTime(2026, 12, 10), next.NextReviewDateUtc);
    }

    [Fact]
    public void UT09_Again_DoesNotDropEaseBelowMinimum()
    {
        var state = new ReviewState
        {
            CardId = 7,
            Repetition = 4,
            EaseFactor = Sm2Scheduler.MinimumEaseFactor,
            IntervalDays = 10,
            NextReviewDateUtc = new DateTime(2026, 12, 1)
        };

        var before = Snapshot(state);
        var next = _scheduler.Schedule(state, ReviewRating.Again, ReviewDate);

        Assert.Equal(0, next.Repetition);
        Assert.Equal(0, next.IntervalDays);
        Assert.Equal(Sm2Scheduler.MinimumEaseFactor, next.EaseFactor, precision: 2);
        Assert.Equal(new DateTime(2026, 12, 9), next.NextReviewDateUtc);
        AssertUnchanged(state, before);
    }

    [Fact]
    public void UT10_UnknownRating_ThrowsAndLeavesStateUnchanged()
    {
        var state = new ReviewState
        {
            CardId = 3,
            Repetition = 2,
            EaseFactor = 2.5,
            IntervalDays = 6,
            NextReviewDateUtc = new DateTime(2026, 12, 9)
        };

        var before = Snapshot(state);
        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => _scheduler.Schedule(state, (ReviewRating)99, ReviewDate));

        Assert.Equal("rating", error.ParamName);
        AssertUnchanged(state, before);
    }

    private static ReviewState NewCard() => new()
    {
        CardId = 1,
        Repetition = 0,
        EaseFactor = 2.5,
        IntervalDays = 0,
        NextReviewDateUtc = new DateTime(2026, 12, 9)
    };

    private static ReviewState Snapshot(ReviewState state) => new()
    {
        CardId = state.CardId,
        Repetition = state.Repetition,
        EaseFactor = state.EaseFactor,
        IntervalDays = state.IntervalDays,
        NextReviewDateUtc = state.NextReviewDateUtc
    };

    private static void AssertUnchanged(ReviewState state, ReviewState before)
    {
        Assert.Equal(before.CardId, state.CardId);
        Assert.Equal(before.Repetition, state.Repetition);
        Assert.Equal(before.EaseFactor, state.EaseFactor);
        Assert.Equal(before.IntervalDays, state.IntervalDays);
        Assert.Equal(before.NextReviewDateUtc, state.NextReviewDateUtc);
    }
}
