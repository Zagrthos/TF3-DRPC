namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Gives the views the colours of the program that apply now.
/// </summary>
internal interface IColourService
{
    /// <summary>
    /// Puts the colours into the resources and follows every change of the theme and the contrast from then on.
    /// </summary>
    public void Attach();
}
