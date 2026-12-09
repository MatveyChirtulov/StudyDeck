using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyDeck.Domain;
using StudyDeck.Services;

namespace StudyDeck.ViewModels;

[QueryProperty(nameof(DeckId), "DeckId")]
public partial class CardsViewModel : ObservableObject
{
    private readonly CardService _cardService;

    public CardsViewModel(CardService cardService)
    {
        _cardService = cardService;
    }

    public ObservableCollection<Card> Cards { get; } = new();

    [ObservableProperty]
    private int deckId;

    [ObservableProperty]
    private string newQuestion = string.Empty;

    [ObservableProperty]
    private string newAnswer = string.Empty;

    [ObservableProperty]
    private string? statusMessage;

    [RelayCommand]
    public async Task LoadAsync()
    {
        Cards.Clear();
        foreach (var card in await _cardService.GetByDeckAsync(DeckId))
        {
            Cards.Add(card);
        }
    }

    [RelayCommand]
    private async Task CreateCardAsync()
    {
        var result = await _cardService.CreateAsync(DeckId, NewQuestion, NewAnswer);

        if (!result.IsValid)
        {
            StatusMessage = result.Error;
            return;
        }

        NewQuestion = string.Empty;
        NewAnswer = string.Empty;
        StatusMessage = null;
        await LoadAsync();
    }
}
