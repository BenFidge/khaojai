using KhaoJai.Core;
using Microsoft.Data.Sqlite;

namespace KhaoJai.Infrastructure;

public enum BuildError { Order, Timing, Particle, Other }
public record BuildAttempt(Guid Id, DateTimeOffset Time, bool Assisted, BuildError? Error, Grade? Rating);

public record BuildProgress(Memory? Schedule, IReadOnlyList<BuildAttempt> Attempts)
{
    public bool Independent
    {
        get
        {
            var streak = Attempts.TakeWhile(a=>a.Error == null).Where(a=>!a.Assisted).ToArray();
            return streak.Length >= 3 && streak[0].Time.UtcDateTime.Date != streak[^1].Time.UtcDateTime.Date;
        }
    }

    public BuildError? Focus => Attempts.Take(8).Where(a=>a.Error is BuildError.Order or BuildError.Timing or BuildError.Particle)
        .GroupBy(a=>a.Error).OrderByDescending(g=>g.Count()).FirstOrDefault(g=>g.Count() >= 2)?.Key;
}

public sealed partial class StudyHistory
{
    private static BuildProgress ReadBuild(SqliteCommand cmd)
    {
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS BuildEvidence(
                event TEXT PRIMARY KEY REFERENCES Attempts(event) ON DELETE CASCADE,
                assisted INTEGER NOT NULL, mistake INTEGER);
            """;
        cmd.ExecuteNonQuery();
        cmd.CommandText = """
            SELECT stability,difficulty,last,due,a.event,a.time,b.assisted,b.mistake,a.grade
            FROM Cards c JOIN Attempts a ON c.id=a.card JOIN BuildEvidence b ON a.event=b.event
            WHERE learner='local.build' ORDER BY a.rowid DESC
            """;
        using var r = cmd.ExecuteReader();
        Memory? schedule = null;
        List<BuildAttempt> attempts = [];
        while (r.Read())
        {
            if (schedule == null && !r.IsDBNull(0))
                schedule = new(r.GetDouble(0),r.GetDouble(1),DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(2)),
                    DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(3)));
            attempts.Add(new(Guid.Parse(r.GetString(4)),DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(5)),
                r.GetBoolean(6),r.IsDBNull(7) ? null : (BuildError)r.GetInt32(7),r.IsDBNull(8) ? null : (Grade)r.GetInt32(8)));
        }
        return new(schedule,attempts);
    }

    public Task<BuildProgress> ConstructionProgress(CancellationToken token) => Run(ReadBuild,token);

    public Task<bool> SaveBuild(BuildProgress snapshot, BuildAttempt attempt, CancellationToken token) => Run(cmd =>
    {
        var current = ReadBuild(cmd);
        if (attempt.Id == Guid.Empty || current.Attempts.FirstOrDefault()?.Id != snapshot.Attempts.FirstOrDefault()?.Id ||
            current.Attempts.Any(a=>a.Id == attempt.Id)) return false;
        if (attempt.Rating is { } grade)
        {
            if (attempt.Assisted || current.Schedule?.Due > attempt.Time ||
                grade != (attempt.Error == null ? Grade.Good : Grade.Again)) return false;
            var next = Review.Schedule(current.Schedule,grade,attempt.Time);
            cmd.CommandText = """
                INSERT INTO Cards(learner,en,th,state,stability,difficulty,last,due)
                VALUES('local.build','invitation','',1,$s,$d,$now,$due)
                ON CONFLICT(learner,en,th) DO UPDATE SET stability=$s,difficulty=$d,last=$now,due=$due
                """;
            cmd.Parameters.AddWithValue("$s",next.Stability);
            cmd.Parameters.AddWithValue("$d",next.Difficulty);
            cmd.Parameters.AddWithValue("$due",next.Due.ToUnixTimeMilliseconds());
        }
        else cmd.CommandText = "INSERT OR IGNORE INTO Cards(learner,en,th,state) VALUES('local.build','invitation','',1)";
        cmd.Parameters.AddWithValue("$now",attempt.Time.ToUnixTimeMilliseconds());
        cmd.ExecuteNonQuery();
        cmd.CommandText = """
            INSERT INTO Attempts SELECT $event,id,$now,$grade FROM Cards WHERE learner='local.build';
            INSERT INTO BuildEvidence VALUES($event,$help,$error);
            """;
        cmd.Parameters.AddWithValue("$event",attempt.Id.ToString());
        cmd.Parameters.AddWithValue("$grade",(object?)attempt.Rating ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$help",attempt.Assisted);
        cmd.Parameters.AddWithValue("$error",(object?)attempt.Error ?? DBNull.Value);
        cmd.ExecuteNonQuery();
        return true;
    },token);
}
