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
            await Task.Yield();

            if (_viewModel.DeckId <= 0)
            {
                await DisplayAlert(
                    "?????? ??????????",
                    "????? ???????? ?????? ??? ?????????????? ??????.",
                    "OK");

                return;
            }

            await _viewModel.LoadAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(
                $"?????? ???????? ????????:\n{exception}");

            await DisplayAlert(
                "?????? ???????? ????????",
                exception.ToString(),
                "OK");
        }
        finally
        {
            _isLoading = false;
        }
    }
}
