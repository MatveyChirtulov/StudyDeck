using SQLite;

namespace StudyDeck.Data;

public class StudyDeckDatabase
{
    private readonly SQLiteAsyncConnection _connection;

    static StudyDeckDatabase()
    {
        SQLitePCL.Batteries_V2.Init();
    }

    public StudyDeckDatabase(string databasePath)
    {
        _connection = new SQLiteAsyncConnection(databasePath);
    }

    public SQLiteAsyncConnection Connection => _connection;

    private bool _initialized;

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _connection.CreateTableAsync<DeckTable>();
        await _connection.CreateTableAsync<CardTable>();
        await _connection.CreateTableAsync<ReviewStateTable>();
        await _connection.CreateTableAsync<ReviewLogTable>();
        _initialized = true;
    }

    public Task CloseAsync() => _connection.CloseAsync();
}
