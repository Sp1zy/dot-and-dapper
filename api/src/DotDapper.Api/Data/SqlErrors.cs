using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DotDapper.Api.Data;

/// <summary>Recognises the SQL Server errors the app turns into friendly answers.</summary>
public static class SqlErrors
{
    private static bool IsUniqueViolation(DbUpdateException ex, string indexName) =>
        ex.InnerException is SqlException { Number: 2627 or 2601 } sql && sql.Message.Contains(indexName);

    /// <summary>Another booking or time off already holds one of the barber's slots (primary key of BookingSlots).</summary>
    public static bool IsSlotConflict(DbUpdateException ex) => IsUniqueViolation(ex, "PK_BookingSlots");

    public static bool IsPublicCodeClash(DbUpdateException ex) => IsUniqueViolation(ex, "IX_Bookings_PublicCode");

    public static bool IsDeadlock(DbUpdateException ex) => ex.InnerException is SqlException { Number: 1205 };
}
