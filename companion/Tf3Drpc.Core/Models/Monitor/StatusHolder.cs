using Tf3Drpc.Core.Structs.Monitor;

namespace Tf3Drpc.Core.Models.Monitor;

/// <summary>
/// Publishes the status struct as one reference, so a reader on another thread never sees a torn value.
/// </summary>
internal sealed class StatusHolder(AppStatus value)
{
    public AppStatus Value { get; } = value;
}
