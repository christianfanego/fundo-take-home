using Fundo.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Tests.Integration;

/// <summary>
/// WebApplicationFactory over a real temp-file SQLite database (design D4):
/// each factory gets its own database file, so tests are isolated and
/// transaction semantics are real. The app connection string is overridden
/// via host settings; pooling is disabled so the temp file can be deleted.
/// </summary>
public sealed class FundoFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"fundo-test-{Guid.NewGuid():N}.db");

    public string DbPath => _dbPath;

    public string ConnectionString => $"Data Source={_dbPath};Pooling=False";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:FundoDb", ConnectionString);
    }

    /// <summary>
    /// Opens a fresh DbContext against this factory's database for synchronous
    /// post-request assertions. Never awaits background dispatch — there is
    /// none in scope here; the response only returns after SaveChanges commits.
    /// </summary>
    public FundoDbContext OpenDb()
    {
        var options = new DbContextOptionsBuilder<FundoDbContext>()
            .UseSqlite(ConnectionString)
            .Options;
        return new FundoDbContext(options);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (File.Exists(_dbPath))
        {
            File.Delete(_dbPath);
        }
    }
}
