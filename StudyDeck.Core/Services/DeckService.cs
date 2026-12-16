using StudyDeck.Domain;
using StudyDeck.Interfaces;

namespace StudyDeck.Services;

/// <summary>Правила работы с колодами.</summary>
public class DeckService
{
    private readonly IDeckRepository _decks;

    public DeckService(IDeckRepository decks) => _decks = decks;

    public async Task<ValidationResult> CreateAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ValidationResult.Fail("Название колоды не может быть пустым.");
        }

        await _decks.CreateAsync(name.Trim());
        return ValidationResult.Success();
    }

    public Task<IReadOnlyList<Deck>> GetAllAsync() => _decks.GetAllAsync();

    public async Task<ValidationResult> DeleteAsync(int id)
    {
        if (await _decks.GetByIdAsync(id) is null)
        {
            return ValidationResult.Fail("Колода не найдена.");
        }

        await _decks.DeleteAsync(id);
        return ValidationResult.Success();
    }
}
