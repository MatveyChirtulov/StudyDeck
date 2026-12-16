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
    [NotifyPropertyChangedFor(nameof(CanAdvance))]
    private Card? currentCard;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanShowAnswer))]
    [NotifyPropertyChangedFor(nameof(IsRatingPanelVisible))]
    [NotifyPropertyChangedFor(nameof(CanAdvance))]
    private bool isAnswerVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanShowAnswer))]
    [NotifyPropertyChangedFor(nameof(IsRatingPanelVisible))]
    [NotifyPropertyChangedFor(nameof(CanAdvance))]
    [NotifyPropertyChangedFor(nameof(IsSessionFinished))]
    private bool isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSessionFinished))]
    private bool isCompleted;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private string progressText = string.Empty;

    [ObservableProperty]
    private bool extraMode;

    [ObservableProperty]
    private int deckId;

    private string? _pickedChoice;

    [ObservableProperty]
    private string prompt = string.Empty;

    [ObservableProperty]
    private bool hasChoices;

    [ObservableProperty]
    private bool choicesLocked;

    [ObservableProperty]
    private string choice0 = string.Empty;

    [ObservableProperty]
    private string choice1 = string.Empty;

    [ObservableProperty]
    private string choice2 = string.Empty;

    [ObservableProperty]
    private string choice3 = string.Empty;

    [ObservableProperty]
    private bool hasChoice0;

    [ObservableProperty]
    private bool hasChoice1;

    [ObservableProperty]
    private bool hasChoice2;

    [ObservableProperty]
    private bool hasChoice3;

    [ObservableProperty]
    private Color choice0Background = IdleBackground;

    [ObservableProperty]
    private Color choice1Background = IdleBackground;

    [ObservableProperty]
    private Color choice2Background = IdleBackground;

    [ObservableProperty]
    private Color choice3Background = IdleBackground;

    [ObservableProperty]
    private Color choice0Text = IdleText;

    [ObservableProperty]
    private Color choice1Text = IdleText;

    [ObservableProperty]
    private Color choice2Text = IdleText;

    [ObservableProperty]
    private Color choice3Text = IdleText;

    private static readonly Color IdleBackground = Color.FromArgb("#D6E9DC");
    private static readonly Color IdleText = Color.FromArgb("#253D32");
    private static readonly Color CorrectBackground = Color.FromArgb("#B8F3D2");
    private static readonly Color CorrectText = Color.FromArgb("#1B5C38");
    private static readonly Color WrongBackground = Color.FromArgb("#F4D6D2");
    private static readonly Color WrongText = Color.FromArgb("#79382F");

    partial void OnCurrentCardChanged(Card? value)
    {
        _pickedChoice = null;
        ChoicesLocked = false;
        var split = ChoiceText.Split(value?.Question);
        Prompt = split.Prompt;
        var options = split.Options;
        HasChoices = options.Count > 0;
        Choice0 = OptionAt(options, 0);
        Choice1 = OptionAt(options, 1);
        Choice2 = OptionAt(options, 2);
        Choice3 = OptionAt(options, 3);
        HasChoice0 = options.Count > 0;
        HasChoice1 = options.Count > 1;
        HasChoice2 = options.Count > 2;
        HasChoice3 = options.Count > 3;
        PaintChoices();
    }

    partial void OnExtraModeChanged(bool value)
    {
        OnPropertyChanged(nameof(SessionHeading));
        OnPropertyChanged(nameof(SessionNote));
        OnPropertyChanged(nameof(FinishedTitle));
        OnPropertyChanged(nameof(FinishedDetail));
        OnPropertyChanged(nameof(IsRatingPanelVisible));
        OnPropertyChanged(nameof(CanAdvance));
    }

    public string SessionHeading => ExtraMode ? "Сверх нормы" : "В своём темпе";

    public string SessionNote => ExtraMode
        ? "Оценки нет: срок карточки не меняется."
        : string.Empty;

    public string FinishedTitle => ExtraMode ? "Дополнительное повторение закончено" : "На сегодня готово";

    public string FinishedDetail => ExtraMode
        ? "Сроки карточек не изменились."
        : "Хорошая работа. Можно сделать паузу.";

    public bool HasCard => CurrentCard is not null;
    public bool CanShowAnswer => HasCard && !IsAnswerVisible && !IsBusy;
    public bool IsRatingPanelVisible => !ExtraMode && HasCard && IsAnswerVisible && !IsBusy;
    public bool CanAdvance => ExtraMode && HasCard && IsAnswerVisible && !IsBusy;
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
            _dueCards = ExtraMode
                ? await _cardService.GetUpcomingAsync(DateTime.UtcNow, DeckId > 0 ? DeckId : null)
                : await _cardService.GetDueAsync(DateTime.UtcNow);
            _position = 0;
            CurrentCard = _dueCards.Count > 0 ? _dueCards[0] : null;
            if (CurrentCard is null)
            {
                StatusMessage = ExtraMode
                    ? "Нет карточек с будущим сроком. Все доступные уже в очереди на сегодня."
                    : ReviewSession.NoneDueMessage;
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
        if (!HasCard || IsBusy)
        {
            return;
        }

        if (HasChoices)
        {
            ChoicesLocked = true;
            PaintChoices();
        }

        IsAnswerVisible = true;
    }

    [RelayCommand]
    private void ChooseOption(string? option)
    {
        if (ChoicesLocked || string.IsNullOrWhiteSpace(option) || CurrentCard is null)
        {
            return;
        }

        _pickedChoice = option;
        ChoicesLocked = true;
        PaintChoices();
        IsAnswerVisible = true;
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
            MoveNext("Сессия завершена. Результаты сохранены.");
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

    [RelayCommand]
    private void Advance()
    {
        if (!CanAdvance)
        {
            return;
        }

        MoveNext("Дополнительное повторение закончено. Сроки не изменились.");
    }

    private void MoveNext(string finishedMessage)
    {
        IsAnswerVisible = false;
        _position++;
        CurrentCard = _position < _dueCards.Count ? _dueCards[_position] : null;
        if (CurrentCard is null)
        {
            IsCompleted = true;
            ProgressText = $"Готово: {_dueCards.Count} из {_dueCards.Count}";
            StatusMessage = finishedMessage;
            return;
        }

        UpdateProgress();
    }

    private void UpdateProgress()
        => ProgressText = $"Карточка {_position + 1} из {_dueCards.Count}";

    private static string OptionAt(IReadOnlyList<string> options, int index)
        => index < options.Count ? options[index] : string.Empty;

    private void PaintChoices()
    {
        var answer = CurrentCard?.Answer;
        PaintSlot(Choice0, answer, static (vm, background, text) =>
        {
            vm.Choice0Background = background;
            vm.Choice0Text = text;
        });
        PaintSlot(Choice1, answer, static (vm, background, text) =>
        {
            vm.Choice1Background = background;
            vm.Choice1Text = text;
        });
        PaintSlot(Choice2, answer, static (vm, background, text) =>
        {
            vm.Choice2Background = background;
            vm.Choice2Text = text;
        });
        PaintSlot(Choice3, answer, static (vm, background, text) =>
        {
            vm.Choice3Background = background;
            vm.Choice3Text = text;
        });
    }

    private void PaintSlot(string option, string? answer, Action<ReviewViewModel, Color, Color> apply)
    {
        if (!ChoicesLocked || string.IsNullOrEmpty(option))
        {
            apply(this, IdleBackground, IdleText);
            return;
        }

        var correct = option.Equals(answer, StringComparison.OrdinalIgnoreCase);
        var picked = option.Equals(_pickedChoice, StringComparison.Ordinal);
        if (correct)
        {
            apply(this, CorrectBackground, CorrectText);
        }
        else if (picked)
        {
            apply(this, WrongBackground, WrongText);
        }
        else
        {
            apply(this, IdleBackground, IdleText);
        }
    }
}
