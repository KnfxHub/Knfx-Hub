namespace KnfxHub.Core.Updates;

/// <summary>
/// Where releases come from.
///
/// A public repository: the application follows its "releases/latest"
/// link, without a token or the API. As long as the repository does
/// not exist, the request returns "nothing to report" and the
/// application knows no more.
///
/// The procedure for releasing is in docs/LIVRAISON.md.
/// </summary>
public static class ReleaseChannel
{
    /// <summary>
    /// The account that hosts the repository, set on 2026-11-28. A name
    /// ending in a hyphen, which GitHub forbids, would find nothing: the
    /// application then never updates itself from anywhere.
    /// </summary>
    public const string Owner = "KnfxHub";

    /// <summary>The repository.</summary>
    public const string Repository = "Knfx-Hub";
}
