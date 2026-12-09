using StudyDeck.ViewModels;

namespace StudyDeck.Views;

public partial class CardsPage : ContentPage
{
    private readonly CardsViewModel _viewModel;
    private bool _isLoading;

    public CardsPage(CardsViewModel viewModel)
    {
        InitializeComponent();

        BindingContext = _viewModel = viewModel;

        Appearing += OnPageAppearing;
    }

    private async void OnPageAppearing(
        object? sender,
        EventArgs e)
    {
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;

        try
        {
            if (_viewModel.DeckId <= 0)
            {
                await DisplayAlert(
                    "ќшибка параметров",
                    "Ёкран карточек открыт без идентификатора колоды.",
                    "OK");

                return;
            }

            await _viewModel.LoadAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(
                $"ќшибка загрузки карточек:\n{exception}");

            await DisplayAlert(
                "ќшибка загрузки карточек",
                exception.ToString(),
                "OK");
        }
        finally
        {
            _isLoading = false;
        }
    }
}