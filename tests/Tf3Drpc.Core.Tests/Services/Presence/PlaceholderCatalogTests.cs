using System;
using System.Collections.Generic;
using System.Linq;

using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Extensions.General;
using Tf3Drpc.Core.Services.Presence;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Presence;

/// <summary>
/// Tests of <see cref="PlaceholderCatalog"/>, the list of placeholders that custom presence templates can use.
/// </summary>
public sealed class PlaceholderCatalogTests
{
    /// <summary>
    /// The catalogue has 15 placeholders, from "{rank}" first to "{saveName}" last, each name written in braces.
    /// </summary>
    [Fact]
    public void AllHasFifteenEntriesWithBraces()
    {
        Assert.Equal(15, PlaceholderCatalog.All.Count);
        Assert.Equal("{rank}", PlaceholderCatalog.All[0].Name);
        Assert.Equal("{saveName}", PlaceholderCatalog.All[14].Name);

        Assert.All(PlaceholderCatalog.All, static placeholder =>
        {
            Assert.StartsWith("{", placeholder.Name, StringComparison.Ordinal);
            Assert.EndsWith("}", placeholder.Name, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// Every placeholder has a non-blank description resource key that no other placeholder shares.
    /// </summary>
    [Fact]
    public void EveryPlaceholderHasItsOwnDescription()
    {
        HashSet<OwnText> descriptions = [];

        Assert.All(PlaceholderCatalog.All, placeholder =>
        {
            Assert.False(string.IsNullOrWhiteSpace(placeholder.Description.ResourceKey));
            Assert.True(descriptions.Add(placeholder.Description), placeholder.Name);
        });
    }

    /// <summary>
    /// Only the money placeholders "{companyValue}" and "{balance}" and the save name "{saveName}" are marked as private.
    /// </summary>
    [Fact]
    public void OnlyMoneyAndTheSaveNameArePrivate()
    {
        List<string> privateNames = [.. PlaceholderCatalog.All.Where(static placeholder => placeholder.IsPrivate).Select(static placeholder => placeholder.Name)];

        Assert.Equal(["{companyValue}", "{balance}", "{saveName}"], privateNames);
    }
}
