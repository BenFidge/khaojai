using Microsoft.Data.Sqlite;
using KhaoJai.Contracts;
using KhaoJai.Core;

namespace KhaoJai.Infrastructure;

public enum StudyState { Pending, Active, Suspended, Postponed, Dismissed, Superseded }
public record Card(long Id, string English, string Thai, int Visits, StudyState State, Memory? Schedule, int Attempts)
{
    public long Revision { get; init; }
    public long? PreviousVersion { get; init; }
    public int Recent { get; init; }
    public bool Word { get; init; }
    // The two existing decks each have a single prompt direction and skill.
    public bool MatchesReading => Readings.All.TryGetValue(Thai,out var reading) && reading.Meaning == English;
    public string Skill => Word ? "Word recall" : "Sentence recall";
    public string Direction => "English → Thai";
    public Grade? Latest { get; init; }
    public Grade? Previous { get; init; }
    public bool Improving => Latest is { } last && Previous is { } before && last > before;
    public bool NeedsWork => Latest is Grade.Again or Grade.Hard;
}

// Separate local card namespaces preserve existing saves and independent schedules.
public sealed partial class StudyHistory(string path, Action prepare)
{
    private readonly SemaphoreSlim gate = new(1,1);

    private async Task<T> Run<T>(Func<SqliteCommand,T> action, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            return await Task.Run(() =>
            {
                prepare();
                using var db = new SqliteConnection(new SqliteConnectionStringBuilder {
                    DataSource = path, Pooling = false, ForeignKeys = true }.ToString());
                db.Open();
                using var tx = db.BeginTransaction();
                using var cmd = db.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "PRAGMA user_version";
                var version = (long)cmd.ExecuteScalar()!;
                if (version > 3) throw new InvalidDataException();
                cmd.CommandText = """
                    PRAGMA secure_delete=ON;
                    CREATE TABLE IF NOT EXISTS Cards(
                        id INTEGER PRIMARY KEY AUTOINCREMENT, learner TEXT DEFAULT 'local', en TEXT, th TEXT,
                        visits INTEGER DEFAULT 1, state INTEGER DEFAULT 0, stability REAL, difficulty REAL,
                        last INTEGER, due INTEGER, UNIQUE(learner,en,th));
                    CREATE TABLE IF NOT EXISTS Attempts(
                        event TEXT PRIMARY KEY, card INTEGER REFERENCES Cards ON DELETE CASCADE, time INTEGER, grade INTEGER);
                    CREATE INDEX IF NOT EXISTS AttemptsByCard ON Attempts(card,time DESC);
                    CREATE TABLE IF NOT EXISTS Sources(
                        event TEXT PRIMARY KEY, target INTEGER NOT NULL REFERENCES Cards ON DELETE CASCADE,
                        kind TEXT NOT NULL, captured INTEGER);
                    CREATE INDEX IF NOT EXISTS SourcesByCard ON Sources(target,captured);
                    """;
                cmd.ExecuteNonQuery();
                if (version < 2)
                {
                    cmd.CommandText = """
                        ALTER TABLE Cards ADD COLUMN revision INTEGER NOT NULL DEFAULT 0;
                        ALTER TABLE Cards ADD COLUMN predecessor INTEGER REFERENCES Cards(id) ON DELETE SET NULL;
                        INSERT INTO Sources SELECT 'legacy-' || id,id,'Legacy',NULL FROM Cards;
                        PRAGMA user_version=2;
                        """;
                    cmd.ExecuteNonQuery();
                }
                if (version < 3)
                {
                    cmd.CommandText = RecallSchema;
                    cmd.ExecuteNonQuery();
                }
                var result = action(cmd);
                token.ThrowIfCancellationRequested();
                tx.Commit();
                return result;
            },token);
        }
        finally { gate.Release(); }
    }

    public Task Save(string english, string thai, CancellationToken token, Guid? encounter = null,
        string origin = "Sentence") => Run(cmd =>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(english);
        ArgumentException.ThrowIfNullOrWhiteSpace(thai);
        return Capture(cmd,english.Trim(),thai.Trim(),false,encounter ?? Guid.NewGuid(),origin);
    },token);

    private static int Capture(SqliteCommand cmd,string english,string thai,bool word,Guid encounter,string origin)
    {
        if (encounter == Guid.Empty) throw new ArgumentException(nameof(encounter));
        cmd.Parameters.Clear();
        cmd.Parameters.AddWithValue("$event",encounter.ToString());
        cmd.CommandText = "SELECT 1 FROM Sources WHERE event=$event";
        if (cmd.ExecuteScalar() != null) return 0;
        cmd.Parameters.AddWithValue("$deck",word ? "local.words" : "local");
        cmd.Parameters.AddWithValue("$e",english);
        cmd.Parameters.AddWithValue("$t",thai);
        cmd.CommandText = """
            INSERT INTO Cards(learner,en,th) VALUES($deck,$e,$t)
            ON CONFLICT(learner,en,th) DO UPDATE SET visits=visits+1
            WHERE learner='local' OR state IN (0,1,3)
            RETURNING id
            """;
        if (cmd.ExecuteScalar() is not long id) return 0;
        cmd.CommandText = "INSERT INTO Sources VALUES($event,$id,$kind,$at)";
        cmd.Parameters.AddWithValue("$id",id);
        cmd.Parameters.AddWithValue("$kind",origin);
        cmd.Parameters.AddWithValue("$at",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var inserted = cmd.ExecuteNonQuery();
        Exposure(cmd,thai);
        return inserted;
    }

    public async Task<int> CollectRetries(ThaiAnalysis analysis, Assessment result,
        byte[] pcm, bool physicalMicrophone, SentenceLesson? lesson, CancellationToken token)
    {
        if (!physicalMicrophone || !result.AzureSpeechWithoutInsertions ||
            lesson is { Source: LessonSource.Simulation } or { Uncertain:true } ||
            result.Words.Any(w=>w.Error == "Insertion" || w.Error == "Mispronunciation" && w.Accuracy >= 80))
            return 0;
        var words = await Task.Run(() =>
        {
            var marks = Pronunciation.Align(analysis,result,pcm.Length/PracticeWave.BytesPerMs);
            var targets = new List<Reading>();
            foreach (var group in analysis.Parts.GroupBy(p=>p.Text))
            {
                token.ThrowIfCancellationRequested();
                if (!Readings.All.TryGetValue(group.Key,out var reading) || reading.Variant != null ||
                    reading.Syllables.Count == 0 || reading.Syllables.Any(s=>s.Rule.Result == null) ||
                    string.IsNullOrWhiteSpace(reading.Meaning) ||
                    ThaiAnalysis.Parse(group.Key).Parts is not [{ Reading:not null, Alternatives:null }] ||
                    group.Any(p=>p.Alternatives != null || p.Reading is not { Variant:null } r ||
                        r.Thai != reading.Thai || r.Guide != reading.Guide ||
                        marks.GetValueOrDefault(p.Span)?.Signal != ReviewSignal.Retry)) continue;
                // Require consistent occurrences and voiced audio. Pitch direction never grades a word.
                if (group.All(p=>PitchTrace.Measure(Pronunciation.Samples(pcm,marks[p.Span]),16000,token) != null))
                    targets.Add(reading);
            }
            return targets;
        },token);
        if (words.Count == 0) return 0;
        return await Run(cmd => words.Sum(word =>
            Capture(cmd,word.Meaning,word.Thai,true,Guid.NewGuid(),"Retry")),token);
    }

    public Task<List<Card>> List(CancellationToken token,bool words = false) => Run(cmd =>
    {
        cmd.CommandText = """
            SELECT id,en,th,visits,state,stability,difficulty,last,due,
            (SELECT count(*) FROM Attempts WHERE card=id),
            (SELECT grade FROM Attempts WHERE card=id ORDER BY time DESC LIMIT 1),
            (SELECT grade FROM Attempts WHERE card=id ORDER BY time DESC LIMIT 1 OFFSET 1), revision,predecessor,
            (SELECT count(*) FROM Sources WHERE target=id AND captured BETWEEN $since AND $now AND kind!='Edit')
            FROM Cards
            WHERE learner=$deck ORDER BY state=1 DESC,due,visits DESC,id DESC
            """;
        var now = DateTimeOffset.UtcNow;
        cmd.Parameters.AddWithValue("$since",now.AddDays(-30).ToUnixTimeMilliseconds());
        cmd.Parameters.AddWithValue("$now",now.ToUnixTimeMilliseconds());
        cmd.Parameters.AddWithValue("$deck",words ? "local.words" : "local");
        using var r = cmd.ExecuteReader();
        List<Card> cards = [];
        while (r.Read())
            cards.Add(new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetInt32(3),(StudyState)r.GetInt32(4),
                r.IsDBNull(5) ? null : new(r.GetDouble(5),r.GetDouble(6),
                DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(7)),DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(8))),r.GetInt32(9))
                {
                    Word = words, Revision = r.GetInt64(12),
                    PreviousVersion = r.IsDBNull(13) ? null : r.GetInt64(13), Recent = r.GetInt32(14),
                    Latest = r.IsDBNull(10) ? null : (Grade)r.GetInt32(10),
                    Previous = r.IsDBNull(11) ? null : (Grade)r.GetInt32(11)
                });
        return cards;
    },token);

    public Task<bool> Change(Card card, StudyState? state, CancellationToken token) => Run(cmd =>
    {
        if (state != null && !Suggestions.Allowed(card.State,state.Value)) return false;
        cmd.CommandText = (state == null ? "DELETE FROM Cards" : "UPDATE Cards SET state=$state,revision=revision+1")
            + " WHERE id=$id AND revision=$revision AND state=$old";
        cmd.Parameters.AddWithValue("$id",card.Id);
        cmd.Parameters.AddWithValue("$old",(int)card.State);
        cmd.Parameters.AddWithValue("$revision",card.Revision);
        if (state != null) cmd.Parameters.AddWithValue("$state",(int)state);
        return cmd.ExecuteNonQuery() == 1;
    },token);

    public Task<bool> Correct(Card card,string english,string thai,CancellationToken token) => Run(cmd =>
    {
        if (string.IsNullOrWhiteSpace(english) || string.IsNullOrWhiteSpace(thai)) return false;
        cmd.Parameters.AddWithValue("$id",card.Id);
        cmd.Parameters.AddWithValue("$revision",card.Revision);
        cmd.Parameters.AddWithValue("$e",english.Trim());
        cmd.Parameters.AddWithValue("$t",thai.Trim());
        cmd.Parameters.AddWithValue("$obsolete",(int)StudyState.Superseded);
        // Never merge schedules or undo a dismissal when the edited pair exists.
        cmd.CommandText = """
            INSERT INTO Cards(learner,en,th,predecessor,visits)
            SELECT learner,$e,$t,id,0 FROM Cards WHERE id=$id AND revision=$revision AND state!=$obsolete
            ON CONFLICT(learner,en,th) DO NOTHING RETURNING id
            """;
        if (cmd.ExecuteScalar() is not long replacement) return false;
        cmd.Parameters.AddWithValue("$new",replacement);
        cmd.Parameters.AddWithValue("$event",Guid.NewGuid().ToString());
        cmd.CommandText = """
            INSERT INTO Sources VALUES($event,$new,'Edit',NULL);
            UPDATE Cards SET state=$obsolete,revision=revision+1 WHERE id=$id;
            """;
        cmd.ExecuteNonQuery();
        return true;
    },token);

    public Task Clear(CancellationToken token) => Run(cmd =>
    {
        cmd.CommandText = "DELETE FROM Cards; DELETE FROM RecallTrials";
        return cmd.ExecuteNonQuery();
    },token);

    public Task ClearWords(CancellationToken token) => Run(cmd =>
    {
        cmd.CommandText = "DELETE FROM Cards WHERE learner='local.words'";
        return cmd.ExecuteNonQuery();
    },token);

    public Task<bool> Rate(Card card, Guid attempt, Grade grade, DateTimeOffset now, CancellationToken token, bool assisted = false) => Run(cmd =>
    {
        if (assisted || attempt == Guid.Empty || card.State != StudyState.Active || card.Schedule?.Due > now) return false;
        var next = Review.Schedule(card.Schedule,grade,now);
        cmd.CommandText = """
            UPDATE Cards SET revision=revision+1,stability=$s,difficulty=$d,last=$now,due=$due
            WHERE id=$id AND state=1 AND revision=$revision AND (due IS NULL OR due<=$now)
              AND last IS $prior AND stability IS $oldStability AND difficulty IS $oldDifficulty AND due IS $oldDue
              AND NOT EXISTS(SELECT 1 FROM Attempts WHERE event=$event)
            """;
        cmd.Parameters.AddWithValue("$id",card.Id);
        cmd.Parameters.AddWithValue("$event",attempt.ToString());
        cmd.Parameters.AddWithValue("$revision",card.Revision);
        cmd.Parameters.AddWithValue("$prior",(object?)card.Schedule?.Last.ToUnixTimeMilliseconds() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$oldStability",(object?)card.Schedule?.Stability ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$oldDifficulty",(object?)card.Schedule?.Difficulty ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$oldDue",(object?)card.Schedule?.Due.ToUnixTimeMilliseconds() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$s",next.Stability);
        cmd.Parameters.AddWithValue("$d",next.Difficulty);
        cmd.Parameters.AddWithValue("$now",now.ToUnixTimeMilliseconds());
        cmd.Parameters.AddWithValue("$due",next.Due.ToUnixTimeMilliseconds());
        if (cmd.ExecuteNonQuery() != 1) return false;
        cmd.CommandText = "INSERT INTO Attempts VALUES($event,$id,$now,$grade)";
        cmd.Parameters.AddWithValue("$grade",(int)grade);
        cmd.ExecuteNonQuery();
        Exposure(cmd,card.Thai);
        return true;
    },token);
}
