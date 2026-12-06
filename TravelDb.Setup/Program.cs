using TravelApp.Configuration;
using TravelDb.Setup.Services;

// Development: local Docker (compose.yaml), including the .bak backup.
// Production: Azure SQL, MongoDB Atlas, and Neo4j Aura. No Docker and no .bak backup.
// dotnet run uses Development. The CI pipeline sets DOTNET_ENVIRONMENT=Production.
AppDatabaseSettings settings = AppConfiguration.Load();
bool isLocalDevelopment = settings.IsDevelopment;
bool isProduction = string.Equals(settings.EnvironmentName, "Production", StringComparison.OrdinalIgnoreCase);

DatabaseService databaseService = new DatabaseService();
MigrationService migrationService = new MigrationService();
MongoDBService mongoService = new();
Neo4jDBService neo4jService = new();

try
{
    Console.WriteLine($"{settings.SqlTravelDbName} setup ({settings.EnvironmentName})" + "\n");

    if (isLocalDevelopment)
    {
        // Local development. Starts the Docker databases and writes a .bak inside the SQL container.
        Console.WriteLine("Local development: starter Docker og tager SQL-backup.");

        DockerService localDocker = new DockerService();
        Console.WriteLine("Starter SQL Server Docker-container...");
        await localDocker.StartAsync();
        Console.WriteLine("SQL Server Docker-container startet");

        Console.WriteLine("Venter på lokal SQL Server...");
        await databaseService.WaitUntilReadyAsync(settings.SqlTravelDbMaster);
        Console.WriteLine("Lokal SQL Server er klar.");

        Console.WriteLine($"Opretter lokal database '{settings.SqlTravelDbName}' hvis den mangler.");
        await databaseService.CreateLocalDatabaseIfMissingAsync(settings.SqlTravelDbMaster, settings.SqlTravelDbName);
        Console.WriteLine($"Lokal database '{settings.SqlTravelDbName}' er klar.");

        Console.WriteLine("Kører database-scripts mod lokal Docker SQL...");
        migrationService.Run(settings.SqlTravelDbSetup);
        Console.WriteLine("Lokale database-scripts er kørt.");

        const string localSqlContainer = "travel-mssql";
        const string localBackupFolder = "/var/opt/mssql/backup";
        string localBackupFile = $"{settings.SqlTravelDbName}-{DateTime.Now:yyyyMMdd-HHmmss}.bak";
        string localBackupPath = $"{localBackupFolder}/{localBackupFile}";

        Console.WriteLine("Opretter lokal SQL-backup...");
        await localDocker.CreateFolderIfMissingAsync(localSqlContainer, localBackupFolder);
        await databaseService.BackupDatabaseAsync(settings.SqlTravelDbMaster, settings.SqlTravelDbName, localBackupPath);
        Console.WriteLine($"Lokal backup gemt i containeren: {localBackupPath}");
    }
    else if (isProduction)
    {
        // Production. The databases already exist in Azure, Atlas, and Aura.
        Console.WriteLine("Production: bruger Azure SQL, MongoDB Atlas og Neo4j Aura. Ingen Docker og ingen .bak-backup.");

        // CD pipeline sets SKIP_AZURE_SQL_MASTER.
        // The GitHub runner is not signed in as the school account,
        // so it cannot open the Azure SQL master database. It logs in as TravelDbAdmin, which exists only inside TravelDb.
        // The first Production setup must be run locally, signed in as the school account that owns the server.
        bool skipSqlMaster = string.Equals(Environment.GetEnvironmentVariable("SKIP_AZURE_SQL_MASTER"), "true", StringComparison.OrdinalIgnoreCase);
        
        if (skipSqlMaster)
        {
            Console.WriteLine("Springer Azure master over. TravelDb findes allerede.");
        }
        else
        {
            Console.WriteLine("Venter på Azure SQL...");
            await databaseService.WaitUntilReadyAsync(settings.SqlTravelDbMaster);
            Console.WriteLine("Azure SQL er klar.");

            Console.WriteLine($"Kontrollerer Azure-database '{settings.SqlTravelDbName}'.");
            await databaseService.CreateProductionDatabaseIfMissingAsync(settings.SqlTravelDbMaster, settings.SqlTravelDbName);
            Console.WriteLine($"Azure-database '{settings.SqlTravelDbName}' er klar.");
        }

        // master can answer while the free database is still resuming from auto-pause.
        Console.WriteLine($"Venter på at '{settings.SqlTravelDbName}' tager imod forbindelser...");
        await databaseService.WaitUntilReadyAsync(settings.SqlTravelDbSetup);
        Console.WriteLine($"Azure-database '{settings.SqlTravelDbName}' tager imod forbindelser.");

        Console.WriteLine("Kører database-scripts mod Azure SQL...");
        migrationService.Run(settings.SqlTravelDbSetup);
        Console.WriteLine("Azure database-scripts er kørt.");
    }
    else
    {
        throw new InvalidOperationException($"Ukendt miljø '{settings.EnvironmentName}'. Brug Development eller Production.");
    }

    // Both environments. The connection strings come from appsettings.Development.json or appsettings.Production.json.
    Console.WriteLine("Klargør MongoDB...");
    await mongoService.InitializeAsync(settings.MongoTravelDb, settings.MongoTravelDbName);
    Console.WriteLine("MongoDB er klar.");

    Console.WriteLine("Klargør Neo4j...");
    await neo4jService.InitializeAsync(
        settings.Neo4jTravelDb,
        settings.Neo4jUsername,
        settings.Neo4jPassword,
        settings.Neo4jTravelDbName);
    Console.WriteLine("Neo4j er klar.");

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"Setup gennemført.\nMiljø: {settings.EnvironmentName}\nDatabase: {settings.SqlTravelDbName}");
    Console.ResetColor();

    return 0;
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("Der opstod en fejl:" + "\n" + ex.Message);
    Console.ResetColor();

    return -1;
}
