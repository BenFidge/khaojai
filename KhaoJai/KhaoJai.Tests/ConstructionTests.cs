using KhaoJai.App;
using Xunit;

namespace KhaoJai.Tests;

public sealed class ConstructionTests
{
    [Fact]
    public void AllCoursesCombineTwoDistinctSubstitutionsThenRemoveBlocks()
    {
        foreach (var source in Invitation.All)
        {
            var course = Construction.Course(source);
            Assert.Equal(source,course[0].Target);
            Assert.Equal(source with { Meal = course[1].Target.Meal },course[1].Target);
            Assert.Equal(source with { Day = course[2].Target.Day },course[2].Target);
            Assert.Equal(course[1].Target with { Day = course[2].Target.Day },course[3].Target);
            Assert.Equal(course[3].Target with { Before = !source.Before },course[4].Target);
            Assert.Equal(5,course.Select(x=>x.Target).Distinct().Count());
            Assert.True(course[4].Typed);
            Assert.Empty(course[4].Bank());
            foreach (var round in course)
            {
                Assert.Equal(round.Target.Thai,round.Check(round.Target.Thai).Answer);
                if (round.Typed) continue;
                var bank = round.Bank();
                var words = round.Target.Build().Pieces[..^1];
                Assert.Equal(words.Length+(round.Swap == null ? 0 : 2),bank.Length);
                var order = new BlockOrder();
                foreach (var word in words) order.Move(bank.Single(p=>p.Text == word.Text));
                Assert.Equal(round.Target.Thai,round.Check(order.Text).Answer);
            }
        }
    }

    [Fact]
    public void AlternativesPreservePlanAndExplainRegisterAndDay()
    {
        var round = Construction.Course(new())[0];
        var front = round.Check(" วันพฤหัสบดี เจอกันหลังอาหารกลางวันได้ไหมคะ ");
        Assert.Equal("วันพฤหัสบดีเจอกันหลังอาหารกลางวันได้ไหมคะ?",front.Answer);
        Assert.Contains("first",front.Message);
        Assert.Contains("คะ",front.Message);
        Assert.Contains("ครับ",round.Check("เจอกันหลังอาหารกลางวันวันพฤหัสบดีได้ไหมครับ").Message);
        foreach (var other in Invitation.All.Where(x=>x.English != round.Target.English))
            Assert.Null(round.Check(other.Thai).Answer);
        Assert.Null(round.Check(round.Target.Thai+"?").Answer);
        Assert.Null(round.Check(" ").Answer);
        Assert.Contains("หลัง",round.Check("เจอกันอาหารกลางวันหลังวันพฤหัสบดีได้ไหม").Message);
    }

    [Fact]
    public void MoveInsertAndReturnNeverDuplicateBlocks()
    {
        var words = new Invitation().Build().Pieces;
        var order = new BlockOrder();
        order.Move(words[1]);
        order.Move(words[0],words[1]);
        Assert.Equal("เจอกัน",order.Text);
        order.Move(words[0]);
        Assert.Equal("กันเจอ",order.Text);
        order.Move(words[0],words[0]);
        order.Return(words[1]);
        Assert.Equal("เจอ",order.Text);
    }
}
