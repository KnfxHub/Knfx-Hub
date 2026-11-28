using System.Globalization;
using System.Text;
using KnfxHub.Core.Devices;
using KnfxHub.Core.Localization;

namespace KnfxHub.App.ViewModels;

/// <summary>
/// Turns a tablet's performance test into lines a player reads: a mark per
/// measure, good, to watch or bad, then what to do.
/// </summary>
public static class PerformanceText
{
    private const string Good = "✅";
    private const string Watch = "⚠️";
    private const string Bad = "❌";

    public static string For(string name, PerformanceReport? report, bool overWifi)
    {
        var text = new StringBuilder();
        text.AppendLine("■ " + name);

        if (report is null || report.IsEmpty)
        {
            text.AppendLine("   " + Bad + " " + Strings.Get("PerfNoAnswer"));
            return text.ToString().TrimEnd();
        }

        var advice = new List<string>();

        if (report.LatencyMs is { } ms)
        {
            // Each command starts adb on the PC and a shell on the tablet:
            // 50 to 120 ms is the usual cost, by cable as by Wi-Fi.
            var mark = ms < 150 ? Good : ms < 400 ? Watch : Bad;
            Line(text, mark, Strings.Format("PerfLatency", Round(ms)));

            if (mark != Good)
            {
                advice.Add(Strings.Get(overWifi ? "PerfAdviceLatencyWifi" : "PerfAdviceLatencyUsb"));
            }
        }

        if (report.Strain is { } strain)
        {
            var busy = strain.BusyShare * 100;
            var mark = busy < 60 ? Good : busy < 80 ? Watch : Bad;
            Line(text, mark, Strings.Format("PerfCpu", Round(busy), Round(strain.GameShare * 100)));

            if (mark != Good)
            {
                advice.Add(Strings.Get("PerfAdviceCpu"));
            }

            var reclaim = strain.ReclaimCore * 100;
            var reclaimMark = reclaim < 10 ? Good : reclaim < 20 ? Watch : Bad;
            Line(text, reclaimMark, Strings.Format("PerfReclaim", Round(reclaim)));

            if (reclaimMark != Good)
            {
                advice.Add(Strings.Get("PerfAdviceMemory"));
            }

            var days = (int)strain.Uptime.TotalDays;
            var uptimeMark = days < PhoneStrain.LongUptimeDays ? Good : Watch;
            Line(text, uptimeMark, Strings.Format("PerfUptime", days));

            if (uptimeMark != Good)
            {
                advice.Add(Strings.Get("PerfAdviceRestart"));
            }
        }

        if (report.Memory is { } memory)
        {
            var mark = memory.Level switch
            {
                MemoryPressure.Normal => Good,
                MemoryPressure.Moderate => Watch,
                _ => Bad,
            };
            Line(text, mark, Strings.Format("PerfMemory", Gigabytes(memory.AvailableBytes), Strings.Get(memory.Level switch
            {
                MemoryPressure.Normal => "PerfLevelNormal",
                MemoryPressure.Moderate => "PerfLevelModerate",
                MemoryPressure.Low => "PerfLevelLow",
                _ => "PerfLevelCritical",
            })));

            if (mark != Good && !advice.Contains(Strings.Get("PerfAdviceMemory")))
            {
                advice.Add(Strings.Get("PerfAdviceMemory"));
            }
        }

        if (report.Battery is { Celsius: { } celsius })
        {
            var mark = celsius < 38 ? Good : celsius < 43 ? Watch : Bad;
            Line(text, mark, Strings.Format("PerfHeat", Round(celsius)));

            if (mark != Good)
            {
                advice.Add(Strings.Get("PerfAdviceHeat"));
            }
        }

        if (report.Storage is { } storage)
        {
            var gb = storage.FreeBytes / 1_073_741_824.0;
            var mark = gb > 5 ? Good : gb > 2 ? Watch : Bad;
            Line(text, mark, Strings.Format("PerfStorage", Gigabytes(storage.FreeBytes)));

            if (mark != Good)
            {
                advice.Add(Strings.Get("PerfAdviceStorage"));
            }
        }

        if (advice.Count == 0)
        {
            text.AppendLine("   → " + Strings.Get("PerfAllGood"));
        }
        else
        {
            foreach (var line in advice.Distinct())
            {
                text.AppendLine("   → " + line);
            }
        }

        return text.ToString().TrimEnd();
    }

    private static void Line(StringBuilder text, string mark, string what) =>
        text.AppendLine("   " + mark + " " + what);

    private static string Round(double value) => Math.Round(value).ToString("0", CultureInfo.CurrentCulture);

    private static string Gigabytes(long bytes) => (bytes / 1_073_741_824.0).ToString("0.0", CultureInfo.CurrentCulture);
}
