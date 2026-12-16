using StudyDeck.Domain;
using StudyDeck.Interfaces;
using StudyDeck.Services;

namespace StudyDeck.Tests;

/// <summary>Спецификации UT-11 и UT-12 из отчёта по лабораторной № 5.</summary>
public class ReviewSessionTests
{
    private static readonly DateTime ReviewDate = new(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task UT11_GoodRating_PassesStateToSchedulerAndSavesResult()
    {
        var current = new ReviewState
        {
            CardId = 4,
            Repetition = 0,
            EaseFactor = 2.5,
            IntervalDays = 0,
            NextReviewDateUtc = new DateTime(2026, 12, 9)
        };
        var card = new Card
        {
            Id = 4,
            DeckId = 1,
            Question = "Митоз",
            Answer = "Деление клетки",
            ReviewState = current
        };
        var saved = new ReviewState
        {
            CardId = 4,
            Repetition = 1,
            EaseFactor = 2.5,
            IntervalDays = 1,
            NextReviewDateUtc = new DateTime(2026, 12, 10)
        };
        var scheduler = new RecordingScheduler(saved);
        var repository = new RecordingCardRepository(card);
        var service = new CardService(repository, scheduler);

        var next = await service.ReviewAsync(card.Id, ReviewRating.Good, ReviewDate);

        Assert.Equal(current.Repetition, scheduler.ReceivedState!.Repetition);
        Assert.Equal(current.EaseFactor, scheduler.ReceivedState.EaseFactor, precision: 2);
        Assert.Equal(current.IntervalDays, scheduler.ReceivedState.IntervalDays);
        Assert.Equal(ReviewRating.Good, scheduler.ReceivedRating);
        Assert.Equal(ReviewDate, scheduler.ReceivedDate);
        Assert.Same(saved, next);
        Assert.Equal(saved.Repetition, repository.SavedCard!.ReviewState.Repetition);
        Assert.Equal(saved.IntervalDays, repository.SavedCard.ReviewState.IntervalDays);
        Assert.Equal(saved.NextReviewDateUtc, repository.SavedCard.ReviewState.NextReviewDateUtc);
        Assert.Equal(ReviewRating.Good, repository.SavedRating);
    }

    [Fact]
    public async Task UT12_NoDueCards_BlocksSessionWithMessage()
    {
        var repository = new RecordingCardRepository(card: null);
        var service = new CardService(repository, new RecordingScheduler(new ReviewState()));

        var due = await service.GetDueAsync(ReviewDate);

        Assert.Empty(due);
        Assert.True(ReviewSession.IsBlocked(due.Count, out var message));
        Assert.Equal("На сегодня повторений нет.", message);
    }

    private sealed class RecordingScheduler : IScheduler
    {
        private readonly ReviewState _next;

        public RecordingScheduler(ReviewState next) => _next = next;

        public ReviewState? ReceivedState { get; private set; }

        public ReviewRating ReceivedRating { get; private set; }

        public DateTime ReceivedDate { get; private set; }

        public ReviewState Schedule(ReviewState currentState, ReviewRating rating, DateTime reviewDateUtc)
        {
            ReceivedState = new ReviewState
            {
                CardId = currentState.CardId,
                Repetition = currentState.Repetition,
                EaseFactor = currentState.EaseFactor,
                IntervalDays = currentState.IntervalDays,
                NextReviewDateUtc = currentState.NextReviewDateUtc
            };
            ReceivedRating = rating;
            ReceivedDate = reviewDateUtc;
            return _next;
        }
    }

    private sealed class RecordingCardRepository : ICardRepository
    {
        private readonly Card? _card;

        public RecordingCardRepository(Card? card) => _card = card;

        public Card? SavedCard { get; private set; }

        public ReviewRating SavedRating { get; private set; }

        public Task<IReadOnlyList<Card>> GetByDeckAsync(int deckId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Card>>([]);

        public Task<Card?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(_card);

        public Task<Card> CreateAsync(int deckId, string question, string answer, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task UpdateAsync(Card card, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<IReadOnlyList<Card>> GetDueAsync(DateTime asOfDateUtc, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Card>>([]);

        public Task<int> CountDueAsync(DateTime asOfDateUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<IReadOnlyList<Card>> GetUpcomingAsync(DateTime asOfDateUtc, int? deckId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Card>>([]);

        public Task SaveReviewResultAsync(Card card, ReviewRating rating, CancellationToken cancellationToken = default)
        {
            SavedCard = card;
            SavedRating = rating;
            return Task.CompletedTask;
        }
    }
}
