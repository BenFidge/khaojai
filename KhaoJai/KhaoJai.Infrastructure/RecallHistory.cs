using KhaoJai.Core;
using Microsoft.Data.Sqlite;

namespace KhaoJai.Infrastructure;

public sealed partial class StudyHistory
{
    private const string RecallSchema = """
        CREATE TABLE RecallTrials(
            id TEXT PRIMARY KEY, thai TEXT NOT NULL, baseline INTEGER NOT NULL,
            delay INTEGER NOT NULL, exposed INTEGER NOT NULL DEFAULT 0,
            response INTEGER, meaning INTEGER, tone INTEGER, UNIQUE(thai,delay));
        PRAGMA user_version=3;
        """;

    public Task<List<RecallTrial>> Trials(CancellationToken token,DateTimeOffset now) => Run(cmd =>
    {
        Expire(cmd,now);
        cmd.CommandText = "SELECT id,thai,baseline,delay,exposed,response,meaning,tone FROM RecallTrials ORDER BY baseline+delay";
        using var r = cmd.ExecuteReader();
        List<RecallTrial> trials = [];
        while (r.Read())
            trials.Add(new(Guid.Parse(r.GetString(0)),r.GetString(1),DateOnly.FromDayNumber(r.GetInt32(2)),
                r.GetInt32(3),r.GetBoolean(4),r.IsDBNull(5)?null:(RecallResponse)r.GetInt32(5),
                r.IsDBNull(6)?null:(RecallOutcome)r.GetInt32(6),r.IsDBNull(7)?null:(RecallOutcome)r.GetInt32(7)));
        return trials;
    },token);

    private static void Expire(SqliteCommand cmd,DateTimeOffset now)
    {
        cmd.CommandText = "UPDATE RecallTrials SET response=$missed WHERE response IS NULL AND baseline+delay<$day";
        cmd.Parameters.AddWithValue("$missed",(int)RecallResponse.Missed);
        cmd.Parameters.AddWithValue("$day",RecallTrial.Day(now).DayNumber);
        cmd.ExecuteNonQuery();
        cmd.Parameters.Clear();
    }

    public Task ResetTrials(CancellationToken token) => Run(cmd =>
    {
        cmd.CommandText = "DELETE FROM RecallTrials";
        return cmd.ExecuteNonQuery();
    },token);

    // Explicit enrolment starts with an immediate meaning prompt. No legacy backfill.
    public Task<bool> PlanRecall(string thai,bool consent,DateTimeOffset now,CancellationToken token) => Run(cmd =>
    {
        if (!consent || !RecallTrial.Targets.Contains(thai)) return false;
        cmd.CommandText = "INSERT OR IGNORE INTO RecallTrials(id,thai,baseline,delay) VALUES($id,$thai,$day,0)";
        cmd.Parameters.AddWithValue("$id",Guid.NewGuid().ToString());
        cmd.Parameters.AddWithValue("$thai",thai);
        cmd.Parameters.AddWithValue("$day",RecallTrial.Day(now).DayNumber);
        return cmd.ExecuteNonQuery()==1;
    },token);

    private static void Exposure(SqliteCommand cmd,string thai)
    {
        cmd.Parameters.Clear();
        cmd.CommandText = "UPDATE RecallTrials SET exposed=1 WHERE response IS NULL AND instr($text,thai)>0";
        cmd.Parameters.AddWithValue("$text",thai);
        cmd.ExecuteNonQuery();
    }

    public Task Seen(string thai,CancellationToken token) => Run(cmd =>
    {
        Exposure(cmd,thai);
        return true;
    },token);

    public Task<bool> Respond(Guid id,RecallResponse response,bool exposed,DateTimeOffset now,CancellationToken token) => Run(cmd =>
    {
        if (!Enum.IsDefined(response) || response == RecallResponse.Missed) return false;
        Expire(cmd,now);
        cmd.CommandText = """
            UPDATE RecallTrials SET response=$answer,exposed=max(exposed,$seen)
            WHERE id=$id AND response IS NULL AND baseline+delay=$today
              AND NOT EXISTS(SELECT 1 FROM RecallTrials WHERE response IS NOT NULL AND baseline+delay>$today)
            RETURNING thai,delay
            """;
        cmd.Parameters.AddWithValue("$id",id.ToString());
        cmd.Parameters.AddWithValue("$today",RecallTrial.Day(now).DayNumber);
        cmd.Parameters.AddWithValue("$answer",(int)response);
        cmd.Parameters.AddWithValue("$seen",exposed);
        string thai;
        int delay;
        using (var r = cmd.ExecuteReader())
        {
            if (!r.Read()) return false;
            thai = r.GetString(0);
            delay = r.GetInt32(1);
        }
        if (response == RecallResponse.Skip)
        {
            if (exposed) Exposure(cmd,thai);
            return true;
        }
        if (delay == 0)
        {
            cmd.Parameters.AddWithValue("$thai",thai);
            foreach (int days in new[]{7,30})
            {
                cmd.CommandText = "INSERT INTO RecallTrials(id,thai,baseline,delay) VALUES($id,$thai,$today,$delay)";
                cmd.Parameters["$id"].Value = Guid.NewGuid().ToString();
                cmd.Parameters.AddWithValue("$delay",days);
                cmd.ExecuteNonQuery();
                cmd.Parameters.RemoveAt("$delay");
            }
        }
        else Exposure(cmd,thai);
        return true;
    },token);

    public Task<bool> SelfReview(Guid id,RecallOutcome meaning,RecallOutcome tone,DateTimeOffset now,CancellationToken token) => Run(cmd =>
    {
        if (!Enum.IsDefined(meaning) || !Enum.IsDefined(tone)) return false;
        cmd.CommandText = """
            UPDATE RecallTrials SET meaning=$meaning,tone=$tone
            WHERE id=$id AND response=$spoken AND meaning IS NULL AND tone IS NULL AND baseline+delay=$today
            """;
        cmd.Parameters.AddWithValue("$id",id.ToString());
        cmd.Parameters.AddWithValue("$today",RecallTrial.Day(now).DayNumber);
        cmd.Parameters.AddWithValue("$spoken",(int)RecallResponse.Spoken);
        cmd.Parameters.AddWithValue("$meaning",(int)meaning);
        cmd.Parameters.AddWithValue("$tone",(int)tone);
        return cmd.ExecuteNonQuery()==1;
    },token);
}
