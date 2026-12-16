using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudyDeck.Domain;
using StudyDeck.Services;

namespace StudyDeck.ViewModels;

public partial class CandidatesViewModel : ObservableObject
{
    private readonly CardService _cardService;
    private readonly ImportSession _session;

    public CandidatesViewModel(CardService cardService, ImportSession session)
    {
        _cardService = cardService;
        _session = session;
    }

    public ObservableCollection<CardCandidate> Drafts { get; } = new();

    [ObservableProperty]
    private string newQuestion = string.Empty;

    [ObservableProperty]
    private string newAnswer = string.Empty;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private string sourceCaption = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    private CardCandidate? editingDraft;

    public bool IsEditing => EditingDraft is not null;

    public string EditorTitle => IsEditing ? "Изменить карточку" : "Проверка карточек";

    public string SaveButtonText => IsEditing ? "Сохранить правку" : "Принять все";

    partial void OnEditingDraftChanged(CardCandidate? value)
    {
        OnPropertyChanged(nameof(EditorTitle));
        OnPropertyChanged(nameof(SaveButtonText));
    }

    [RelayCommand]
    public void Load()
    {
        Drafts.Clear();
        foreach (var draft in _session.Drafts)
        {
            Drafts.Add(draft);
        }

        SourceCaption = _session.ModelRequested
            ? _session.ModelUsed
                ? "Инструмент: модель rubert-tiny2."
                : "Инструмент: модель rubert-tiny2 не запустилась."
            : "Инструмент: по словам конспекта.";
        StatusMessage = Drafts.Count == 0
            ? "Карточек для проверки нет."
            : "В колоду попадают только принятые карточки.";
    }

    [RelayCommand]
    private void BeginEdit(CardCandidate draft)
    {
        if (draft is null)
        {
            return;
        }

        EditingDraft = draft;
        NewQuestion = draft.Question;
        NewAnswer = draft.Answer;
        StatusMessage = null;
    }

    [RelayCommand]
    private void CancelEdit()
    {
        EditingDraft = null;
        NewQuestion = string.Empty;
        NewAnswer = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (EditingDraft is null)
        {
            await AcceptAllAsync();
            return;
        }

        if (string.IsNullOrWhiteSpace(NewQuestion) || string.IsNullOrWhiteSpace(NewAnswer))
        {
            StatusMessage = "Вопрос и ответ не могут быть пустыми.";
            return;
        }

        EditingDraft.Question = NewQuestion.Trim();
        EditingDraft.Answer = NewAnswer.Trim();
        var index = Drafts.IndexOf(EditingDraft);
        if (index >= 0)
        {
            Drafts[index] = EditingDraft;
        }

        CancelEdit();
        StatusMessage = "Правка сохранена в списке. В колоду карточка ещё не записана.";
    }

    [RelayCommand]
    private void DeleteDraft(CardCandidate draft)
    {
        if (draft is null)
        {
            return;
        }

        Drafts.Remove(draft);
        _session.Drafts.Remove(draft);
        if (EditingDraft == draft)
        {
            CancelEdit();
        }

        StatusMessage = Drafts.Count == 0
            ? "Карточки не добавлены в колоду."
            : "Карточка убрана из проверки и не сохранена.";
    }

    [RelayCommand]
    private async Task AcceptDraftAsync(CardCandidate draft)
    {
        if (draft is null)
        {
            return;
        }

        if (!await SaveDraftAsync(draft))
        {
            return;
        }

        Drafts.Remove(draft);
        _session.Drafts.Remove(draft);
        if (EditingDraft == draft)
        {
            CancelEdit();
        }

        StatusMessage = Drafts.Count == 0
            ? "Карточка добавлена в колоду."
            : "Карточка добавлена в колоду. Остальные ещё ждут решения.";
    }

    private async Task AcceptAllAsync()
    {
        var pending = Drafts.ToList();
        var saved = 0;
        foreach (var draft in pending)
        {
            if (!await SaveDraftAsync(draft))
            {
                return;
            }

            Drafts.Remove(draft);
            _session.Drafts.Remove(draft);
            saved++;
        }

        CancelEdit();
        StatusMessage = saved == 0
            ? "Карточки не добавлены в колоду."
            : $"В колоду добавлено карточек: {saved}.";
    }

    private async Task<bool> SaveDraftAsync(CardCandidate draft)
    {
        var result = await _cardService.CreateAsync(_session.DeckId, draft.Question, draft.Answer);
        if (result.IsValid)
        {
            return true;
        }

        StatusMessage = result.Error;
        return false;
    }
}
