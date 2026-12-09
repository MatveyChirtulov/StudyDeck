using StudyDeck.Domain;

namespace StudyDeck.Interfaces;

public interface IDeckRepository
{
    Task<IReadOnlyList<Deck>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<Deck?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<Deck> CreateAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Deck deck,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
}
