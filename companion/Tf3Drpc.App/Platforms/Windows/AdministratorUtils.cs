using System;
using System.Globalization;
using System.Runtime.InteropServices;

using Tf3Drpc.App.Constants;
using Tf3Drpc.Core.Enums;
using Tf3Drpc.Core.Resources;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// Keeps the app from running with administrator rights on Windows.
/// </summary>
internal static partial class AdministratorUtils
{
    private const uint MessageBoxOk = 0x0;
    private const uint MessageBoxIconWarning = 0x30;

    /// <summary>
    /// Tells the user why the app does not run with administrator rights and ends the process, when it has them.
    /// </summary>
    /// <remarks>
    /// An elevated app gains nothing and would refuse a Discord that is not elevated, because the owner check of the pipe compares the elevation too.
    /// </remarks>
    public static void ExitIfRunningAsAdministrator()
    {
        if (!Environment.IsPrivilegedProcess)
            return;

        string text = OwnTexts.Get(OwnText.RunningWithAdministratorRights, CultureInfo.CurrentUICulture);
        _ = MessageBox(0, text, AppConstants.ApplicationName, MessageBoxOk | MessageBoxIconWarning);
        Environment.Exit(1);
    }

    [LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int MessageBox(nint owner, string text, string caption, uint type);
}
