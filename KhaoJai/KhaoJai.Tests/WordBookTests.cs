using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class WordBookTests
{
    [Fact]
    public void EachWordHasOneHomeAndAllItsOriginalExamples()
    {
        var words = WordBook.Topics.SelectMany(t => t.Words).ToArray();
        Assert.All(WordBook.Topics,t => Assert.NotEmpty(t.Words));
        Assert.Equal(571,words.Length);
        Assert.Equal(ThaiLibrary.Uses.Select(g => g.Key).Order(),words.Select(w => w.Thai).Order());
        Assert.Equal(ThaiLibrary.Uses.SelectMany(g => g).Select(u => u.Id).Order(),
            words.SelectMany(w => w.Uses).Select(u => u.Id).Order());
        Assert.All(words,w => Assert.False(string.IsNullOrWhiteSpace(w.English())));
    }

    [Fact]
    public void ASharedEnglishHeadingKeepsEveryThaiForm()
    {
        var questions = WordBook.Topics.Single(t => t.Name == "Asking questions").Words;
        var headings = WordBook.ByMeaning(questions).ToArray();
        Assert.Equal(new[] { "ไหน","ที่ไหน" },headings.Single(g => g.Key == "Where").Select(w => w.Thai));
        Assert.Equal(questions.Count,headings.Sum(g => g.Count()));
        Assert.Equal("Hair",WordBook.ByMeaning([WordBook.Entries["ผม"]]," HAIR ").Single().Key);
    }

    [Fact]
    public void FrequencyBandsShareTheSameEntries()
    {
        var bands = new[]{1,101,201}.SelectMany(i => WordBook.ByRank(i,i+99)).ToList();
        Assert.Equal(Enumerable.Range(1,300),bands.Select(w => w.Rank!.Value));
        Assert.Equal(WordBook.ByRank(1,200),bands.Take(200));
        Assert.All(bands,w => Assert.Same(WordBook.Entries[w.Thai],w));
    }

    [Fact]
    public void AlternativeMeaningsAreSearchableAndExactWordsComeFirst()
    {
        var words = WordBook.Entries.Values;
        var entry = WordBook.Search(words," ผม ").First();
        Assert.Equal("I",entry.English());
        Assert.Same(entry,Assert.Single(WordBook.Search(words,"HAIR")));
        Assert.False(WordBook.MatchesEnglish("Under the chair","hair"));
        Assert.True(WordBook.MatchesEnglish("I need a haircut.","Hair"));
        Assert.True(WordBook.MatchesEnglish("A chair in the hair salon","hair"));
        Assert.Equal("Hair",entry.English("hair"));
        Assert.Equal("วัน",WordBook.Search(words,"วัน").First().Thai);
        Assert.Empty(WordBook.Search(words,"no such match"));
        Assert.Equal("สาม",WordBook.Topics.Single(t => t.Name == "Counting").Words[3].Thai);
    }
}
