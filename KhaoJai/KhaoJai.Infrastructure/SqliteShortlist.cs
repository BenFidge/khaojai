using KhaoJai.Core;
using Microsoft.Data.Sqlite;

namespace KhaoJai.Infrastructure;

// One singleton per app. The database contains only explicit links to public fixtures.
public sealed class SqliteShortlist(string path, Action? prepareDirectory = null) : IShortlist
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = path, ForeignKeys = true, Pooling = false
    }.ToString();

    public Task<bool> ContainsAsync(string id, CancellationToken cancellation) =>
        ExecuteAsync(id, "SELECT EXISTS(SELECT 1 FROM Shortlist WHERE Id = $id)", cancellation);

    public Task SetAsync(string id, bool included, CancellationToken cancellation) =>
        ExecuteAsync(id, included ? "INSERT OR IGNORE INTO Shortlist VALUES ($id)" :
            "DELETE FROM Shortlist WHERE Id = $id", cancellation);

    private async Task<bool> ExecuteAsync(string id, string sql, CancellationToken cancellation)
    {
        if (id != Lesson.Id) throw new ArgumentException("Unknown lesson.", nameof(id));
        await gate.WaitAsync(cancellation).ConfigureAwait(false);
        try
        {
            // SQLite runs synchronously. Keep disk access off the UI thread.
            return await Task.Run(() =>
            {
                prepareDirectory?.Invoke();
                using var db = new SqliteConnection(connectionString);
                db.Open();
                using var transaction = db.BeginTransaction();
                using var command = db.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "PRAGMA user_version";
                switch ((long)command.ExecuteScalar()!)
                {
                    case 0:
                        command.CommandText = "CREATE TABLE Shortlist (Id TEXT PRIMARY KEY NOT NULL); PRAGMA user_version=1;";
                        command.ExecuteNonQuery();
                        break;
                    case 1: break;
                    default: throw new InvalidDataException("Unsupported shortlist version.");
                }
                command.CommandText = sql;
                command.Parameters.AddWithValue("$id", id);
                bool result = command.ExecuteScalar() is 1L;
                cancellation.ThrowIfCancellationRequested();
                transaction.Commit();
                return result;
            }, cancellation).ConfigureAwait(false);
        }
        finally { gate.Release(); }
    }
}

