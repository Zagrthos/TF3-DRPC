using System;
using System.Globalization;

using Tf3Drpc.Core.Constants;

namespace Tf3Drpc.Core.Utilities.Presence;

/// <summary>
/// Formats amounts of money.
/// </summary>
internal static class MoneyUtils
{
    private const string Units = "KMBT";

    /// <summary>
    /// Beyond this a decimal overflows. The display is clamped, nobody plays with more.
    /// </summary>
    private const double MaxAmount = 1e27;

    /// <summary>
    /// Formats an amount compactly, such as <c language="text">$15.6M</c>, and gives <see langword="null"/> for NaN or infinity.
    /// </summary>
    public static string? FormatCompact(double amount, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        if (!double.IsFinite(amount))
            return null;

#pragma warning disable MA0245 // The exact value is wanted, because the text shows one decimal at most (2026-12-27)
        decimal magnitude = decimal.CreateChecked(double.Min(double.Abs(amount), MaxAmount));
#pragma warning restore MA0245
        decimal whole = decimal.Round(magnitude, MidpointRounding.AwayFromZero);
        string sign = ((amount is < 0) && (whole is not 0m)) ? culture.NumberFormat.NegativeSign : string.Empty;

        if (whole is < PresenceConstants.MoneyScaleStep)
            return sign + PresenceConstants.CurrencySymbol + whole.ToString(PresenceConstants.NumberFormat, culture);

        int unit = 0;
        decimal divisor = PresenceConstants.MoneyScaleStep;

        while (((unit + 1) < Units.Length) && (magnitude >= (divisor * PresenceConstants.MoneyScaleStep)))
        {
            divisor *= PresenceConstants.MoneyScaleStep;
            unit++;
        }

        decimal scaled = decimal.Round(magnitude / divisor, 1, MidpointRounding.AwayFromZero);

        // The rounding can reach the next unit: 999,950 is $1M and not $1000K.
        if (((unit + 1) < Units.Length) && (scaled is >= PresenceConstants.MoneyScaleStep))
        {
            divisor *= PresenceConstants.MoneyScaleStep;
            unit++;
            scaled = decimal.Round(magnitude / divisor, 1, MidpointRounding.AwayFromZero);
        }

        return sign + PresenceConstants.CurrencySymbol + scaled.ToString(PresenceConstants.MoneyDecimalFormat, culture) + Units[unit];
    }
}
