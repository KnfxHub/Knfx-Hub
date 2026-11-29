using PkmHub.Core;
using PkmHub.Core.Storage;

namespace PkmHub.Infrastructure.Storage;

/// <summary>
/// Implementation anchored on <c>%LOCALAPPDATA%</c>. The root is
/// configurable so that tests write to a temporary folder.
/// </summary>
public sealed class AppPaths : IAppPaths
{
    public AppPaths(string? root = null)
    {
        // Create: on a fresh Linux home without ~/.local/share, .NET answers
        // an empty path, and everything landed under the working folder.
        // Always there on Windows.
        var localData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
        Root = root ?? Path.Combine(localData, ProductInfo.Slug);

        if (root is null)
        {
            CarryOverLegacyFolder(Path.Combine(localData, ProductInfo.LegacySlug), Root);
        }

        SettingsFile = Path.Combine(Root, "settings.json");
        DevicesFile = Path.Combine(Root, "devices.json");
        ProfilesFile = Path.Combine(Root, "profiles.json");
        CacheDirectory = Path.Combine(Root, "cache");
        LogsDirectory = Path.Combine(Root, "logs");
        ToolsDirectory = Path.Combine(Root, "tools");
        UpdatesDirectory = Path.Combine(Root, "updates");
        WebViewDirectory = Path.Combine(Root, "webview");
    }

    public string Root { get; }
    public string SettingsFile { get; }
    public string DevicesFile { get; }
    public string ProfilesFile { get; }
    public string CacheDirectory { get; }

    public string LogsDirectory { get; }
    public string ToolsDirectory { get; }
    public string UpdatesDirectory { get; }
    public string WebViewDirectory { get; }

    /// <summary>
    /// The application was called KnfxHub until 2026-11-29. Its folder is
    /// moved once, whole, so that settings, devices, profiles and the
    /// player's pictures follow the new name. Nothing is moved when the
    /// new folder already exists: it is never overwritten.
    /// </summary>
    public static void CarryOverLegacyFolder(string legacy, string current)
    {
        try
        {
            if (Directory.Exists(legacy) && !Directory.Exists(current))
            {
                Directory.Move(legacy, current);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A locked file: the old folder stays where it is and a fresh
            // configuration is created, as on a first start.
        }
    }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(CacheDirectory);
        Directory.CreateDirectory(LogsDirectory);
        Directory.CreateDirectory(ToolsDirectory);
        Directory.CreateDirectory(UpdatesDirectory);
        Directory.CreateDirectory(WebViewDirectory);
    }
}
