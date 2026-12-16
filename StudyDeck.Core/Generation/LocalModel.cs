namespace StudyDeck.Generation;

/// <summary>Где лежит локальная модель. На телефоне путь задаёт приложение после копирования из пакета.</summary>
public static class LocalModel
{
    public const string FileName = "rubert-tiny2-int8.onnx";
    public const string VocabName = "vocab.txt";

    public static string? DirectoryPath { get; set; }

    public static string? FindDirectory()
    {
        if (HasFiles(DirectoryPath))
        {
            return DirectoryPath;
        }

        var besideApp = Path.Combine(AppContext.BaseDirectory, "Models");
        return HasFiles(besideApp) ? besideApp : null;
    }

    private static bool HasFiles(string? directory)
        => directory is not null
           && File.Exists(Path.Combine(directory, FileName))
           && File.Exists(Path.Combine(directory, VocabName));
}
