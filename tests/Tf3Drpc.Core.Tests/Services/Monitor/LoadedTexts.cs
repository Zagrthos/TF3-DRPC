namespace Tf3Drpc.Core.Tests.Services.Monitor;

internal sealed record class LoadedTexts
{
    public string? GameDirectory { get; init; }

    public required string LanguageCode { get; init; }

    public required string GameLanguageCode { get; init; }
}
