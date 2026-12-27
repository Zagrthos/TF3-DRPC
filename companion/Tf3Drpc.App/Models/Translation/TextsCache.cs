using Tf3Drpc.Core.Services.Translation;

namespace Tf3Drpc.App.Models.Translation;

internal sealed class TextsCache
{
    public GameTexts Texts { get; set; } = GameTexts.English;

    public string? LoadedKey { get; set; }

    public string? FailedKey { get; set; }

    public long FailedTimestamp { get; set; }
}
