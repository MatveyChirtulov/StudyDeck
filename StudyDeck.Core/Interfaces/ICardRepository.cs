using StudyDeck.Domain;

namespace StudyDeck.Interfaces;

public interface ICardRepository
{
    Task<IReadOnlyList<Card>> GetByDeckAsync(
        int deckId,
        CancellationToken cancellationToken = default);

    Task<Card?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<Card> CreateAsync(
        int deckId,
        string question,
        string answer,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Card card,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Card>> GetDueAsync(
        DateTime asOfDateUtc,
        CancellationToken cancellationToken = default);

    Task<int> CountDueAsync(
        DateTime asOfDateUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Card>> GetUpcomingAsync(
        DateTime asOfDateUtc,
        int? deckId,
        CancellationToken cancellationToken = default);

    Task SaveReviewResultAsync(
        Card card,
        ReviewRating rating,
        CancellationToken cancellationToken = default);
}
