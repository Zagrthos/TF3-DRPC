using System;

using Tf3Drpc.Core.Services.Monitor;

namespace Tf3Drpc.App.Services.Discord;

/// <summary>
/// The connection to Discord. Disposing it clears the presence.
/// </summary>
internal interface IDiscordService : IPresenceSink, IAsyncDisposable;
