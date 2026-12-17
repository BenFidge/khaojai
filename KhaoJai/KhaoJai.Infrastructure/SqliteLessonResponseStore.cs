using KhaoJai.Core;
using Microsoft.Data.Sqlite;

namespace KhaoJai.Infrastructure;

// Separate disposable database. Clearing this file's rows cannot affect study history.
public sealed class SqliteLessonResponseStore(string path, Action? prepareDirectory = null) : ILessonResponseStore
{
    public const int Capacity = 256;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly string connection = new SqliteConnectionStringBuilder
    {
        DataSource = path, Pooling = false
    }.ToString();

    public Task<string?> ReadAsync(string key, DateTimeOffset now, CancellationToken token) =>
        ExecuteAsync(now, command =>
        {
            command.CommandText = "SELECT Content FROM Lessons WHERE Digest = $key";
            command.Parameters.AddWithValue("$key", key);
            return command.ExecuteScalar() as string;
        }, token);

    public async Task WriteAsync(string key, string content, DateTimeOffset now, DateTimeOffset expires, CancellationToken token)
    {
        try
        {
            await ExecuteAsync(now, command =>
            {
                command.CommandText = """
                    INSERT OR REPLACE INTO Lessons (Digest, Content, Expires) VALUES ($key, $content, $expiry);
                    DELETE FROM Lessons WHERE rowid IN
                        (SELECT rowid FROM Lessons ORDER BY rowid DESC LIMIT -1 OFFSET $capacity);
                    """;
                command.Parameters.AddWithValue("$key", key);
                command.Parameters.AddWithValue("$content", content);
                command.Parameters.AddWithValue("$expiry", expires.UtcTicks);
                command.Parameters.AddWithValue("$capacity", Capacity);
                command.ExecuteNonQuery();
                return null;
            }, token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is SqliteException or IOException or UnauthorizedAccessException)
        {
            // The provider has already answered. Return that result even if the disk is full.
            token.ThrowIfCancellationRequested();
        }
    }

    public Task RemoveAsync(string key, CancellationToken token) =>
        ExecuteAsync(null, command =>
        {
            command.CommandText = "DELETE FROM Lessons WHERE Digest = $key";
            command.Parameters.AddWithValue("$key", key);
            command.ExecuteNonQuery();
            return null;
        }, token);

    public Task ClearAsync(CancellationToken token) =>
        ExecuteAsync(null, command =>
        {
            command.CommandText = "DELETE FROM Lessons";
            command.ExecuteNonQuery();
            return null;
        }, token);

    private async Task<string?> ExecuteAsync(DateTimeOffset? now, Func<SqliteCommand,string?> operation, CancellationToken token)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                prepareDirectory?.Invoke();
                using var db = new SqliteConnection(connection);
                db.Open();
                using var command = db.CreateCommand();
                command.CommandText = "PRAGMA secure_delete=ON";
                command.ExecuteNonQuery();
                using var transaction = db.BeginTransaction();
                command.Transaction = transaction;
                command.CommandText = "PRAGMA user_version";
                switch ((long)command.ExecuteScalar()!)
                {
                    case 0:
                        command.CommandText = """
                            CREATE TABLE Lessons (Digest TEXT PRIMARY KEY NOT NULL, Content TEXT NOT NULL, Expires INTEGER NOT NULL);
                            PRAGMA user_version=1;
                            """;
                        command.ExecuteNonQuery();
                        break;
                    case 1: break;
                    default: throw new InvalidDataException("Unsupported lesson cache version.");
                }
                if (now.HasValue)
                {
                    command.CommandText = "DELETE FROM Lessons WHERE Expires <= $now";
                    command.Parameters.AddWithValue("$now", now.Value.UtcTicks);
                    command.ExecuteNonQuery();
                    command.Parameters.Clear();
                }
                var result = operation(command);
                token.ThrowIfCancellationRequested();
                transaction.Commit();
                return result;
            }, token).ConfigureAwait(false);
        }
        finally { gate.Release(); }
    }
}
