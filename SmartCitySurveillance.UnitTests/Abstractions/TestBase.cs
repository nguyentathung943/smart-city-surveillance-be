namespace SmartCitySurveillance.UnitTests.Abstractions;

/// <summary>
/// Provide Abstract Base Class for unit tests (SQLite in-memory)
/// </summary>
public abstract class TestBase : IDisposable
{
    protected readonly ServiceProvider Provider;
    private readonly SqliteConnection _connection;
    protected virtual bool IsSeed => false;

    protected TestBase()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Cache=Shared");
        _connection.Open();

        var services = new ServiceCollection();

        services.AddLogging(b => b.AddDebug().AddConsole());

        var dbOptions = new DbContextOptionsBuilder<ApplicationDBContext>()
            .UseSqlite(_connection)
            .EnableSensitiveDataLogging()
            .Options;

        var db = new ApplicationDBContext(dbOptions, isSeed: IsSeed);

        // Create schema and enforce FKs once
        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw("PRAGMA foreign_keys = ON;");

        services.AddSingleton(db);

        ConfigureServices(services);

        Provider = services.BuildServiceProvider();
    }

    protected virtual void ConfigureServices(IServiceCollection services) 
    {
    
    }

    public void Dispose()
    {
        Provider.Dispose();
        _connection.Dispose(); // closes and frees the in-memory DB
    }

    protected ApplicationDBContext GetDBContext() =>
        Provider.GetRequiredService<ApplicationDBContext>();
}
