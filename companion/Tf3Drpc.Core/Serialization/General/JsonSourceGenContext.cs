using System.Text.Json.Serialization;

using Tf3Drpc.Core.Models.Discord;
using Tf3Drpc.Core.Models.GameLog;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Serialization.GameLog;

namespace Tf3Drpc.Core.Serialization.General;

[JsonSourceGenerationOptions
(
    GenerationMode = JsonSourceGenerationMode.Default,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = false,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    Converters = [typeof(LenientInt64Converter)]
)]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(DiscordCommand))]
[JsonSerializable(typeof(DiscordHandshake))]
[JsonSerializable(typeof(DiscordMessage))]
[JsonSerializable(typeof(ModStatus))]
[JsonSerializable(typeof(PresenceTemplates))]
internal sealed partial class JsonSourceGenContext : JsonSerializerContext;
