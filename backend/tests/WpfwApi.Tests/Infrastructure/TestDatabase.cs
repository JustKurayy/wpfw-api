using Microsoft.Data.SqlClient;

namespace WpfwApi.Tests.Infrastructure;

internal static class TestDatabase
{
    public static string CreateConnectionString()
    {
        var settings = Environment.GetEnvironmentVariable("WPFW_TEST_SQL")
            ?? "Server=localhost\\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True";
        return new SqlConnectionStringBuilder(settings)
        {
            InitialCatalog = $"WpfwPortfolioTests_{Guid.NewGuid():N}"
        }.ConnectionString;
    }
}
