using StudyDeck.ViewModels;

namespace StudyDeck.Views;

public partial class CandidatesPage : ContentPage
{
    private readonly CandidatesViewModel _viewModel;

    public CandidatesPage(CandidatesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Load();
    }
}
