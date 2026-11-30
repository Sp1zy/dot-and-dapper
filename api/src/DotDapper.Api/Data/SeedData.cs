using DotDapper.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace DotDapper.Api.Data;

/// <summary>
/// Fictional shop data, baked into the initial migration. There's no admin dashboard yet,
/// so this is how barbers, services and schedules get into the database.
/// </summary>
internal static class SeedData
{
    public static void Apply(ModelBuilder b)
    {
        b.Entity<Service>().HasData(
            Svc(1, "classic-cut", "Classic Cut", "Klassisk klippning",
                "Scissor & clipper cut, wash and style.", "Sax- och maskinklippning, tvätt och styling.", 45, 395),
            Svc(2, "skin-fade", "Skin Fade", "Skin Fade",
                "Zero fade blended to perfection.", "Fade från noll med perfekt övergång.", 50, 450),
            Svc(3, "beard-trim", "Beard Trim", "Skäggtrimning",
                "Shape, line-up and beard oil.", "Formning, konturer och skäggolja.", 25, 250),
            Svc(4, "cut-and-beard", "Cut + Beard", "Klipp + skägg",
                "The full works — our most booked.", "Hela paketet — vår mest bokade.", 70, 595),
            Svc(5, "hot-towel-shave", "Hot Towel Shave", "Rakning med varm handduk",
                "Straight razor, hot towels, old-school.", "Rakkniv, varma handdukar, old school.", 40, 395),
            Svc(6, "kids-cut", "Kids Cut", "Barnklippning",
                "Under 12s. Lollipop included.", "Under 12 år. Klubba ingår.", 30, 295));

        b.Entity<Barber>().HasData(
            new Barber { Id = 1, Slug = "vinnie", Name = "Vinnie", Initial = "V", Color = "#c8102e", TaglineEn = "The fade king", TaglineSv = "Fadekungen", SortOrder = 1 },
            new Barber { Id = 2, Slug = "sofia", Name = "Sofia", Initial = "S", Color = "#1d2a44", TaglineEn = "Scissor wizard", TaglineSv = "Saxkonstnären", SortOrder = 2 },
            new Barber { Id = 3, Slug = "ali", Name = "Ali", Initial = "A", Color = "#2c8a74", TaglineEn = "Razor sharp", TaglineSv = "Rakbladsvass", SortOrder = 3 });

        b.Entity<BarberService>().HasData(
            // Vinnie: everything except the shave
            Link(1, 1), Link(1, 2), Link(1, 3), Link(1, 4), Link(1, 6),
            // Sofia: cuts and fades
            Link(2, 1), Link(2, 2), Link(2, 4), Link(2, 6),
            // Ali: beards and shaves
            Link(3, 1), Link(3, 3), Link(3, 4), Link(3, 5));

        var id = 1;
        var hours = new List<WorkingHours>();
        void Add(int barber, DayOfWeek day, string start, string end) =>
            hours.Add(new WorkingHours { Id = id++, BarberId = barber, DayOfWeek = day, Start = TimeOnly.Parse(start), End = TimeOnly.Parse(end) });

        // Vinnie: Mon–Fri, lunch 12–13
        foreach (var d in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            Add(1, d, "09:00", "12:00");
            Add(1, d, "13:00", "17:00");
        }
        // Sofia: Tue–Fri late shift + Saturday
        foreach (var d in new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            Add(2, d, "11:00", "19:00");
        Add(2, DayOfWeek.Saturday, "10:00", "16:00");
        // Ali: Mon, Wed, Thu afternoons + Saturday
        foreach (var d in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Thursday })
            Add(3, d, "12:00", "19:00");
        Add(3, DayOfWeek.Saturday, "10:00", "16:00");

        b.Entity<WorkingHours>().HasData(hours);
    }

    private static Service Svc(int id, string slug, string en, string sv, string descEn, string descSv, int minutes, int price) =>
        new()
        {
            Id = id, Slug = slug, NameEn = en, NameSv = sv, DescriptionEn = descEn, DescriptionSv = descSv,
            DurationMinutes = minutes, PriceSek = price, SortOrder = id,
        };

    private static BarberService Link(int barberId, int serviceId) => new() { BarberId = barberId, ServiceId = serviceId };
}
