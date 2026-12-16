using StudyDeck.Views;

namespace StudyDeck;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(
            nameof(CardsPage),
            typeof(CardsPage));

        Routing.RegisterRoute(
            nameof(ReviewPage),
            typeof(ReviewPage));

        Routing.RegisterRoute(
            nameof(CandidatesPage),
            typeof(CandidatesPage));
    }
}