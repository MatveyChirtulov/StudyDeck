using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyDeck.Domain;
using StudyDeck.Services;
using StudyDeck.Views;

namespace StudyDeck.ViewModels;

public partial class DecksViewModel : ObservableObject
{
    private readonly DeckService _deckService;
    private readonly CardService _cardService;

    public DecksViewModel(DeckService deckService, CardService cardService)
    {
        _deckService = deckService;
        _cardService = cardService;
    }

    public ObservableCollection<Deck> Decks { get; } = new();

    [ObservableProperty]
    private string newDeckName = string.Empty;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private string dueTodayText = ReviewSession.FormatDueToday(0);

    [RelayCommand]
    public async Task LoadAsync()
    {
        Decks.Clear();
        foreach (var deck in await _deckService.GetAllAsync())
        {
            Decks.Add(deck);
        }

        var dueCount = await _cardService.CountDueAsync(DateTime.UtcNow);
        DueTodayText = ReviewSession.FormatDueToday(dueCount);
    }

    [RelayCommand]
    private async Task CreateDeckAsync()
    {
        var result = await _deckService.CreateAsync(NewDeckName);

        if (!result.IsValid)
        {
            StatusMessage = result.Error;
            return;
        }

        NewDeckName = string.Empty;
        StatusMessage = null;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task OpenDeckAsync(Deck deck)
    {
        if (deck is null)
        {
            StatusMessage = "Не удалось определить выбранную колоду.";
            return;
        }

        try
        {
            await Shell.Current.GoToAsync(
                nameof(CardsPage),
                new Dictionary<string, object>
                {
                    ["DeckId"] = deck.Id,
                    ["DeckName"] = deck.Name
                });
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Ошибка открытия колоды:\n{exception}");

            await Shell.Current.DisplayAlert(
                "Ошибка открытия колоды",
                exception.ToString(),
                "OK");
        }
    }

    [RelayCommand]
    private async Task StartReviewAsync()
    {
        var dueCount = await _cardService.CountDueAsync(DateTime.UtcNow);

        if (ReviewSession.IsBlocked(dueCount, out var message))
        {
            await Shell.Current.DisplayAlert("Повторение", message, "OK");
            return;
        }

        await Shell.Current.GoToAsync(nameof(ReviewPage));
    }

    [RelayCommand]
    private async Task StartExtraReviewAsync()
    {
        var upcoming = await _cardService.GetUpcomingAsync(DateTime.UtcNow, null);
        if (upcoming.Count == 0)
        {
            await Shell.Current.DisplayAlert(
                "Сверх нормы",
                "Нет карточек с будущим сроком. Все доступные уже в очереди на сегодня.",
                "OK");
            return;
        }

        await Shell.Current.GoToAsync($"{nameof(ReviewPage)}?Extra=true");
    }

    [RelayCommand]
    private async Task DeleteDeckAsync(Deck deck)
    {
        if (deck is null)
        {
            return;
        }

        var agreed = await Shell.Current.DisplayAlert(
            "Удалить колоду",
            $"Удалить «{deck.Name}» вместе со всеми карточками?",
            "Удалить",
            "Отмена");

        if (!agreed)
        {
            return;
        }

        var result = await _deckService.DeleteAsync(deck.Id);
        StatusMessage = result.IsValid ? null : result.Error;
        await LoadAsync();
    }
}
