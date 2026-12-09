using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyDeck.Domain;
using StudyDeck.Services;

namespace StudyDeck.ViewModels;

public partial class ReviewViewModel : ObservableObject
{
    private readonly CardService _cardService;
    private IReadOnlyList<Card> _dueCards = Array.Empty<Card>();
    private int _position;

    public ReviewViewModel(CardService cardService)
    {
        _cardService = cardService;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCard))]
    [NotifyPropertyChangedFor(nameof(CanShowAnswer))]
    [NotifyPropertyChangedFor(nameof(IsRatingPanelVisible))]
    private Card? currentCard;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanShowAnswer))]
    [NotifyPropertyChangedFor(nameof(IsRatingPanelVisible))]
    private bool isAnswerVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanShowAnswer))]
    [NotifyPropertyChangedFor(nameof(IsRatingPanelVisible))]
    [NotifyPropertyChangedFor(nameof(IsSessionFinished))]
    private bool isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSessionFinished))]
    private bool isCompleted;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private string progressText = string.Empty;

    public bool HasCard => CurrentCard is not null;
    public bool CanShowAnswer => HasCard && !IsAnswerVisible && !IsBusy;
    public bool IsRatingPanelVisible => HasCard && IsAnswerVisible && !IsBusy;
    public bool IsSessionFinished => IsCompleted && !IsBusy;

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        IsCompleted = false;
        IsAnswerVisible = false;
        CurrentCard = null;
        StatusMessage = null;
        ProgressText = string.Empty;

        try
        {
            _dueCards = await _cardService.GetDueAsync(DateTime.UtcNow);
            _position = 0;
            CurrentCard = _dueCards.Count > 0 ? _dueCards[0] : null;
            if (CurrentCard is null)
            {
                StatusMessage = "На сегодня повторений нет.";
                IsCompleted = true;
            }
            else
            {
                UpdateProgress();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ShowAnswer()
    {
        if (HasCard && !IsBusy) IsAnswerVisible = true;
    }

    [RelayCommand]
    private async Task RateAsync(string ratingText)
    {
        if (!IsRatingPanelVisible || CurrentCard is null) return;
        if (!Enum.TryParse<ReviewRating>(ratingText, out var rating) ||
            !Enum.IsDefined(typeof(ReviewRating), rating)) return;

        IsBusy = true;
        StatusMessage = null;
        try
        {
            await _cardService.ReviewAsync(CurrentCard.Id, rating, DateTime.UtcNow);
            IsAnswerVisible = false;
            _position++;
            CurrentCard = _position < _dueCards.Count ? _dueCards[_position] : null;
            if (CurrentCard is null)
            {
                IsCompleted = true;
                ProgressText = $"Готово: {_dueCards.Count} из {_dueCards.Count}";
                StatusMessage = "Сессия завершена. Результаты сохранены.";
            }
            else
            {
                UpdateProgress();
            }
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            StatusMessage = "Не удалось сохранить оценку. Попробуйте ещё раз.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void UpdateProgress()
        => ProgressText = $"Карточка {_position + 1} из {_dueCards.Count}";
}
