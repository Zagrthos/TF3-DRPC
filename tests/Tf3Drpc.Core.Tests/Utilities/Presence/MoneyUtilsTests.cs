using System.Globalization;

using Tf3Drpc.Core.Utilities.Presence;

using Xunit;

namespace Tf3Drpc.Core.Tests.Utilities.Presence;

/// <summary>
/// Tests of <see cref="MoneyUtils"/>, which formats amounts of money compactly with a currency symbol and a K, M, B or T unit.
/// </summary>
public sealed class MoneyUtilsTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    /// <summary>
    /// A positive amount, from $0 to beyond $1000T, gets its unit after rounding, so 999,949 is $999.9K, but 999,950,000 is $1B and not $1000M.
    /// </summary>
    [Theory]
    [InlineData(0, "$0")]
    [InlineData(1, "$1")]
    [InlineData(999, "$999")]
    [InlineData(1000, "$1K")]
    [InlineData(3_400_000_000, "$3.4B")]
    [InlineData(1_200_000_000_000_000, "$1200T")]
    [InlineData(999_949, "$999.9K")]
    [InlineData(999_950_000, "$1B")]
    [InlineData(999_950_000_000, "$1T")]
    public void PositiveUsesTheUnitAfterRounding(double amount, string expected)
        => Assert.Equal(expected, MoneyUtils.FormatCompact(amount, English));

    /// <summary>
    /// A negative amount puts the minus sign before the currency symbol, so -999 is -$999 and -1500 is -$1.5K, and -0.2 rounds to $0 without a sign.
    /// </summary>
    [Theory]
    [InlineData(-999, "-$999")]
    [InlineData(-999_950, "-$1M")]
    [InlineData(-1500, "-$1.5K")]
    [InlineData(-0.2, "$0")]
    public void NegativePutsTheSignBeforeTheCurrency(double amount, string expected)
        => Assert.Equal(expected, MoneyUtils.FormatCompact(amount, English));

    /// <summary>
    /// NaN and both infinities have no representation, so the result is <see langword="null"/>.
    /// </summary>
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void NotFiniteGivesNull(double amount)
        => Assert.Null(MoneyUtils.FormatCompact(amount, English));

    /// <summary>
    /// The largest double is formatted instead of throwing, giving a non-null result.
    /// </summary>
    [Fact]
    public void HugeAmountsDoNotThrow()
        => Assert.NotNull(MoneyUtils.FormatCompact(double.MaxValue, English));
}
