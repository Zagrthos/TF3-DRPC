using System;
using System.Globalization;

using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Services.Translation;

using UIKit;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// The entry point of the Mac Catalyst app.
/// </summary>
internal static class Program
{
    private static void Main(string[] args)
    {
        // The app gains nothing as root, and before UIKit starts there is no window to explain it in.
        if (Environment.IsPrivilegedProcess)
        {
            Console.Error.WriteLine(OwnTexts.Get(OwnText.RunningWithAdministratorRights, CultureInfo.CurrentUICulture));

            return;
        }

        if (MacSingleInstanceService.HandOverToRunningInstance())
            return;

        UIApplication.Main(args, principalClass: null, typeof(AppDelegate));
    }
}
