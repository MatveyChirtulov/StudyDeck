using StudyDeck.Data;
using StudyDeck.ViewModels;

namespace StudyDeck.Views;

public partial class DecksPage : ContentPage
{
    private readonly DecksViewModel _viewModel;
    private readonly StudyDeckDatabase _database;

    public DecksPage(
        DecksViewModel viewModel,
        StudyDeckDatabase database)
    {
        InitializeComponent();

        _database = database;
        BindingContext = _viewModel = viewModel;

        Appearing += OnPageAppearing;
    }

    private async void OnPageAppearing(
        object? sender,
        EventArgs e)
    {
        try
        {
            await Task.Yield();
            await _database.InitializeAsync();
            await _viewModel.LoadAsync();
        }
        catch (Exception exception)
        {
            await DisplayAlert(
                "?????? ????????",
                exception.Message,
                "OK");
        }
    }
}
