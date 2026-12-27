using Foundation;

using static Tf3Drpc.App.Platforms.MacCatalyst.ObjCRuntimeUtils;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// The Objective-C target of the menu items. AppKit calls its exported methods.
/// </summary>
[Register("Tf3DrpcMenuTarget")]
internal sealed class MenuTarget(MacTrayService owner) : NSObject
{
    public const string LanguageAction = "languageClicked:";

    /// <summary>
    /// The name of the action method, which takes no sender because AppKit does not ask for one.
    /// </summary>
    public const string SettingsAction = "settingsClicked";
    public const string OpenDataFolderAction = "openDataFolderClicked";
    public const string ExitAction = "exitClicked";

    [Export(LanguageAction)]
    public void LanguageClicked(NSObject sender)
        => owner.OnLanguageClicked(GetInteger(sender.Handle, "tag"));

    [Export(SettingsAction)]
    public void SettingsClicked()
        => owner.OnSettingsClicked();

    [Export(OpenDataFolderAction)]
    public void OpenDataFolderClicked()
        => owner.OnOpenDataFolderClicked();

    [Export(ExitAction)]
    public void ExitClicked()
        => owner.OnExitClicked();
}
