using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace TaxBear.Web.Database;

/// <summary>Fehler der Datenbank hinter den Ausnahmen von EF Core (Task 5.2).</summary>
internal static class DatabaseErrors
{
    /// <summary>
    /// Die Ausnahme von Npgsql: direkt, beim Speichern in einer <see cref="DbUpdateException"/> oder in einer
    /// <see cref="InvalidOperationException"/>, mit der die Ausführungsstrategie von Npgsql vorübergehende Fehler meldet,
    /// etwa eine Datenbank, die nicht erreichbar ist. Sonst <c>null</c>.
    /// </summary>
    public static NpgsqlException? Find(Exception exception) => exception switch
    {
        NpgsqlException npgsql => npgsql,
        DbUpdateException { InnerException: NpgsqlException npgsql } => npgsql,
        InvalidOperationException { InnerException: NpgsqlException npgsql } => npgsql,
        _ => null,
    };
}
