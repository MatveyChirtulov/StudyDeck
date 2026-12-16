using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyDeck.Domain;
using StudyDeck.Services;
using StudyDeck.Views;

namespace StudyDeck.ViewModels;

[QueryProperty(nameof(DeckId), "DeckId")]
public partial class CardsViewModel : ObservableObject
{
    private readonly CardService _cardService;
    private readonly ImportService _importService;
    private readonly ImportSession _importSession;

    public CardsViewModel(CardService cardService, ImportService importService, ImportSession importSession)
    {
        _cardService = cardService;
        _importService = importService;
        _importSession = importSession;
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

    [ObservableProperty]
    private bool isChoosingImport;

    public string EditorTitle => "Новая карточка";

    [RelayCommand]
    public async Task LoadAsync()
    {
        Cards.Clear();
        var now = DateTime.UtcNow;
        foreach (var card in await _cardService.GetByDeckAsync(DeckId))
        {
            card.DueLabel = ReviewSession.DescribeAppearance(card.ReviewState.NextReviewDateUtc, now);
            Cards.Add(card);
        }
    }

    [RelayCommand]
    private void BeginEdit(Card card)
    {
        if (card is null)
        {
            return;
        }

        foreach (var existing in Cards.ToList())
        {
            if (!existing.IsInlineEditing || existing.Id == card.Id)
            {
                continue;
            }

            existing.IsInlineEditing = false;
            existing.ShowReadOnly = true;
            Refresh(existing);
        }

        card.DraftQuestion = card.Question;
        card.DraftAnswer = card.Answer;
        card.IsInlineEditing = true;
        card.ShowReadOnly = false;
        StatusMessage = null;
        Refresh(card);
    }

    [RelayCommand]
    private void CancelInline(Card card)
    {
        if (card is null)
        {
            return;
        }

        card.IsInlineEditing = false;
        card.ShowReadOnly = true;
        Refresh(card);
    }

    [RelayCommand]
    private async Task SaveCardAsync()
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

    [RelayCommand]
    private async Task SaveInlineAsync(Card card)
    {
        if (card is null)
        {
            return;
        }

        var result = await _cardService.UpdateAsync(card.Id, card.DraftQuestion, card.DraftAnswer);
        if (!result.IsValid)
        {
            StatusMessage = result.Error;
            return;
        }

        StatusMessage = null;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteCardAsync(Card card)
    {
        if (card is null)
        {
            return;
        }

        var agreed = await Shell.Current.DisplayAlert(
            "Удалить карточку",
            $"Удалить «{card.Question}»?",
            "Удалить",
            "Отмена");

        if (!agreed)
        {
            return;
        }

        await _cardService.DeleteAsync(card.Id);
        await LoadAsync();
    }

    private void Refresh(Card card)
    {
        var index = Cards.IndexOf(card);
        if (index < 0)
        {
            return;
        }

        Cards.RemoveAt(index);
        Cards.Insert(index, card);
    }

    [RelayCommand]
    private async Task PracticeAheadAsync()
    {
        var upcoming = await _cardService.GetUpcomingAsync(DateTime.UtcNow, DeckId);
        if (upcoming.Count == 0)
        {
            await Shell.Current.DisplayAlert(
                "Сверх нормы",
                "В этой колоде нет карточек с будущим сроком.",
                "OK");
            return;
        }

        await Shell.Current.GoToAsync($"{nameof(ReviewPage)}?Extra=true&DeckId={DeckId}");
    }

    [RelayCommand]
    private void BeginImport()
    {
        if (DeckId <= 0)
        {
            StatusMessage = "Сначала откройте колоду.";
            return;
        }

        IsChoosingImport = true;
    }

    [RelayCommand]
    private void CancelImportChoice() => IsChoosingImport = false;

    [RelayCommand]
    private Task ImportWithModelAsync() => ImportNotesAsync(useLocalModel: true);

    [RelayCommand]
    private Task ImportWithWordsAsync() => ImportNotesAsync(useLocalModel: false);

    private async Task ImportNotesAsync(bool useLocalModel)
    {
        IsChoosingImport = false;

        if (DeckId <= 0)
        {
            StatusMessage = "Сначала откройте колоду.";
            return;
        }

        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "txt или pdf",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.Android, ["text/plain", "application/pdf", "application/octet-stream"] },
                    { DevicePlatform.WinUI, [".txt", ".pdf"] }
                })
            });

            if (file is null)
            {
                return;
            }

            if (useLocalModel)
            {
                await LocalModelFiles.EnsureAsync();
            }

            await using var stream = await file.OpenReadAsync();
            var prepared = await _importService.PrepareAsync(stream, file.FileName, useLocalModel);
            if (!prepared.IsValid)
            {
                await Shell.Current.DisplayAlert("Импорт", prepared.Error, "OK");
                return;
            }

            _importSession.Set(DeckId, prepared.Drafts, prepared.ModelUsed, useLocalModel);
            await Shell.Current.GoToAsync(nameof(CandidatesPage));
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            await Shell.Current.DisplayAlert(
                "Импорт",
                "Не удалось прочитать файл. Карточки не созданы.",
                "OK");
        }
    }
}
