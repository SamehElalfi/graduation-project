using System.Globalization;
using Microsoft.JSInterop;

namespace MediSource.Client.Services;

/// <summary>
/// Manages the active UI culture.
/// Persists the selection to localStorage and reloads the page so Blazor WASM
/// picks up the correct satellite assembly before the host starts.
/// </summary>
public sealed class CultureService(IJSRuntime js)
{
    public const string StorageKey    = "medisource-culture";
    public const string DefaultCulture = "en-US";
    public const string ArabicCulture  = "ar-SA";

    /// <summary>All cultures the app supports.</summary>
    public static readonly IReadOnlyList<(string Code, string Label, string NativeLabel)> Supported =
    [
        ("en-US", "English", "English"),
        ("ar-SA", "Arabic",  "العربية"),
    ];

    public bool IsRtl => CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;

    /// <summary>Instance wrapper so Razor components can access the current culture name without type/property name shadowing.</summary>
    public string CurrentCulture => CultureInfo.CurrentUICulture.Name;

    /// <summary>Switch to a new culture, save it, and reload the page.</summary>
    public async Task SetCultureAsync(string cultureName)
    {
        await js.InvokeVoidAsync("mediSourceCulture.set", cultureName);
        // Reload so Program.cs reads the new culture before the host starts
        await js.InvokeVoidAsync("location.reload");
    }

    /// <summary>Returns the currently active culture name.</summary>
    public static string Current => CultureInfo.CurrentUICulture.Name;
}
