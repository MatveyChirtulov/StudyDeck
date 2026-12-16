using System.ComponentModel;
using StudyDeck.ViewModels;

namespace StudyDeck.Views;

public partial class ReviewPage : ContentPage, IQueryAttributable
{
    private readonly ReviewViewModel _viewModel;
    private bool _loaded;
    private bool _loading;
    private bool _subscribed;

    public ReviewPage(ReviewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_subscribed)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _subscribed = true;
        }
        if (_loaded || _loading) return;
        _loading = true;
        try
        {
            await _viewModel.LoadAsync();
            _loaded = true;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            await DisplayAlert("Ошибка загрузки", exception.Message, "OK");
        }
        finally { _loading = false; }
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _viewModel.ExtraMode = query.TryGetValue("Extra", out var extra)
            && string.Equals(extra?.ToString(), "true", StringComparison.OrdinalIgnoreCase);
        _viewModel.DeckId = query.TryGetValue("DeckId", out var deck) && int.TryParse(deck?.ToString(), out var deckId)
            ? deckId
            : 0;
        _loaded = false;
    }

    protected override void OnDisappearing()
    {
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _subscribed = false;
        _loaded = false;
        RatingPanel.CancelAnimations();
        base.OnDisappearing();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ReviewViewModel.IsRatingPanelVisible)) return;
        Dispatcher.Dispatch(async () =>
        {
            RatingPanel.CancelAnimations();
            if (!_viewModel.IsRatingPanelVisible) return;
            RatingPanel.TranslationY = 220;
            await RatingPanel.TranslateTo(0, 0, 220, Easing.CubicOut);
        });
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        try { await Shell.Current.GoToAsync(".."); }
        catch (Exception exception)
        {
            await DisplayAlert("Ошибка перехода", exception.Message, "OK");
        }
    }
}
