using Avalonia.Controls;
using Avalonia.Controls.Platform;
using System;

namespace VPet_Simulator.MutiPlatform;

/// <summary>
/// Lets the pet move past the screen edges on GNOME (XWayland).
/// </summary>
/// <remarks>
/// Mutter pushes normal X11 windows back into the work area but leaves DOCK windows alone.
/// A dock is always above other windows, so the type is only used while Topmost is on.
/// Do not use it on windows with a text box: Mutter does not focus a dock when it is clicked.
/// </remarks>
internal static class GnomeEdge
{
    private static readonly bool IsGnome = OperatingSystem.IsLinux()
        && (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "").Contains("GNOME", StringComparison.OrdinalIgnoreCase);

    public static void Attach(Window window)
    {
        if (!IsGnome)
            return;
        Apply();
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == Window.TopmostProperty)
                Apply();
        };

        void Apply() => X11Properties.SetNetWmWindowType(window,
            window.Topmost ? X11NetWmWindowType.Dock : X11NetWmWindowType.Normal);
    }
}
