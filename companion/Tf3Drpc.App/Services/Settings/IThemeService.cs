namespace Tf3Drpc.App.Services.Settings;

/// <summary>
/// Gives the settings window the theme that the user chose.
/// </summary>
internal interface IThemeService
{
    /// <summary>
    /// Applies the current theme and follows every change of the settings from then on.
    /// </summary>
    public void Attach();
}
