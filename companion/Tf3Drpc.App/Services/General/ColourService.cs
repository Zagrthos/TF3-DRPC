using System;

using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

using Tf3Drpc.App.Constants;
using Tf3Drpc.Core.Services.General;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Puts each colour of the program into the resources under its name, for the light or dark theme and for more contrast. The views take it as a <c language="text">DynamicResource</c>.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-12-28)
internal sealed class ColourService(IContrastService contrast, IMainThreadService mainThread) : IColourService
#pragma warning restore CA1812
{
    private readonly IContrastService _contrast = contrast;
    private readonly IMainThreadService _mainThread = mainThread;

    public void Attach()
    {
        if (Application.Current is not Application application)
            return;

        // MAUI holds this handler weakly, and it lives as long as this service, which the application holds.
        application.RequestedThemeChanged += (_, _) => Apply();
        _contrast.Changed += (_, _) => _mainThread.Post(Apply);
        Apply();
    }

    private static Color Find(ResourceDictionary resources, string key)
        => resources[key] as Color ?? throw new InvalidOperationException($"The resource {key} is not a colour.");

    private void Apply()
    {
        if (Application.Current is not Application application)
            return;

        ResourceDictionary resources = application.Resources;
        string theme = (application.RequestedTheme is AppTheme.Dark)
            ? ColourConstants.DarkSuffix
            : ColourConstants.LightSuffix;

        for (int i = 0; i < ColourConstants.Names.Length; i++)
        {
            string name = ColourConstants.Names[i];

            resources[name] = (_contrast.IsOn)
                ? _contrast.GetSystemColour(name) ?? Find(resources, name + ColourConstants.ContrastSuffix + theme)
                : Find(resources, name + theme);
        }
    }
}
