using System;
using System.Diagnostics.CodeAnalysis;

using CommunityToolkit.Mvvm.ComponentModel;

namespace Tf3Drpc.Core.Utilities.General;

/// <summary>
/// Activates the recipients of messages. This is the only place that does, because the activation carries warnings that hold for the base method only.
/// </summary>
internal static class RecipientUtils
{
    /// <summary>
    /// Lets a recipient register its messages. It has to override <see cref="ObservableRecipient.OnActivated"/> without a call of the base method.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode", Justification = "Every recipient registers its messages by their type and never calls the base method, so nothing is looked up by reflection (2026-12-27).")]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = "Every recipient registers its messages by their type and never calls the base method, so no code is generated at run time (2026-12-27).")]
    public static void Activate(ObservableRecipient recipient)
    {
        ArgumentNullException.ThrowIfNull(recipient);
        recipient.IsActive = true;
    }
}
