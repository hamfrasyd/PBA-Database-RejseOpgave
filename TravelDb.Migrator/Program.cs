
using TravelDb.Migrator.Mapper.MongoMapper;
using TravelDb.Migrator.Services;

const string databaseName = "TravelDb";
const string password = "TravelDB!2026Local";
const string mongoPassword = "Pkf66xhUndl6UqIK";
const string neo4jUsername = "b2026afe";
const string neo4jPassword = "GPV0lR6cnGWKF2omuSy78OUxqh55IlSlqGGG7JtnwGE";
const string neo4jDatabase = "b2026afe";

// SQL Server
var sqlConnectionString =
    $"Server=localhost,1433;" +
    $"Database={databaseName};" +
    $"User Id=sa;" +
    $"Password={password};" +
    $"TrustServerCertificate=True;" +
    $"Encrypt=False;";

// MongoDB
var mongoConnectionString =
    $"mongodb+srv://TravelAppMigrator:{Uri.EscapeDataString(mongoPassword)}" +
    "@travelapp-cluster.pemej3s.mongodb.net/";

// Neo4j
var neo4jUri = "neo4j+s://b2026afe.databases.neo4j.io";

try
{
    Console.WriteLine("TravelDb Migrator\n");

    //Hent alle data fra SQL Server.
    Console.WriteLine("Henter data fra SQL Server...");
    var reader = new SqlSnapshotReader();
    var snapshot = await reader.ReadAsync(sqlConnectionString);

    Console.WriteLine($"SQL: {snapshot.TotalRows} rækker hentet.");

    //Konverter SQL-data til MongoDB-dokumenter.
    Console.WriteLine("Konverterer data til MongoDB...");

    var mongoMapper = new MongoDocumentMapper();
    var collections = mongoMapper.Map(snapshot);

    //Gem dokumenterne i MongoDB.
    Console.WriteLine("Migrerer til MongoDB...");

    var mongoMigrator = new MongoMigrationService(mongoConnectionString);
    await mongoMigrator.MigrateAsync(collections);

    Console.WriteLine("MongoDB-migrering gennemført.");

    //Kontroller MongoDB-migreringen.
    Console.WriteLine("Validerer MongoDB...");

    var validator = new MigrationValidator();
    await validator.ValidateMongoAsync(snapshot, mongoConnectionString);

    Console.WriteLine("MongoDB-validering gennemført.");

    //Migrer SQL-data til Neo4j.
    Console.WriteLine("Migrerer til Neo4j...");

    var neo4jMigrator = new Neo4jMigrationService(neo4jUri, neo4jUsername, neo4jPassword, neo4jDatabase);
    await neo4jMigrator.MigrateAsync(snapshot);

    Console.WriteLine("Neo4j-migrering gennemført.");

    //Alle migreringer er gennemført.
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("\nDatamigreringen er gennemført!");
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
