using Microsoft.Data.SqlClient;
using TravelApp.Configuration;
using TravelDb.Migrator.Mapper.MongoMapper;
using TravelDb.Migrator.Services;

// SqlClient 7 keeps Entra login in a separate package. Register it before any Azure SQL connection.
SqlAuthenticationProvider.SetProvider(SqlAuthenticationMethod.ActiveDirectoryDefault,new ActiveDirectoryAuthenticationProvider());

// Development: read Docker SQL and write to Docker MongoDB and Neo4j.
// Production: read Azure SQL and write to MongoDB Atlas and Neo4j Aura.
// dotnet run uses Development. The CI pipeline sets DOTNET_ENVIRONMENT=Production.
// Run TravelDb.Setup first so the databases exist.
AppDatabaseSettings settings = AppConfiguration.Load();
bool isLocalDevelopment = settings.IsDevelopment;
bool isProduction = string.Equals(settings.EnvironmentName, "Production", StringComparison.OrdinalIgnoreCase);

try
{
    string sqlSourceLabel;
    string mongoTargetLabel;
    string neo4jTargetLabel;

    Console.WriteLine($"{settings.SqlTravelDbName} Migrator ({settings.EnvironmentName})\n");

    if (isLocalDevelopment)
    {
        // Local development. appsettings.Development.json points at compose.yaml.
        Console.WriteLine("Local development: Docker SQL til Docker MongoDB og Neo4j.");
        sqlSourceLabel = "lokal Docker SQL";
        mongoTargetLabel = "lokal Docker MongoDB";
        neo4jTargetLabel = "lokal Docker Neo4j";
    }
    else if (isProduction)
    {
        // Production. appsettings.Production.json points at Azure SQL, Atlas, and Aura.
        Console.WriteLine("Production: Azure SQL til MongoDB Atlas og Neo4j Aura. Ingen Docker.");
        sqlSourceLabel = "Azure SQL";
        mongoTargetLabel = "MongoDB Atlas";
        neo4jTargetLabel = "Neo4j Aura";
    }
    else
    {
        throw new InvalidOperationException($"Ukendt miljø '{settings.EnvironmentName}'. Brug Development eller Production.");
    }

    Console.WriteLine($"Henter data fra {sqlSourceLabel}...");
    var reader = new SqlSnapshotReader();
    var snapshot = await reader.ReadAsync(settings.SqlTravelDbSetup);

    Console.WriteLine($"SQL: {snapshot.TotalRows} rækker hentet.");

    Console.WriteLine($"Konverterer data til {mongoTargetLabel}...");
    var mongoMapper = new MongoDocumentMapper();
    var collections = mongoMapper.Map(snapshot);

    Console.WriteLine($"Migrerer til {mongoTargetLabel}...");
    var mongoMigrator = new MongoMigrationService(settings.MongoTravelDb, settings.MongoTravelDbName);
    await mongoMigrator.MigrateAsync(collections);
    Console.WriteLine($"{mongoTargetLabel} er opdateret.");

    Console.WriteLine($"Validerer {mongoTargetLabel}...");
    var validator = new MigrationValidator();
    await validator.ValidateMongoAsync(snapshot, settings.MongoTravelDb, settings.MongoTravelDbName);
    Console.WriteLine($"{mongoTargetLabel} er valideret.");

    Console.WriteLine($"Migrerer til {neo4jTargetLabel}...");
    var neo4jMigrator = new Neo4jMigrationService(
        settings.Neo4jTravelDb,
        settings.Neo4jUsername,
        settings.Neo4jPassword,
        settings.Neo4jTravelDbName);
    await neo4jMigrator.MigrateAsync(snapshot);
    Console.WriteLine($"{neo4jTargetLabel} er opdateret.");

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"\nDatamigreringen er gennemført.\nMiljø: {settings.EnvironmentName}");
    Console.ResetColor();

    return 0;
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Migreringen fejlede:\n{ex}");
    Console.ResetColor();

    return -1;
}
