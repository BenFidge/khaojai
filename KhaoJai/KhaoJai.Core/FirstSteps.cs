namespace KhaoJai.Core;

// Only dismissal is persisted by the app. All answers belong to one practice tour.
public sealed class FirstSteps
{
    public const string CompletedKey = "firstSteps.v1.completed";
    public enum Step { Welcome, Sentence, Tone, Spelling, Recall }
    public Step Current { get; private set; }
    public int Word { get; set; } = 2;
    public int Letter { get; set; } = 1;
    public int Tone { get; set; } = -1;
    public bool Revealed { get; private set; }
    public Grade? Rating { get; private set; }
    public void Next()
    {
        if (Current < Step.Recall) Current++;
    }
    public void Back()
    {
        if (Current > Step.Welcome) Current--;
    }
    public void Reveal()
    {
        if (Current == Step.Recall) Revealed = true;
    }
    public void TryRating(Grade grade)
    {
        if (Current == Step.Recall && Revealed) Rating = grade;
    }

    public string ReviewTip()
    {
        if (!Revealed) return "Save phrases privately. Choose which ones to review.";
        if (Rating is not { } grade) return "Try a rating. This example won’t change your reviews.";
        var start = DateTimeOffset.UnixEpoch;
        var delay = Review.Schedule(null, grade, start).Due - start;
        var interval = delay.TotalDays < 1 ? $"{delay.TotalMinutes} minutes" :
            delay.Days == 1 ? "1 day" : $"{delay.Days} days";
        return $"For a new card, you’d review this again in {interval}.";
    }
}
