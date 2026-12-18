namespace FlowerShop.Tests.Inventory;

/// <summary>
/// Integration test that needs a real PostgreSQL (xmin concurrency, check constraints).
/// Set GULORA_TEST_PG to a connection string of a disposable database with migrations applied.
/// Without it the test is reported as SKIPPED (never as passed).
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string EnvVar = "GULORA_TEST_PG";
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvVar)))
            Skip = $"{EnvVar} is not set; PostgreSQL integration test not run.";
    }
}
