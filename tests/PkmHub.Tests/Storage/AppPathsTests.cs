using PkmHub.Infrastructure.Storage;

namespace PkmHub.Tests.Storage;

public class AppPathsTests
{
    // XDG_DATA_HOME is Linux's: on a Mac, .NET answers ~/Library/Application
    // Support whatever it says.
    [LinuxFact]
    public void Un_dossier_de_donnees_absent_ne_donne_pas_un_chemin_relatif()
    {
        // Seen on 2026-11-05 on a fresh Linux home: without ~/.local/share,
        // .NET answered an empty path and PkmHub wrote its tools, logs and
        // settings into "PkmHub" under whatever folder it was started from.
        var missing = Path.Combine(Path.GetTempPath(), "pkmhub-xdg-" + Guid.NewGuid().ToString("N"));
        var before = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", missing);

        try
        {
            var paths = new AppPaths();

            Assert.True(Path.IsPathRooted(paths.Root), paths.Root);
            Assert.StartsWith(missing, paths.Root, StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable("XDG_DATA_HOME", before);
            if (Directory.Exists(missing))
            {
                Directory.Delete(missing, recursive: true);
            }
        }
    }

    [Fact]
    public void Le_dossier_KnfxHub_est_deplace_sous_le_nouveau_nom()
    {
        var parent = Path.Combine(Path.GetTempPath(), "pkmhub-renommage-" + Guid.NewGuid().ToString("N"));
        var legacy = Path.Combine(parent, "KnfxHub");
        var current = Path.Combine(parent, "PkmHub");
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy, "settings.json"), "{}");

        try
        {
            AppPaths.CarryOverLegacyFolder(legacy, current);

            Assert.False(Directory.Exists(legacy));
            Assert.Equal("{}", File.ReadAllText(Path.Combine(current, "settings.json")));
        }
        finally
        {
            Directory.Delete(parent, recursive: true);
        }
    }

    [Fact]
    public void Un_dossier_PkmHub_existant_n_est_jamais_ecrase()
    {
        var parent = Path.Combine(Path.GetTempPath(), "pkmhub-renommage-" + Guid.NewGuid().ToString("N"));
        var legacy = Path.Combine(parent, "KnfxHub");
        var current = Path.Combine(parent, "PkmHub");
        Directory.CreateDirectory(legacy);
        Directory.CreateDirectory(current);
        File.WriteAllText(Path.Combine(legacy, "settings.json"), "ancien");
        File.WriteAllText(Path.Combine(current, "settings.json"), "nouveau");

        try
        {
            AppPaths.CarryOverLegacyFolder(legacy, current);

            Assert.Equal("nouveau", File.ReadAllText(Path.Combine(current, "settings.json")));
            Assert.True(Directory.Exists(legacy));
        }
        finally
        {
            Directory.Delete(parent, recursive: true);
        }
    }
}
