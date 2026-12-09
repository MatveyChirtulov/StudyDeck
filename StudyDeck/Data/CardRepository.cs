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
        var result = new List<Card>();

        foreach (var row in cards)
        {
            var state = await _db.Table<ReviewStateTable>().FirstOrDefaultAsync(s => s.CardId == row.Id);
            result.Add(ToDomain(row, state));
        }

        return result;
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

        var result = new List<Card>();

        foreach (var state in states)
        {
            var card = await _db.FindAsync<CardTable>(state.CardId);
            if (card is not null)
            {
                result.Add(ToDomain(card, state));
            }
        }

        return result;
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
