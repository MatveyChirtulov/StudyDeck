using StudyDeck.Data;
using StudyDeck.Scheduling;
using StudyDeck.Services;

namespace StudyDeck.Tests;

/// <summary>Спецификации UT-01…UT-06 из отчёта по лабораторной № 5.</summary>
public class StorageTests : IAsyncLifetime
{
    private readonly string _path = Path.Combine(
        Path.GetTempPath(),
        "studydeck-tests",
        Guid.NewGuid().ToString("N") + ".db3");

    private StudyDeckDatabase _database = null!;
    private DeckRepository _decks = null!;
    private CardRepository _cards = null!;
    private DeckService _deckService = null!;
    private CardService _cardService = null!;

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        _database = new StudyDeckDatabase(_path);
        await _database.InitializeAsync();
        _decks = new DeckRepository(_database);
        _cards = new CardRepository(_database);
        _deckService = new DeckService(_decks);
        _cardService = new CardService(_cards, new Sm2Scheduler());
    }

    public async Task DisposeAsync()
    {
        try
        {
            await _database.CloseAsync();
        }
        catch (ObjectDisposedException)
        {
        }

        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    [Fact]
    public async Task UT01_CreateDeck_IsReturnedOnSecondRead()
    {
        var created = await _deckService.CreateAsync("Биология");

        Assert.True(created.IsValid);
        var first = await _decks.GetAllAsync();
        var second = await _decks.GetAllAsync();

        Assert.Single(first);
        Assert.Equal("Биология", first[0].Name);
        Assert.Equal(first[0].Id, second[0].Id);
        Assert.Equal(first[0].Name, second[0].Name);
    }

    [Fact]
    public async Task UT02_EmptyDeckName_DoesNotCreateDeck()
    {
        var result = await _deckService.CreateAsync("   ");

        Assert.False(result.IsValid);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
        Assert.Empty(await _decks.GetAllAsync());
    }

    [Fact]
    public async Task UT03_CreateCard_StoresNewReviewStateDueToday()
    {
        var deck = await _decks.CreateAsync("Биология");
        var result = await _cardService.CreateAsync(deck.Id, "Митоз", "Деление клетки");

        Assert.True(result.IsValid);
        var cards = await _cards.GetByDeckAsync(deck.Id);

        Assert.Single(cards);
        Assert.Equal("Митоз", cards[0].Question);
        Assert.Equal("Деление клетки", cards[0].Answer);
        Assert.Equal(0, cards[0].ReviewState.Repetition);
        Assert.Equal(2.5, cards[0].ReviewState.EaseFactor, precision: 2);
        Assert.Equal(0, cards[0].ReviewState.IntervalDays);
        Assert.Equal(DateTime.UtcNow.Date, cards[0].ReviewState.NextReviewDateUtc.Date);
    }

    [Fact]
    public async Task UT04_EmptyCardText_DoesNotCreateCard()
    {
        var deck = await _decks.CreateAsync("Биология");
        await _cardService.CreateAsync(deck.Id, "Вопрос", "Ответ");

        var emptyQuestion = await _cardService.CreateAsync(deck.Id, "  ", "Ответ");
        var emptyAnswer = await _cardService.CreateAsync(deck.Id, "Вопрос", "");
        var cards = await _cards.GetByDeckAsync(deck.Id);

        Assert.False(emptyQuestion.IsValid);
        Assert.False(emptyAnswer.IsValid);
        Assert.Single(cards);
        Assert.Equal("Вопрос", cards[0].Question);
        Assert.Equal("Ответ", cards[0].Answer);
    }

    [Fact]
    public async Task UT05_DueSelection_IncludesYesterdayAndTodayOnly()
    {
        var deck = await _decks.CreateAsync("Биология");
        var today = new DateTime(2026, 12, 9);
        var yesterdayCard = await _cards.CreateAsync(deck.Id, "Вчера", "1");
        var todayCard = await _cards.CreateAsync(deck.Id, "Сегодня", "2");
        var tomorrowCard = await _cards.CreateAsync(deck.Id, "Завтра", "3");

        await SetDueDate(yesterdayCard.Id, today.AddDays(-1));
        await SetDueDate(todayCard.Id, today);
        await SetDueDate(tomorrowCard.Id, today.AddDays(1));

        var due = await _cards.GetDueAsync(today);
        var ids = due.Select(card => card.Id).ToHashSet();

        Assert.Contains(yesterdayCard.Id, ids);
        Assert.Contains(todayCard.Id, ids);
        Assert.DoesNotContain(tomorrowCard.Id, ids);
    }

    [Fact]
    public async Task UT06_ReopenDatabase_RestoresDeckCardAndReviewState()
    {
        var deck = await _decks.CreateAsync("Биология");
        var card = await _cards.CreateAsync(deck.Id, "Митоз", "Деление клетки");
        var due = new DateTime(2026, 12, 20);

        var stateRow = await _database.Connection
            .Table<ReviewStateTable>()
            .FirstAsync(state => state.CardId == card.Id);
        stateRow.Repetition = 2;
        stateRow.EaseFactor = 2.1;
        stateRow.IntervalDays = 6;
        stateRow.NextReviewDateUtc = due;
        await _database.Connection.UpdateAsync(stateRow);
        await _database.CloseAsync();

        var reopened = new StudyDeckDatabase(_path);
        await reopened.InitializeAsync();
        var decks = new DeckRepository(reopened);
        var cards = new CardRepository(reopened);

        var loadedDeck = Assert.Single(await decks.GetAllAsync());
        var loadedCard = await cards.GetByIdAsync(card.Id);

        Assert.Equal("Биология", loadedDeck.Name);
        Assert.NotNull(loadedCard);
        Assert.Equal(deck.Id, loadedCard.DeckId);
        Assert.Equal("Митоз", loadedCard.Question);
        Assert.Equal("Деление клетки", loadedCard.Answer);
        Assert.Equal(2, loadedCard.ReviewState.Repetition);
        Assert.Equal(2.1, loadedCard.ReviewState.EaseFactor, precision: 2);
        Assert.Equal(6, loadedCard.ReviewState.IntervalDays);
        Assert.Equal(due.Date, loadedCard.ReviewState.NextReviewDateUtc.Date);

        _database = reopened;
    }

    [Fact]
    public async Task DeleteDeck_RemovesItsCardsAndReviewState()
    {
        var deck = await _decks.CreateAsync("Биология");
        var other = await _decks.CreateAsync("Химия");
        var created = await _cardService.CreateAsync(deck.Id, "Митоз", "Деление клетки");
        await _cardService.CreateAsync(other.Id, "Кислота", "Вещество");
        Assert.True(created.IsValid);

        var card = Assert.Single(await _cards.GetByDeckAsync(deck.Id));
        var deleted = await _deckService.DeleteAsync(deck.Id);

        Assert.True(deleted.IsValid);
        Assert.Null(await _decks.GetByIdAsync(deck.Id));
        Assert.Null(await _cards.GetByIdAsync(card.Id));
        Assert.Empty(await _cards.GetByDeckAsync(deck.Id));
        var remaining = Assert.Single(await _decks.GetAllAsync());
        Assert.Equal(other.Id, remaining.Id);
        Assert.Single(await _cards.GetByDeckAsync(other.Id));
    }

    private async Task SetDueDate(int cardId, DateTime dueDate)
    {
        var stateRow = await _database.Connection
            .Table<ReviewStateTable>()
            .FirstAsync(state => state.CardId == cardId);
        stateRow.NextReviewDateUtc = dueDate;
        await _database.Connection.UpdateAsync(stateRow);
    }
}
