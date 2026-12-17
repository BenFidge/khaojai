using KhaoJai.App;
using KhaoJai.Contracts;
using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public sealed class InvitationTests
{
    [Fact]
    public void EveryCombinationRoundTripsWithExactSpansAndLocalReadings()
    {
        var examples = Invitation.All.ToArray();
        Assert.Equal(270,examples.Length);
        Assert.Equal(examples.Length,examples.Select(x=>x.Thai).Distinct().Count());
        foreach (var item in examples)
        {
            Assert.Equal(item,Invitation.Find(item.Thai,CaptureMode.Listen));
            var english = Invitation.Find(item.English,CaptureMode.Say)!;
            Assert.Equal(item.English,english.English);
            var lesson = SimulatedPractice.Find(item.Thai,CaptureMode.Listen);
            Assert.True(lesson?.Complete == true,item.Thai);
            Assert.Equal(LessonSource.Simulation,lesson.Source);
            Assert.Equal(item.English,lesson.Analysis.English);
            Assert.Equal(item.Thai,string.Concat(lesson.Analysis.Parts.Select(p=>p.Text)));
            var raw = item.Build();
            Assert.Equal(lesson.Analysis.Source,SimulatedPractice.Project(raw,CaptureMode.Say)!.Analysis.Source);
            foreach (var part in lesson.Analysis.Parts.SkipLast(1))
            {
                Assert.Equal(part.Text,part.Span.Slice(item.Thai));
                Assert.Equal(2,lesson.Context(part.Span).Count());
                Assert.NotNull(part.Reading);
                foreach (var syllable in part.Reading.Syllables)
                {
                    var span = Assert.Single(syllable.Spans);
                    Assert.Equal(syllable.Written,span.Slice(item.Thai));
                    Assert.NotNull(syllable.Rule.Result);
                    Assert.NotEmpty(syllable.Guide);
                }
            }
            Assert.Empty(lesson.Context(lesson.Analysis.Parts.Last().Span));
            foreach (var change in Enum.GetValues<Change>())
            {
                var options = item.Options(change).ToArray();
                Assert.Contains(item,options);
                Assert.Equal(options.Length,options.Select(x=>x.Label(change)).Distinct().Count());
                var selected = item.Focus(raw,change);
                Assert.InRange(selected,0,raw.Pieces.Length-2);
                Assert.NotNull(lesson.Analysis.Parts[selected].Reading);
            }
        }
    }

    [Fact]
    public void EachMenuChangesOnlyItsOwnSelectionAndEveryOptionCanBeReversed()
    {
        foreach (var original in Invitation.All)
        foreach (var field in Enum.GetValues<Change>())
        foreach (var alternative in original.Options(field))
        {
            var restored = field switch
            {
                Change.Day => alternative with {Day = original.Day},
                Change.Meal => alternative with {Meal = original.Meal},
                Change.Timing => alternative with {Before = original.Before},
                _ => alternative with {Style = original.Style}
            };
            Assert.Equal(original,restored);
            if (original == alternative) continue;
            Assert.NotEqual(original.Thai,alternative.Thai);
            Assert.Contains(original,alternative.Options(field));
        }
    }

    [Theory]
    [InlineData((int)InvitationStyle.Everyday,SimulatedPractice.Thursday)]
    [InlineData((int)InvitationStyle.Casual,"เจอกันหลังอาหารกลางวันวันพฤหัสได้ไหม?")]
    [InlineData((int)InvitationStyle.PoliteKhrab,"เจอกันหลังอาหารกลางวันวันพฤหัสบดีได้ไหมครับ?")]
    [InlineData((int)InvitationStyle.PoliteKha,"เจอกันหลังอาหารกลางวันวันพฤหัสบดีได้ไหมคะ?")]
    [InlineData((int)InvitationStyle.Formal,"พบกันหลังอาหารกลางวันวันพฤหัสบดีได้ไหม?")]
    public void RegisterChangesUseTheExpectedEnding(int value,string thai)
    {
        var style = (InvitationStyle)value;
        var item = new Invitation(Style:style);
        Assert.Equal(thai,item.Thai);
        Assert.Equal(style,Invitation.Find(thai,CaptureMode.Listen)!.Style);
    }

    [Fact]
    public void ChangingTimingMealAndDatePreservesTheSpeakerChoice()
    {
        var friday = new Invitation(4,2,true,InvitationStyle.PoliteKha);
        Assert.Equal("Could we meet before dinner on Friday?",friday.English);
        Assert.Equal("เจอกันก่อนอาหารเย็นวันศุกร์ได้ไหมคะ?",friday.Thai);
        var tomorrow = friday with { Day=7 };
        Assert.Equal("Could we meet before dinner tomorrow?",tomorrow.English);
        Assert.Equal("พรุ่งนี้เจอกันก่อนอาหารเย็นได้ไหมคะ?",tomorrow.Thai);
        var next = tomorrow with { Day=8 };
        Assert.Equal("สัปดาห์หน้าเจอกันก่อนอาหารเย็นได้ไหมคะ?",next.Thai);
        var lesson = SimulatedPractice.Find(next.Thai,CaptureMode.Listen)!;
        Assert.Equal("Low · Mid · Falling",lesson.Analysis.Parts[0].Reading!.Tones);
        Assert.Contains("next week",lesson.Context(lesson.Analysis.Parts[0].Span).Last());
        Assert.Contains("ก่อนอาหารเย็น",lesson.Context(lesson.Analysis.Parts[3].Span).Last());
        Assert.Contains("คะ",lesson.Context(lesson.Analysis.Parts[^2].Span).Last());
    }

    [Fact]
    public void ExactMatchingKeepsTheOriginalNeutralAndRejectsUnlistedInput()
    {
        Assert.Equal(new Invitation(),Invitation.Find(Catalogue.Practice,CaptureMode.Say));
        Assert.Null(Invitation.Find("Could we meet after dinner on Mars?",CaptureMode.Say));
        Assert.Null(Invitation.Find(SimulatedPractice.Thursday+" ",CaptureMode.Listen));
        Assert.Null(Invitation.Find("ตากลม",CaptureMode.Listen));
        Assert.Null(Invitation.Find("Hospital",CaptureMode.Say));
    }
}

