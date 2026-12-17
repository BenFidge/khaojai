using KhaoJai.Contracts;
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Xunit;

namespace KhaoJai.Tests;

public class WordReviewTests
{
    private static ThaiAnalysis Phrase(params string[] words)
    {
        int start = 0;
        var parts = new List<AnalysisPart>();
        foreach (var text in words)
        {
            parts.Add(new(new(start,text.Length),text,null));
            start += text.Length;
        }
        return new(string.Concat(words),"",parts);
    }

    [Fact]
    public void RepeatedWordsReplayTheirOwnMilliseconds()
    {
        var sentence = Phrase("ไป","ไป","ไหน");
        var scores = Pronunciation.Align(sentence,new([
            new("ไป",10,250,95,"None"), new("ไป",280,500,51,"Mispronunciation"),
            new("ไหน",0,0,null,"Omission")]),600);
        Assert.Equal(ReviewSignal.Matched,scores[sentence.Parts[0].Span].Signal);
        var second = scores[sentence.Parts[1].Span];
        Assert.Equal(ReviewSignal.Retry,second.Signal);
        var pcm = new byte[600*32];
        Array.Fill<byte>(pcm,23,280*32,220*32);
        var wav = Pronunciation.Excerpt(pcm,second);
        Assert.Equal(44+220*32,wav.Length);
        Assert.All(wav[44..],x=>Assert.Equal(23,x));
        var missing = scores[sentence.Parts[2].Span];
        Assert.Equal(ReviewSignal.Missing,missing.Signal);
        Assert.Throws<ArgumentOutOfRangeException>(()=>Pronunciation.Excerpt(pcm,missing));
    }

    [Fact]
    public void PlaybackBorrowsGapsWithoutChangingPitchOrIncludingAdjacentWords()
    {
        var pcm = new byte[800*32];
        var word = new WordReview(ReviewSignal.Review,300,600);
        WordReview[] neighbours = [new(ReviewSignal.Matched,0,225),word,new(ReviewSignal.Retry,625,800)];
        Array.Fill<byte>(pcm,7,225*32,400*32);
        var clip = Pronunciation.Excerpt(pcm,word,neighbours);
        Assert.Equal(44+400*32,clip.Length);
        Assert.All(clip[44..],x=>Assert.Equal(7,x));
        Assert.Equal(300*16,Pronunciation.Samples(pcm,word).Length);
        Assert.Equal(44+470*32,Pronunciation.Excerpt(pcm,word,[]).Length);
        Assert.Equal(44+800*32,Pronunciation.Excerpt(pcm,word with {StartMs=10,EndMs=790},[]).Length);
    }

    [Fact]
    public void JoinsSyllablesWithoutSplittingAnUncertainProviderWord()
    {
        var phrase = Phrase("พรุ่งนี้","ไป","ไหน");
        var scores = Pronunciation.Align(phrase,new([
            new("พรุ่ง",0,200,95,"None"),new("นี้",210,350,70,"None"),new("ไปไหน",400,940,56,"None")]),1000);
        Assert.Single(scores);
        Assert.Equal(new WordReview(ReviewSignal.Review,0,350),scores[phrase.Parts[0].Span]);
    }

    [Theory]
    [InlineData("มา",300,600)]
    [InlineData("ไป",100,600)]
    [InlineData("ไป",300,2000)]
    public void NoGuessWithDifferentTextOrBadTimings(string word,int start,int end)
    {
        var phrase = Phrase("ไป","ไป");
        Assert.Empty(Pronunciation.Align(phrase,new([new("ไป",10,250,95,"None"),new(word,start,end,66,"None")]),700));
    }

    [Fact]
    public void ConvertsRecordedPcmWithBoundedDuration()
    {
        Assert.Equal(32000,Pronunciation.ConvertTake(new float[44100],44100).Length);
        Assert.Equal(960000,Pronunciation.ConvertTake(new float[44100*31],44100).Length);
    }

    [Fact]
    public void StrongOppositeMovementSuggestionsRequireClearSingleSyllable()
    {
        var samples = new float[8000];
        for (int i=0;i<samples.Length;i++)
        {
            var t = i/16000d;
            samples[i] = (float)(.4*Math.Sin(2*Math.PI*(240*t-110*t*t)));
        }
        var pcm = Pronunciation.ConvertTake(samples,16000);
        var review = new WordReview(ReviewSignal.Matched,0,500);
        var rising = Readings.All["ไหน"];
        var flag = Pronunciation.CheckPitch(review,rising,pcm);
        Assert.Equal(ReviewSignal.Review,flag.Signal);
        Assert.Contains("fell",flag.PitchCue);
        Assert.Equal(review,Pronunciation.CheckPitch(review,rising,new byte[pcm.Length]));
        Assert.Equal(review,Pronunciation.CheckPitch(review,Readings.All["พรุ่งนี้"],pcm));
        Assert.Equal(review,Pronunciation.CheckPitch(review,null,pcm));
    }
}
