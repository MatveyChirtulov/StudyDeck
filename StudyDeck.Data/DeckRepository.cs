
using SQLite;
using StudyDeck.Domain;
using StudyDeck.Interfaces;

namespace StudyDeck.Data;

/// <summary>Реализация доступа к колодам через SQLite.</summary>
public class DeckRepository : IDeckRepository
{
    private readonly SQLiteAsyncConnection _db;

    public DeckRepository(StudyDeckDatabase database)
    {
        _db = database.Connection;
    }

    public async Task<IReadOnlyList<Deck>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.Table<DeckTable>().OrderBy(d => d.Name).ToListAsync();
        return rows.Select(ToDomain).ToList();
    }

    public async Task<Deck?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _db.FindAsync<DeckTable>(id);
        return row is null ? null : ToDomain(row);
    }

    public async Task<Deck> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название колоды не может быть пустым.", nameof(name));
        }

        var row = new DeckTable
        {
            Name = name.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        await _db.InsertAsync(row);
        return ToDomain(row);
    }

    public async Task UpdateAsync(Deck deck, CancellationToken cancellationToken = default)
    {
        var row = await _db.FindAsync<DeckTable>(deck.Id)
            ?? throw new InvalidOperationException("Колода не найдена.");

        row.Name = deck.Name;
        await _db.UpdateAsync(row);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var cards = await _db.Table<CardTable>().Where(card => card.DeckId == id).ToListAsync();

        await _db.RunInTransactionAsync(connection =>
        {
            foreach (var card in cards)
            {
                connection.Execute("DELETE FROM review_logs WHERE CardId = ?", card.Id);
                connection.Execute("DELETE FROM review_states WHERE CardId = ?", card.Id);
                connection.Delete<CardTable>(card.Id);
            }

            connection.Delete<DeckTable>(id);
        });
    }

    private static Deck ToDomain(DeckTable row) => new()
    {
        Id = row.Id,
        Name = row.Name,
        CreatedAtUtc = row.CreatedAtUtc
    };
}
