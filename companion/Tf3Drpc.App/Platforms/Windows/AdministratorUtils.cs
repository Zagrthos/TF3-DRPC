using System;
using System.Globalization;
using System.Security.Principal;

using Tf3Drpc.App.Constants;
using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Services.Translation;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// Keeps the app from running with administrator rights that UAC granted on request on Windows.
/// </summary>
internal static class AdministratorUtils
{
    /// <summary>
    /// Tells the user why the app does not run as administrator and ends the process, when UAC elevated it on request.
    /// </summary>
    public static void ExitIfRunningAsAdministrator()
    {
        // An elevated app would refuse a Discord that is not elevated, because the owner check of the pipe compares the elevation too.
        // With UAC off or on the built-in Administrator account every program, Discord included, has full rights, so the check still matches.
        if (!IsElevatedOnRequest())
            return;

        string text = OwnTexts.Get(OwnText.RunningWithAdministratorRights, CultureInfo.CurrentUICulture);
        _ = PInvoke.MessageBox(HWND.Null, text, AppConstants.ApplicationName, MESSAGEBOX_STYLE.MB_ICONWARNING);
        Environment.Exit(1);
    }

    /// <summary>
    /// Tells whether the token is the one of "Run as administrator" under UAC. The default type (UAC off, built-in Administrator) and the limited type (a normal start) pass.
    /// </summary>
    private static bool IsElevatedOnRequest()
    {
        using WindowsIdentity current = WindowsIdentity.GetCurrent();
        TOKEN_ELEVATION_TYPE type;
        bool isRead;

        // The type of the value depends on what the call asks for, so Windows takes only a pointer to it.
#pragma warning disable S6640 // The call has no form without a pointer, and the size beside it is the size of the variable (2026-12-27)
        unsafe
        {
            isRead = PInvoke.GetTokenInformation(current.AccessToken, TOKEN_INFORMATION_CLASS.TokenElevationType, &type, sizeof(TOKEN_ELEVATION_TYPE), out _);
        }
#pragma warning restore S6640

        return isRead && (type is TOKEN_ELEVATION_TYPE.TokenElevationTypeFull);
    }
}
