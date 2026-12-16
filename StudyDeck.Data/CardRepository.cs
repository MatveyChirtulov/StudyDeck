using SQLite;
using StudyDeck.Domain;
using StudyDeck.Interfaces;

namespace StudyDeck.Data;

/// <summary>Доступ к карточкам и результатам повторения через SQLite.</summary>
public class CardRepository : ICardRepository
{
    private readonly SQLiteAsyncConnection _db;

    public CardRepository(StudyDeckDatabase database)
    {
        _db = database.Connection;
    }

    public async Task<IReadOnlyList<Card>> GetByDeckAsync(int deckId, CancellationToken cancellationToken = default)
    {
        var cards = await _db.Table<CardTable>().Where(c => c.DeckId == deckId).ToListAsync();
        var states = await LoadStatesByCardIdAsync(cards.Select(card => card.Id).ToArray());
        return cards
            .Select(row => ToDomain(row, states.GetValueOrDefault(row.Id)))
            .ToList();
    }

    public async Task<Card?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _db.FindAsync<CardTable>(id);
        if (row is null)
        {
            return null;
        }

        var state = await _db.Table<ReviewStateTable>().FirstOrDefaultAsync(s => s.CardId == id);
        return ToDomain(row, state);
    }

    public async Task<Card> CreateAsync(int deckId, string question, string answer, CancellationToken cancellationToken = default)
    {
        var row = new CardTable
        {
            DeckId = deckId,
            Question = question.Trim(),
            Answer = answer.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        await _db.InsertAsync(row);

        var state = new ReviewStateTable
        {
            CardId = row.Id,
            Repetition = 0,
            EaseFactor = 2.5,
            IntervalDays = 0,
            NextReviewDateUtc = DateTime.UtcNow.Date
        };

        await _db.InsertAsync(state);
        return ToDomain(row, state);
    }

    public async Task<IReadOnlyList<Card>> GetDueAsync(DateTime asOfDateUtc, CancellationToken cancellationToken = default)
    {
        var date = asOfDateUtc.Date;
        var states = await _db.Table<ReviewStateTable>()
            .Where(s => s.NextReviewDateUtc <= date)
            .ToListAsync();

        return await JoinCardsAsync(states, deckId: null);
    }

    public Task<int> CountDueAsync(DateTime asOfDateUtc, CancellationToken cancellationToken = default)
    {
        var date = asOfDateUtc.Date;
        return _db.Table<ReviewStateTable>().Where(state => state.NextReviewDateUtc <= date).CountAsync();
    }

    public async Task<IReadOnlyList<Card>> GetUpcomingAsync(
        DateTime asOfDateUtc,
        int? deckId,
        CancellationToken cancellationToken = default)
    {
        var date = asOfDateUtc.Date;
        var states = await _db.Table<ReviewStateTable>()
            .Where(s => s.NextReviewDateUtc > date)
            .ToListAsync();

        return await JoinCardsAsync(states, deckId);
    }

    private async Task<List<Card>> JoinCardsAsync(List<ReviewStateTable> states, int? deckId)
    {
        var cards = await LoadCardsByIdAsync(states.Select(state => state.CardId).ToArray());
        var result = new List<Card>();
        foreach (var state in states)
        {
            if (!cards.TryGetValue(state.CardId, out var card))
            {
                continue;
            }

            if (deckId is not null && card.DeckId != deckId)
            {
                continue;
            }

            result.Add(ToDomain(card, state));
        }

        return result;
    }

    private async Task<Dictionary<int, CardTable>> LoadCardsByIdAsync(IReadOnlyList<int> ids)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var rows = await QueryByIdsAsync<CardTable>("cards", "Id", ids);
        return rows.ToDictionary(row => row.Id);
    }

    private async Task<Dictionary<int, ReviewStateTable>> LoadStatesByCardIdAsync(IReadOnlyList<int> cardIds)
    {
        if (cardIds.Count == 0)
        {
            return [];
        }

        var rows = await QueryByIdsAsync<ReviewStateTable>("review_states", "CardId", cardIds);
        return rows.GroupBy(row => row.CardId).ToDictionary(group => group.Key, group => group.First());
    }

    private Task<List<T>> QueryByIdsAsync<T>(string table, string column, IReadOnlyList<int> ids)
        where T : new()
    {
        var placeholders = string.Join(",", ids.Select(_ => "?"));
        return _db.QueryAsync<T>(
            $"SELECT * FROM {table} WHERE {column} IN ({placeholders})",
            ids.Cast<object>().ToArray());
    }

    public async Task SaveReviewResultAsync(Card card, ReviewRating rating, CancellationToken cancellationToken = default)
    {
        var stateRow = await _db.Table<ReviewStateTable>().FirstOrDefaultAsync(s => s.CardId == card.Id)
            ?? throw new InvalidOperationException("Состояние повторения карточки не найдено.");

        stateRow.Repetition = card.ReviewState.Repetition;
        stateRow.EaseFactor = card.ReviewState.EaseFactor;
        stateRow.IntervalDays = card.ReviewState.IntervalDays;
        stateRow.NextReviewDateUtc = card.ReviewState.NextReviewDateUtc;

        await _db.UpdateAsync(stateRow);

        await _db.InsertAsync(new ReviewLogTable
        {
            CardId = card.Id,
            Rating = (int)rating,
            ReviewedAtUtc = DateTime.UtcNow,
            IntervalDaysAfter = card.ReviewState.IntervalDays,
            EaseFactorAfter = card.ReviewState.EaseFactor
        });
    }

    private static Card ToDomain(CardTable row, ReviewStateTable? state) => new()
    {
        Id = row.Id,
        DeckId = row.DeckId,
        Question = row.Question,
        Answer = row.Answer,
        CreatedAtUtc = row.CreatedAtUtc,
        ReviewState = state is null
            ? new ReviewState { CardId = row.Id }
            : new ReviewState
            {
                Id = state.Id,
                CardId = state.CardId,
                Repetition = state.Repetition,
                EaseFactor = state.EaseFactor,
                IntervalDays = state.IntervalDays,
                NextReviewDateUtc = state.NextReviewDateUtc
            }
    };

    public async Task UpdateAsync(
    Card card,
    CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(card);

        if (string.IsNullOrWhiteSpace(card.Question))
        {
            throw new ArgumentException(
                "Вопрос карточки не может быть пустым.",
                nameof(card));
        }

        if (string.IsNullOrWhiteSpace(card.Answer))
        {
            throw new ArgumentException(
                "Ответ карточки не может быть пустым.",
                nameof(card));
        }

        var row = await _db.FindAsync<CardTable>(card.Id)
            ?? throw new InvalidOperationException("Карточка не найдена.");

        row.Question = card.Question.Trim();
        row.Answer = card.Answer.Trim();

        await _db.UpdateAsync(row);
    }

    public async Task DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await _db.RunInTransactionAsync(connection =>
        {
            connection.Execute(
                "DELETE FROM review_logs WHERE CardId = ?",
                id);

            connection.Execute(
                "DELETE FROM review_states WHERE CardId = ?",
                id);

            connection.Delete<CardTable>(id);
        });
    }
}
