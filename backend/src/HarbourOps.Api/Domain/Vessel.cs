namespace HarbourOps.Api.Domain;

public class Vessel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>7-digit IMO number, unique per vessel.</summary>
    public string ImoNumber { get; set; } = string.Empty;

    public VesselType Type { get; set; }
    public string HomePort { get; set; } = string.Empty;

    public List<MaintenanceTask> Tasks { get; set; } = new();
}

public enum VesselType
{
    Tug,
    Barge,
    OffshoreSupply,
    Ferry,
    Workboat
}
