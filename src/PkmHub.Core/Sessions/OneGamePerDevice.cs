namespace PkmHub.Core.Sessions;

/// <summary>A game window, by its device and its account key.</summary>
public readonly record struct GameOnDevice(string DeviceId, string Key);

/// <summary>
/// PokeMMO allows one client at a time per device: its support's
/// "tampering-ban" article forbids getting around that with another
/// program, and its staff asked for a distinct device per game instance
/// (2026-11-29). Several accounts can live in several Android profiles of
/// one tablet, but only one of them plays at a time.
/// </summary>
public static class OneGamePerDevice
{
    /// <summary>
    /// True when another account's game already runs on the same device.
    /// The same account, reopened after a lost link, is never blocked.
    /// </summary>
    public static bool IsBlocked(GameOnDevice candidate, IEnumerable<GameOnDevice> running)
    {
        ArgumentNullException.ThrowIfNull(running);

        return running.Any(game =>
            string.Equals(game.DeviceId, candidate.DeviceId, StringComparison.Ordinal)
            && !string.Equals(game.Key, candidate.Key, StringComparison.Ordinal));
    }
}
