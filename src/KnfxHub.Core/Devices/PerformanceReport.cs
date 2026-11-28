namespace KnfxHub.Core.Devices;

/// <summary>
/// One tablet's performance test: how fast it answers, how busy its
/// processor is over a few seconds, its memory, heat and free space.
/// Every part may be missing when the tablet does not say.
/// </summary>
/// <param name="LatencyMs">Median time of a trivial command, PC to tablet and back.</param>
/// <param name="Strain">The processor over the test's seconds.</param>
/// <param name="Memory">Android's verdict on its memory.</param>
/// <param name="Battery">Level and heat.</param>
/// <param name="Storage">Free space.</param>
public sealed record PerformanceReport(
    double? LatencyMs,
    PhoneStrain? Strain,
    MemoryReading? Memory,
    BatteryReading? Battery,
    StorageReading? Storage)
{
    /// <summary>True when the tablet answered nothing at all.</summary>
    public bool IsEmpty => LatencyMs is null && Strain is null && Memory is null && Battery is null && Storage is null;
}
