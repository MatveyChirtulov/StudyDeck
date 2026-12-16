using StudyDeck.Generation;

namespace StudyDeck.Services;

/// <summary>Копирует модель из пакета приложения в папку, откуда её читает ONNX.</summary>
public static class LocalModelFiles
{
    public static async Task EnsureAsync()
    {
        var directory = Path.Combine(FileSystem.AppDataDirectory, "models");
        Directory.CreateDirectory(directory);
        await CopyAsync("Models/rubert-tiny2-int8.onnx", Path.Combine(directory, LocalModel.FileName));
        await CopyAsync("Models/vocab.txt", Path.Combine(directory, LocalModel.VocabName));
        LocalModel.DirectoryPath = directory;
    }

    private static async Task CopyAsync(string packagePath, string destination)
    {
        if (File.Exists(destination) && new FileInfo(destination).Length > 0)
        {
            return;
        }

        await using var source = await FileSystem.OpenAppPackageFileAsync(packagePath);
        await using var target = File.Create(destination);
        await source.CopyToAsync(target);
    }
}
