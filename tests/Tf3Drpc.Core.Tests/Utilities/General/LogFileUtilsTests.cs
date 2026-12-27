using Tf3Drpc.Core.Utilities.General;

using Xunit;

namespace Tf3Drpc.Core.Tests.Utilities.General;

/// <summary>
/// Tests of <see cref="LogFileUtils"/>, which tells the daily logs of the app from other files.
/// </summary>
public sealed class LogFileUtilsTests
{
    /// <summary>
    /// The name of a day's log is recognised, also that of a further file of the same day.
    /// </summary>
    [Theory]
    [InlineData("TF3-DRPC_2026-12-01.log")]
    [InlineData("TF3-DRPC_2026-12-011.log")]
    public void ADailyLogIsRecognised(string name)
        => Assert.True(LogFileUtils.IsDailyLog(name));

    /// <summary>
    /// A name without a valid date, with other text or with another start or end is not a log of the app.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("TF3-DRPC_.log")]
    [InlineData("TF3-DRPC_2026-12.log")]
    [InlineData("TF3-DRPC_2026-13-01.log")]
    [InlineData("TF3-DRPC_2026-12-01-copy.log")]
    [InlineData("TF3-DRPC_2026-12-01.log.bak")]
    [InlineData("TF3-DRPC_2026-12-01.txt")]
    [InlineData("tf3-drpc_2026-12-01.log")]
    [InlineData("other_2026-12-01.log")]
    public void AnotherFileIsNoDailyLog(string name)
        => Assert.False(LogFileUtils.IsDailyLog(name));
}
