using System;
using System.Text;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Services.Presence;

/// <summary>
/// Turns a preset into the text that describes what it would show on Discord.
/// </summary>
internal static class PresenceDescription
{
    /// <summary>
    /// Describes a preset: its two lines, or for the alternating preset the lines of every layout it rotates through, separated by a blank line.
    /// </summary>
    /// <param name="preset">The preset to describe.</param>
    /// <param name="render">Renders a preset that is not alternating.</param>
    public static string Describe(PresencePreset preset, Func<PresencePreset, PresenceContent> render)
    {
        ArgumentNullException.ThrowIfNull(render);

        if (preset is not PresencePreset.Alternating)
            return Format(render(preset));

        StringBuilder builder = new();

        for (int i = 0; i is < PresenceConstants.AlternatingLayoutCount; i++)
        {
            if (i is > 0)
                builder.Append("\n\n");

            builder.Append(Format(render(PresencePresets.Resolve(preset, i))));
        }

        return builder.ToString();
    }

    private static string Format(in PresenceContent content)
        => (string.IsNullOrEmpty(content.State)) ? content.Details : content.Details + "\n" + content.State;
}
