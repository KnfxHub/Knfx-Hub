namespace KnfxHub.Core;

/// <summary>
/// Product identity. Single point of renaming on the code side.
/// The MSBuild counterpart is in Directory.Build.props (see AGENTS.md).
/// </summary>
public static class ProductInfo
{
    /// <summary>
    /// Name shown in the interface, the installer and the windows.
    /// </summary>
    public const string Name = "Knfx-Hub";

    /// <summary>
    /// Technical identifier without spaces: name of the data folder
    /// and of the executable. Deliberately kept separate from the
    /// displayed name, so that a name change does not move the
    /// user's settings.
    /// </summary>
    public const string Slug = "KnfxHub";

    /// <summary>
    /// Public repository: the bot's identity to Discord, the links to the
    /// changelog, and the Mac's update check. To change it, set
    /// ReleaseChannel.Owner, then Directory.Build.props and
    /// .github/ISSUE_TEMPLATE/config.yml (RepositoryAddressTests checks they agree).
    /// </summary>
    public const string RepositoryUrl = "https://github.com/" + Updates.ReleaseChannel.Owner + "/" + Updates.ReleaseChannel.Repository;

    /// <summary>
    /// False while <see cref="Updates.ReleaseChannel.Owner" /> is still the
    /// placeholder (a name GitHub forbids): the repository does not exist,
    /// and nothing may send the player to it.
    /// </summary>
    public static bool HasRepository => !Updates.ReleaseChannel.Owner.EndsWith('-');

    /// <summary>
    /// Invitation to the community server, reached from the configurator's
    /// footer. Permanent and without a use limit, so it never has to be
    /// shipped again.
    /// </summary>
    public const string DiscordUrl = "";

    /// <summary>Displayed version, fed by the assembly at runtime.</summary>
    public static string Version { get; } =
        typeof(ProductInfo).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .Select(a => a.InformationalVersion.Split('+')[0])
            .FirstOrDefault() ?? "0.0.0";
}
