namespace WpfwApi.Tests.Infrastructure;

public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly string _connectionString = TestDatabase.CreateConnectionString();

    public ApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Factory = ApiFactory.ForSqlServer(_connectionString);
        await Factory.MigrateDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        try
        {
            await Factory.DeleteDatabaseAsync();
        }
        finally
        {
            await Factory.DisposeAsync();
        }
    }
}
