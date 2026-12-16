using StudyDeck.Domain;
using StudyDeck.Interfaces;

namespace StudyDeck.Services;

/// <summary>Правила создания и повторения карточек.</summary>
public class CardService
{
    private readonly ICardRepository _cards;
    private readonly IScheduler _scheduler;

    public CardService(ICardRepository cards, IScheduler scheduler)
    {
        _cards = cards;
        _scheduler = scheduler;
    }

    public async Task<ValidationResult> CreateAsync(int deckId, string question, string answer)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            return ValidationResult.Fail("Вопрос карточки не может быть пустым.");
        }

        if (string.IsNullOrWhiteSpace(answer))
        {
            return ValidationResult.Fail("Ответ карточки не может быть пустым.");
        }

        await _cards.CreateAsync(deckId, question.Trim(), answer.Trim());
        return ValidationResult.Success();
    }

    public async Task<ValidationResult> UpdateAsync(int cardId, string question, string answer)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            return ValidationResult.Fail("Вопрос карточки не может быть пустым.");
        }

        if (string.IsNullOrWhiteSpace(answer))
        {
            return ValidationResult.Fail("Ответ карточки не может быть пустым.");
        }

        var card = await _cards.GetByIdAsync(cardId);
        if (card is null)
        {
            return ValidationResult.Fail("Карточка не найдена.");
        }

        card.Question = question.Trim();
        card.Answer = answer.Trim();
        await _cards.UpdateAsync(card);
        return ValidationResult.Success();
    }

    public Task DeleteAsync(int cardId) => _cards.DeleteAsync(cardId);

    public Task<IReadOnlyList<Card>> GetByDeckAsync(int deckId) => _cards.GetByDeckAsync(deckId);

    public Task<IReadOnlyList<Card>> GetDueAsync(DateTime asOfDateUtc)
        => _cards.GetDueAsync(asOfDateUtc.Date);

    public Task<int> CountDueAsync(DateTime asOfDateUtc)
        => _cards.CountDueAsync(asOfDateUtc.Date);

    public Task<IReadOnlyList<Card>> GetUpcomingAsync(DateTime asOfDateUtc, int? deckId)
        => _cards.GetUpcomingAsync(asOfDateUtc.Date, deckId);

    public async Task<ReviewState> ReviewAsync(int cardId, ReviewRating rating, DateTime reviewDateUtc)
    {
        var card = await _cards.GetByIdAsync(cardId)
            ?? throw new InvalidOperationException("Карточка не найдена.");

        var nextState = _scheduler.Schedule(card.ReviewState, rating, reviewDateUtc);
        card.ReviewState = nextState;

        await _cards.SaveReviewResultAsync(card, rating);
        return nextState;
    }
}
