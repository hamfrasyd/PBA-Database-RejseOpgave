//bruges til at finde SQL-scripts, der er injiceret i programmet
using TravelDb.Setup.Services;

const string databaseName = "TravelDb";
const string MongoPassword = "Pkf66xhUndl6UqIK";
const string Neo4jUsername = "b2026afe";
const string Neo4jPassword = "GPV0lR6cnGWKF2omuSy78OUxqh55IlSlqGGG7JtnwGE";
const string Neo4jDatabase = "b2026afe";

//sqlServer
var masterConnectionString =
    "Server=pba-travel-server.database.windows.net;" +
    "Database=master;" +
    "Authentication=Active Directory Default;" +
    "Connection Timeout=30;";

var travelDbConnectionString =
    "Server=pba-travel-server.database.windows.net;" +
    $"Database={databaseName};" +
    "Authentication=Active Directory Default;" +
    "Connection Timeout=30;";

//MongoDB
var mongoConnectionString =
    $"mongodb+srv://TravelAppMigrator:{Uri.EscapeDataString(MongoPassword)}" +
    "@travelapp-cluster.pemej3s.mongodb.net/";

//Neo4j
var neo4jUri = "neo4j+s://b2026afe.databases.neo4j.io";

DockerService dockerService = new DockerService();
DatabaseService databaseService = new DatabaseService();
MigrationService migrationService = new MigrationService();

MongoDBService mongoService = new();
Neo4jDBService neo4jService = new();

try
{
    Console.WriteLine("TravelDb setup" + "\n");

    // 1. Start Dcker - container
    Console.WriteLine("Starter SQL Server Docker-container...");
    await dockerService.StartAsync();
    Console.WriteLine("SQL Server Docker-container startet");

    // 2. Vent på SQL Server
    Console.WriteLine("Venter på SQL Server...");
    await databaseService.WaitUntilReadyAsync(masterConnectionString);
    Console.WriteLine("SQL Server er klar.");

    // 3. Opret databasen hvis den ikke findes 
    Console.WriteLine($"Kontrollerer database '{databaseName}'");
    await databaseService.CreateDatabaseIfMissingAsync(masterConnectionString, databaseName);
    Console.WriteLine($"Database '{databaseName}' er klar.");

    // 4. Kør DbUp migrations
    Console.WriteLine("Kører database-scripts...");
    migrationService.Run(travelDbConnectionString); //med docker : travelDbConnectionString
    Console.WriteLine("Databaseopdateringen blev gennemført!");

    // 5. Opret backup af databasen hvis programmet startes med argumentet "backup".
    Console.WriteLine("Starter backup af databasen...");
    const string containerName = "travel-mssql";
    const string backupFolder = "/var/opt/mssql/backup";

    string fileName = $"{databaseName}-{DateTime.Now:yyyyMMdd-HHmmss}.bak";
    string containerPath = $"{backupFolder}/{fileName}";

    Console.WriteLine("Opretter backup...");
    await dockerService.CreateFolderIfMissingAsync(containerName, backupFolder);
    await databaseService.BackupDatabaseAsync(masterConnectionString, databaseName, containerPath);
    Console.WriteLine($"Backup gemt i containeren: {containerPath}");

    // 6. Opsætning færdig
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("Database setup gennemført." + "\n" + "Server: pba-travel-server.database.windows.net" + "\n" + $"Database: {databaseName}" + "\n" + "Login: Active Directory Default");
    Console.ResetColor();

    // 5. Klargør MongoDB
    Console.WriteLine("Klargør MongoDB...");
    await mongoService.InitializeAsync(mongoConnectionString, databaseName);
    Console.WriteLine("MongoDB er klar.");

    // 6. Klargør Neo4j
    Console.WriteLine("Klargør Neo4j...");
    await neo4jService.InitializeAsync(neo4jUri, Neo4jUsername, Neo4jPassword, Neo4jDatabase);
    Console.WriteLine("Neo4j er klar.");

    // Alle databaser er klar
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("Alle tre databaser er klar!");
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