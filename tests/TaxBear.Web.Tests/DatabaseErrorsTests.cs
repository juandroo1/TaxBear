using Microsoft.EntityFrameworkCore;

using Npgsql;

using TaxBear.Web.Database;

namespace TaxBear.Web.Tests;

/// <summary>Fehler der Datenbank hinter den Ausnahmen von EF Core, für den Endpunkt der Meldungen und die CLI (Task 5.2).</summary>
public sealed class DatabaseErrorsTests
{
    [Fact]
    public void Finds_the_npgsql_exception_directly_or_wrapped_once()
    {
        var npgsql = new NpgsqlException("Failed to connect to 127.0.0.1:9");

        Assert.Same(npgsql, DatabaseErrors.Find(npgsql));
        Assert.Same(npgsql, DatabaseErrors.Find(new DbUpdateException("Speichern", npgsql)));
        Assert.Same(npgsql, DatabaseErrors.Find(new InvalidOperationException("Vorübergehend", npgsql)));
    }

    [Fact]
    public void Leaves_other_exceptions_alone()
    {
        Assert.Null(DatabaseErrors.Find(new InvalidOperationException("Anderes")));
        Assert.Null(DatabaseErrors.Find(new InvalidOperationException("Anderes", new TimeoutException())));
        Assert.Null(DatabaseErrors.Find(new DbUpdateException("Speichern", new TimeoutException())));
        Assert.Null(DatabaseErrors.Find(new ArgumentException("Argument", new NpgsqlException("x"))));
        Assert.Null(DatabaseErrors.Find(new TimeoutException()));
    }
}
