namespace KnfxHub.Core.Guides;

/// <summary>A written run: what it needs, the team, then the regions in order.</summary>
public sealed record Guide(
    string Title,
    IReadOnlyList<string> Requirements,
    IReadOnlyList<string> Team,
    IReadOnlyList<GuideRegion> Regions);

/// <summary>One region of the run and its steps, in order.</summary>
public sealed record GuideRegion(string Name, IReadOnlyList<GuideStep> Steps);

/// <summary>What a step is.</summary>
public enum GuideStepKind
{
    /// <summary>A fight, with its lead and its turns.</summary>
    Arena,

    /// <summary>An item to move from one Pokémon to another before the next fight.</summary>
    Swap,

    /// <summary>A visit to the Pokémon Center.</summary>
    Heal,
}

/// <summary>
/// One step. An arena carries its number, its lead and its blocks: the one
/// to play by default, then one per "if".
/// </summary>
public sealed record GuideStep(
    GuideStepKind Kind,
    string Id,
    int Number,
    string Title,
    string? Lead,
    string? Tag,
    IReadOnlyList<GuideBlock> Blocks);

/// <summary>Lines to play, under a condition or none.</summary>
public sealed record GuideBlock(string? Condition, IReadOnlyList<GuideLine> Lines);

/// <summary>One line: the turn, "T1", when it names one, and the rest.</summary>
public sealed record GuideLine(string? Turn, string Text);

/// <summary>Reads the guides' one-instruction-per-line text.</summary>
public static class GuideParser
{
    public static Guide Parse(string text)
    {
        var title = string.Empty;
        var requirements = new List<string>();
        var team = new List<string>();
        var regions = new List<GuideRegion>();

        string? regionName = null;
        var steps = new List<GuideStep>();

        // The arena being read.
        string? arenaTitle = null, arenaLead = null, arenaTag = null;
        var blocks = new List<GuideBlock>();
        string? condition = null;
        var lines = new List<GuideLine>();
        var arenaNumber = 0;
        var other = 0;

        void CloseBlock()
        {
            if (condition is not null || lines.Count > 0)
            {
                blocks.Add(new GuideBlock(condition, [.. lines]));
            }

            condition = null;
            lines = [];
        }

        void CloseArena()
        {
            if (arenaTitle is null)
            {
                return;
            }

            CloseBlock();
            steps.Add(new GuideStep(
                GuideStepKind.Arena, $"arene-{arenaNumber}", arenaNumber, arenaTitle, arenaLead, arenaTag, [.. blocks]));
            arenaTitle = arenaLead = arenaTag = null;
            blocks = [];
        }

        void CloseRegion()
        {
            CloseArena();

            if (regionName is not null)
            {
                regions.Add(new GuideRegion(regionName, [.. steps]));
            }

            steps = [];
        }

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();

            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith("==", StringComparison.Ordinal))
            {
                CloseRegion();
                regionName = line[2..].Trim();
            }
            else if (line.StartsWith('#'))
            {
                title = line[1..].Trim();
            }
            else if (line.StartsWith('>'))
            {
                requirements.Add(line[1..].Trim());
            }
            else if (line.StartsWith('@'))
            {
                team.Add(line[1..].Trim());
            }
            else if (line.StartsWith('*'))
            {
                CloseArena();
                var parts = line[1..].Split('|', StringSplitOptions.TrimEntries);
                arenaNumber++;
                arenaTitle = parts[0];
                arenaLead = parts.Length > 1 ? parts[1].Replace(" - ", " · ", StringComparison.Ordinal) : null;
                arenaTag = parts.Length > 2 && parts[2].Length > 0 ? parts[2] : null;
            }
            else if (line.StartsWith('?'))
            {
                CloseBlock();
                condition = line[1..].Trim();
            }
            else if (line.StartsWith('!') || line.StartsWith('+'))
            {
                CloseArena();
                other++;
                var kind = line.StartsWith('!') ? GuideStepKind.Swap : GuideStepKind.Heal;
                steps.Add(new GuideStep(kind, $"etape-{other}", 0, line[1..].Trim(), null, null, []));
            }
            else
            {
                lines.Add(ReadLine(line));
            }
        }

        CloseRegion();

        return new Guide(title, requirements, team, regions);
    }

    /// <summary>"T1 : Gicledo + Explosion" splits into "T1" and the moves.</summary>
    private static GuideLine ReadLine(string line)
    {
        var colon = line.IndexOf(" : ", StringComparison.Ordinal);

        if (colon > 0 && colon <= 8)
        {
            var head = line[..colon].Trim();

            // "Tx", any turn, is the player's own way of writing it.
            if ((head.Length >= 2 && head[0] == 'T' && (head[1..].All(char.IsDigit) || head[1..] == "x")) || head == "Ensuite")
            {
                return new GuideLine(head, line[(colon + 3)..].Trim());
            }
        }

        return new GuideLine(null, line);
    }
}
