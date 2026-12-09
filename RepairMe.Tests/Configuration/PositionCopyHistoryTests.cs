using System.Numerics;
using Xunit;

namespace RepairMe.Tests;

public class PositionCopyHistoryTests
{
    private static PositionProfile Profile(float x) => new() { BarCondition = new Vector2(x, x) };

    [Fact]
    public void Copy_overwrites_the_target_and_undo_restores_it()
    {
        var history = new PositionCopyHistory();
        var source = Profile(1);
        var target = Profile(2);

        Assert.True(history.Copy(source, target));
        Assert.Equal(new Vector2(1, 1), target.BarCondition);

        Assert.True(history.Undo());
        Assert.Equal(new Vector2(2, 2), target.BarCondition);
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void Copying_nothing_keeps_the_previous_undo()
    {
        var history = new PositionCopyHistory();
        var target = Profile(2);
        history.Copy(Profile(1), target);

        Assert.False(history.Copy(null, target));
        Assert.False(history.Copy(target, target));

        history.Undo();
        Assert.Equal(new Vector2(2, 2), target.BarCondition);
    }

    [Fact]
    public void Undo_restores_the_profile_that_was_copied_into()
    {
        var history = new PositionCopyHistory();
        var copiedInto = Profile(2);
        history.Copy(Profile(1), copiedInto);

        var unrelated = Profile(5);
        history.Undo();

        Assert.Equal(new Vector2(2, 2), copiedInto.BarCondition);
        Assert.Equal(new Vector2(5, 5), unrelated.BarCondition);
    }

    [Fact]
    public void Undo_without_a_copy_does_nothing()
        => Assert.False(new PositionCopyHistory().Undo());
}
