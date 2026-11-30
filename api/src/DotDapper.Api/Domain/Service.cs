namespace DotDapper.Api.Domain;

public sealed class Service
{
    public int Id { get; set; }
    public required string Slug { get; set; }
    public required string NameEn { get; set; }
    public required string NameSv { get; set; }
    public required string DescriptionEn { get; set; }
    public required string DescriptionSv { get; set; }
    public int DurationMinutes { get; set; }
    public int PriceSek { get; set; }
    public int SortOrder { get; set; }

    public List<BarberService> Barbers { get; set; } = [];
}

/// <summary>Which barber can perform which service.</summary>
public sealed class BarberService
{
    public int BarberId { get; set; }
    public Barber? Barber { get; set; }
    public int ServiceId { get; set; }
    public Service? Service { get; set; }
}
