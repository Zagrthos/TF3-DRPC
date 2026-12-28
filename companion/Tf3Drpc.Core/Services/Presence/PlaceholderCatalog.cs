using System;
using System.Collections.Generic;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Extensions.General;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Services.Presence;

/// <summary>
/// The placeholders of the templates in display order.
/// </summary>
internal static class PlaceholderCatalog
{
    private static readonly PlaceholderInfo[] Placeholders = Build();

    /// <summary>
    /// All placeholders with their braces, whether they are private and their description.
    /// </summary>
    public static IReadOnlyList<PlaceholderInfo> All
        => Placeholders;

    private static PlaceholderInfo[] Build()
    {
        PresencePlaceholder[] values = Enum.GetValues<PresencePlaceholder>();
        PlaceholderInfo[] result = new PlaceholderInfo[values.Length];

        for (int i = 0; i < values.Length; i++)
        {
            result[i] = new PlaceholderInfo()
            {
                Name = PresenceConstants.PlaceholderStart + values[i].Name + PresenceConstants.PlaceholderEnd,
                IsPrivate = values[i].IsPrivate,
                Description = values[i].Description
            };
        }

        return result;
    }
}
