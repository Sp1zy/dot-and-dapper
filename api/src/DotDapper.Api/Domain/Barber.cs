namespace DotDapper.Api.Domain;

public sealed class Barber
{
    public int Id { get; set; }

    /// <summary>URL-friendly id used by the API and client, e.g. "sofia".</summary>
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public required string Initial { get; set; }
    public required string Color { get; set; }
    public required string TaglineEn { get; set; }
    public required string TaglineSv { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public List<BarberService> Services { get; set; } = [];
    public List<WorkingHours> WorkingHours { get; set; } = [];
}
