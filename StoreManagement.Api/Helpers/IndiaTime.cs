namespace StoreManagement.Api.Helpers;

/// <summary>
/// Supplies India Standard Time wall-clock values for MySQL DATETIME columns.
/// These values intentionally use DateTimeKind.Unspecified because DATETIME
/// does not store a time-zone marker.
/// </summary>
public static class IndiaTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "India Standard Time" : "Asia/Kolkata");

    public static DateTime Now => DateTime.SpecifyKind(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone),
        DateTimeKind.Unspecified);
}
