using Microsoft.Data.Sqlite;

namespace HttpClientWrapper.Workflow;

public sealed class CodeTracker : IDisposable
{
    private readonly SqliteConnection _connection;

    public CodeTracker(string dbPath)
    {
        _connection = new SqliteConnection($"Data Source={dbPath}");
        _connection.Open();
        EnsureTable();
    }

    private void EnsureTable()
    {
        using SqliteCommand cmd = _connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS claimed_codes (
                game TEXT NOT NULL,
                code TEXT NOT NULL,
                claimed_at TEXT NOT NULL,
                PRIMARY KEY (game, code)
            )
            """;
        cmd.ExecuteNonQuery();
    }

    public async Task<bool> IsClaimedAsync(string game, string code)
    {
        using SqliteCommand cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM claimed_codes WHERE game = @game AND code = @code";
        cmd.Parameters.AddWithValue("@game", game);
        cmd.Parameters.AddWithValue("@code", code);
        object? result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt64(result) > 0;
    }

    public async Task MarkClaimedAsync(string game, string code)
    {
        using SqliteCommand cmd = _connection.CreateCommand();
        cmd.CommandText =
            "INSERT OR IGNORE INTO claimed_codes (game, code, claimed_at) VALUES (@game, @code, @claimedAt)";
        cmd.Parameters.AddWithValue("@game", game);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@claimedAt", DateTime.UtcNow.ToString("O"));
        await cmd.ExecuteNonQueryAsync();
    }

    public void Dispose() => _connection.Dispose();
}
