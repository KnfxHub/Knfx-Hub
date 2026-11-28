using System.IO;
using System.Media;
using System.Windows.Media;
using Microsoft.Win32;

namespace KnfxHub.App.Discord;

/// <summary>
/// Plays the application's notification sounds (the Event's callouts and
/// the berries) at the volume set in the settings.
///
/// Windows' SystemSounds cannot be made quieter, so the sound behind
/// "Astérisque" and "Alerte" is looked up in the player's sound scheme
/// and played as a file, like the others. Only when that file cannot be
/// found does the system sound play, at its own volume.
/// </summary>
internal static class NotificationSound
{
    /// <summary>Kept alive while they play: a player let go stops mid-sound.</summary>
    private static readonly List<MediaPlayer> Playing = [];

    /// <summary>From 0 (silent) to 1 (full).</summary>
    public static double Volume { get; set; } = 1;

    private static string? _chosenFile;
    private static bool _chosenAlert;

    /// <summary>The sound picked in the settings, shared by the Event and the berries.</summary>
    public static void Choose(string? file, bool alert)
    {
        _chosenFile = file;
        _chosenAlert = alert;
    }

    /// <summary>Plays the sound picked in the settings, at the volume set there.</summary>
    public static void PlayChosen() => Play(_chosenFile, _chosenAlert);

    /// <param name="file">A .wav or .mp3 to play, or null for a system sound.</param>
    /// <param name="alert">For a system sound: "Alerte" rather than "Astérisque".</param>
    public static void Play(string? file, bool alert = false)
    {
        if (Volume <= 0)
        {
            return;
        }

        try
        {
            file ??= SchemeFile(alert ? "SystemHand" : "SystemAsterisk");

            if (file is not null && File.Exists(file))
            {
                var player = new MediaPlayer { Volume = Volume };
                Playing.Add(player);
                player.MediaEnded += (_, _) => Release(player);
                player.MediaFailed += (_, _) => Release(player);
                player.Open(new Uri(file));
                player.Play();

                return;
            }

            (alert ? SystemSounds.Hand : SystemSounds.Asterisk).Play();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Best effort: a failure here changes nothing the player could act on.
            System.Diagnostics.Debug.WriteLine(exception);
        }
    }

    private static void Release(MediaPlayer player)
    {
        Playing.Remove(player);
        player.Close();
    }

    /// <summary>The file the player's sound scheme gives to a Windows event, if any.</summary>
    private static string? SchemeFile(string soundEvent)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"AppEvents\Schemes\Apps\.Default\" + soundEvent + @"\.Current");

        return key?.GetValue(null) is string path && path.Length > 0
            ? Environment.ExpandEnvironmentVariables(path)
            : null;
    }
}
