using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class FoundationsTests
{
    [Fact]
    public void EveryLessonHasACheckAndALocalExample()
    {
        var notes = Foundations.Notes("system");
        Assert.Equal(7,notes.Count);
        Assert.Equal(notes.Select(n => n.Title),Foundations.Concepts.Select(q => q.Title));
        Assert.All(Foundations.Concepts,q =>
        {
            Assert.InRange(q.Correct,0,q.Choices.Length-1);
            Assert.Equal(q.Choices.Length,q.Choices.Distinct().Count());
            Assert.NotEmpty(q.Explanation);
        });
        Assert.Equal(ThaiLibrary.Notes.Count,ThaiLibrary.Notes.Select(n => (n.Shelf,n.Target)).Distinct().Count());
        Assert.All(ThaiLibrary.Notes,n => Assert.True(WordBook.Entries.ContainsKey(n.Target)));
        foreach (var word in new[] { "ปา","ตา","กา","ปี","ปู" }) Assert.Contains(word,Readings.All.Keys);
    }

    [Fact]
    public void EachGrammarLessonCanBeSolvedUndoneAndRetried()
    {
        var lessons = Foundations.Notes("grammar");
        Assert.Equal(11,lessons.Count);
        foreach (var note in lessons)
        {
            var example = Foundations.ExampleFor(note);
            Assert.Contains(example.Blocks,b => b.Thai == note.Target);
            var exercise = new SentenceExercise(example);
            Assert.False(exercise.Add(-1));
            Assert.False(exercise.Add(example.Blocks.Count));
            foreach (int i in Enumerable.Range(0,example.Blocks.Count).Reverse()) Assert.True(exercise.Add(i));
            Assert.True(exercise.Complete);
            Assert.False(exercise.Matches);
            exercise.Reset();
            exercise.Undo();
            Assert.Empty(exercise.Answer);
            Assert.Empty(exercise.Literal);
            for (int i=0;i<example.Blocks.Count;i++)
            {
                Assert.True(exercise.Add(i));
                Assert.False(exercise.Add(i));
            }
            Assert.True(exercise.Matches);
            Assert.Equal(string.Join(" · ",example.Blocks.Select(b => b.Gloss)),exercise.Literal);
            exercise.Undo();
            Assert.Equal(string.Join(" · ",example.Blocks.SkipLast(1).Select(b => b.Gloss)),exercise.Literal);
            Assert.False(exercise.Complete);
            Assert.True(exercise.Add(example.Blocks.Count-1));
            Assert.Equal(example.Thai,exercise.Answer);
        }
    }
}
