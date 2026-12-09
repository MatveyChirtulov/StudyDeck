using Microsoft.Maui.Storage;
using SQLite;

namespace StudyDeck.Data;

public class StudyDeckDatabase
{
    private readonly SQLiteAsyncConnection _connection;

    public StudyDeckDatabase()
    {
        var databasePath = Path.Combine(
            FileSystem.AppDataDirectory,
            "studydeck.db3");

        _connection = new SQLiteAsyncConnection(databasePath);
    }

    public SQLiteAsyncConnection Connection => _connection;

    public async Task InitializeAsync()
    {
        await _connection.CreateTableAsync<DeckTable>();
        await _connection.CreateTableAsync<CardTable>();
        await _connection.CreateTableAsync<ReviewStateTable>();
        await _connection.CreateTableAsync<ReviewLogTable>();
    }
}