using StudyDeck.Data;
using StudyDeck.Generation;
using StudyDeck.Interfaces;
using StudyDeck.Scheduling;
using StudyDeck.Services;
using StudyDeck.ViewModels;
using StudyDeck.Views;

namespace StudyDeck;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton(_ =>
        {
            var databasePath = Path.Combine(FileSystem.AppDataDirectory, "studydeck.db3");
            return new StudyDeckDatabase(databasePath);
        });
        builder.Services.AddSingleton<IDeckRepository, DeckRepository>();
        builder.Services.AddSingleton<ICardRepository, CardRepository>();
        builder.Services.AddSingleton<IScheduler, Sm2Scheduler>();
        builder.Services.AddSingleton<IDocumentParser, DocumentTextParser>();
        builder.Services.AddSingleton<IQuestionGenerator, ClozeQuestionGenerator>();
        builder.Services.AddSingleton<ImportService>();
        builder.Services.AddSingleton<ImportSession>();
        builder.Services.AddSingleton<DeckService>();
        builder.Services.AddSingleton<CardService>();

        builder.Services.AddTransient<DecksViewModel>();
        builder.Services.AddTransient<CardsViewModel>();
        builder.Services.AddTransient<ReviewViewModel>();
        builder.Services.AddTransient<CandidatesViewModel>();

        builder.Services.AddTransient<DecksPage>();
        builder.Services.AddTransient<CardsPage>();
        builder.Services.AddTransient<ReviewPage>();
        builder.Services.AddTransient<CandidatesPage>();

        return builder.Build();
    }
}
