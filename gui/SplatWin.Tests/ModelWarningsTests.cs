using SplatWin.Core;

namespace SplatWin.Tests;

public class ModelWarningsTests
{
    [Fact]
    public void NoErrorHasNoExplanation()
    {
        Assert.Null(ModelWarnings.Explain(null));
        Assert.Null(ModelWarnings.Explain(0));
    }

    [Theory]
    [InlineData(1, "20 to 40 MHz")]
    [InlineData(2, "default")]
    [InlineData(3, "other propagation model")]
    [InlineData(4, "below 20 MHz")]
    [InlineData(5, "below 20 MHz")]
    public void EachErrorNumberIsExplained(int n, string part) =>
        Assert.Contains(part, ModelWarnings.Explain(n));
}
