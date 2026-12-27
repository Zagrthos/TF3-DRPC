using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Principal;

using Microsoft.Win32.SafeHandles;

using Tf3Drpc.App.Constants;
using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Services.Translation;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// Keeps the app from running with administrator rights that UAC granted on request on Windows.
/// </summary>
internal static partial class AdministratorUtils
{
    private const uint MessageBoxOk = 0x0;
    private const uint MessageBoxIconWarning = 0x30;
    private const int TokenElevationTypeClass = 18;
    private const int TokenElevationTypeFull = 2;
    private const uint TokenElevationTypeBytes = 4;

    /// <summary>
    /// Tells the user why the app does not run as administrator and ends the process, when UAC elevated it on request.
    /// </summary>
    /// <remarks>
    /// An elevated app would refuse a Discord that is not elevated, because the owner check of the pipe compares the elevation too.
    /// With UAC off or on the built-in Administrator account every program, Discord included, has full rights, so the check still matches and the app runs.
    /// </remarks>
    public static void ExitIfRunningAsAdministrator()
    {
        if (!IsElevatedOnRequest())
            return;

        string text = OwnTexts.Get(OwnText.RunningWithAdministratorRights, CultureInfo.CurrentUICulture);
        _ = MessageBox(0, text, AppConstants.ApplicationName, MessageBoxOk | MessageBoxIconWarning);
        Environment.Exit(1);
    }

    // TokenElevationTypeFull is the token of "Run as administrator" under UAC; the default type (UAC off, built-in
    // Administrator) and the limited type (a normal start) pass.
    private static bool IsElevatedOnRequest()
    {
        using WindowsIdentity current = WindowsIdentity.GetCurrent();

        return GetTokenInformation(current.AccessToken, TokenElevationTypeClass, out int elevationType, TokenElevationTypeBytes, out _) &&
            (elevationType is TokenElevationTypeFull);
    }

    [LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int MessageBox(nint owner, string text, string caption, uint type);

    [LibraryImport("advapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetTokenInformation(SafeAccessTokenHandle tokenHandle, int informationClass, out int information, uint informationLength, out uint returnLength);
}
