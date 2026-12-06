using Microsoft.Data.SqlClient;

namespace TravelDb.Setup.Services;

//DatabaseService er ansvarlig for at håndtere database-relaterede operationer, såsom at vente på, at SQL Server er klar, og oprette databasen, hvis den mangler.
/// <summary>Waits for SQL Server, creates the database, and backs it up.</summary>
public class DatabaseService
{
    /// <summary>Tries to connect to SQL Server until it answers, or 3 minutes have passed.</summary>
    /// <param name="connectionString">The SQL Server connection string.</param>
    /// <exception cref="TimeoutException">Thrown when SQL Server is not ready within 3 minutes.</exception>
    // A new SQL container copies and upgrades its system databases before it accepts logins.
    // Docker reports the container as Running before that work is finished.
    public async Task WaitUntilReadyAsync(string connectionString)
    {
        TimeSpan timeout = TimeSpan.FromMinutes(3);
        DateTime startTime = DateTime.UtcNow;
        string? lastError = null;

        while (DateTime.UtcNow - startTime < timeout)
        {
            try
            {
                await using SqlConnection connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                return;
            }
            catch (SqlException ex)
            {
                lastError = ex.Message;
                await Task.Delay(2000);
            }
        }

        string detail = lastError is null ? "" : " Sidste fejl: " + lastError;
        throw new TimeoutException("SQL Server blev ikke klar inden for 3 minutter." + detail);
    }

    /// <summary>Creates the local Docker database when it does not already exist.</summary>
    /// <param name="masterConnectionString">A connection string for the local master database.</param>
    /// <param name="databaseName">The local database to create.</param>
    // Local Docker only. Contained users are required for CREATE USER WITH PASSWORD.
    public async Task CreateLocalDatabaseIfMissingAsync(string masterConnectionString, string databaseName)
    {
        await using SqlConnection connection = new SqlConnection(masterConnectionString);
        await connection.OpenAsync();

        const string localSql = """
            EXEC sys.sp_configure 'contained database authentication', 1;
            RECONFIGURE;

            IF DB_ID(@DatabaseName) IS NULL
            BEGIN
                DECLARE @CreateSql NVARCHAR(MAX) =
                    N'CREATE DATABASE ' + QUOTENAME(@DatabaseName) + N' CONTAINMENT = PARTIAL';

                EXEC(@CreateSql);
            END
            ELSE
            BEGIN
                DECLARE @AlterSql NVARCHAR(MAX) =
                    N'ALTER DATABASE ' + QUOTENAME(@DatabaseName) + N' SET CONTAINMENT = PARTIAL';

                EXEC(@AlterSql);
            END
            """;

        await using SqlCommand command = new SqlCommand(localSql, connection);
        command.Parameters.AddWithValue("@DatabaseName", databaseName);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Creates the Azure SQL database when it does not already exist.</summary>
    /// <param name="masterConnectionString">A connection string for the Azure master database.</param>
    /// <param name="databaseName">The Azure database to create.</param>
    // Production only. Azure SQL Database is already contained, so this does not set containment.
    public async Task CreateProductionDatabaseIfMissingAsync(string masterConnectionString, string databaseName)
    {
        await using SqlConnection connection = new SqlConnection(masterConnectionString);
        await connection.OpenAsync();

        // DB_ID() returns NULL in Azure SQL master for every database except master.
        const string productionSql = """
            IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = @DatabaseName)
            BEGIN
                DECLARE @CreateSql NVARCHAR(MAX) =
                    N'CREATE DATABASE ' + QUOTENAME(@DatabaseName);

                EXEC(@CreateSql);
            END
            """;

        await using SqlCommand command = new SqlCommand(productionSql, connection);
        command.Parameters.AddWithValue("@DatabaseName", databaseName);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Makes a full backup of the database. The file is written inside the SQL Server container.</summary>
    /// <param name="masterConnectionString">A connection string for the master database.</param>
    /// <param name="databaseName">The database to back up.</param>
    /// <param name="backupFilePath">The backup file path inside the SQL Server container.</param>
    public async Task BackupDatabaseAsync(string masterConnectionString, string databaseName, string backupFilePath)
    {
        // Opretter en forbindelse til master-databasen
        await using SqlConnection connection = new SqlConnection(masterConnectionString);

        // Udskriver STATS-beskeder, som viser progressen af backup-operationen
        connection.InfoMessage += (_, e) => Console.WriteLine(e.Message);
        await connection.OpenAsync();

        string safeName = databaseName.Replace("]", "]]");

        string backupDatabaseSql = $"""
        BACKUP DATABASE [{safeName}]
        TO DISK = @BackupPath
        WITH FORMAT, INIT, CHECKSUM, STATS = 10,
             NAME = @BackupName;
        """;

        await using SqlCommand command = new SqlCommand(backupDatabaseSql, connection);

        command.CommandTimeout = 1800; // Timeout på 30 min

        command.Parameters.AddWithValue("@BackupPath", backupFilePath);
        command.Parameters.AddWithValue("@BackupName", $"{databaseName}-full-{DateTime.Now:yyyyMMdd-HHmmss}");

        await command.ExecuteNonQueryAsync();
    }
}