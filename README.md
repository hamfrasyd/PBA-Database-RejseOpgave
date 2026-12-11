# TravelApp - PBA Database Exam Project

TravelApp is a travel application built with ASP.NET Core and three database technologies:

- SQL Server for relational data.
- MongoDB for document data.
- Neo4j for graph data.

The repository contains the API, business logic, database repositories, SQL scripts and database setup tools.

A local AI feature generates and stores a personal activity recommendation based on a requested city, the user's age and activity history from completed trips.

## Requirements

- Git.
- .NET 10 SDK.
- Docker Desktop or Docker Engine with Docker Compose.
- Available ports for the local databases (14331, 27018, 7474, 7687, 7274, 11434)
- Ollama with `qwen3:4b-instruct` if AI generation is enabled.

Ollama is optional when working with other features or retrieving existing recommendations.

## Project structure

| Project or folder | Purpose |
| --- | --- |
| `TravelApp.API` | HTTP endpoints, authentication, Swagger and exception handling. |
| `TravelApp.BusinessLogic` | Domain models, DTOs, handlers and interfaces. |
| `TravelApp.DataAccess` | SQL, MongoDB and Neo4j repositories, Unit of Work and Ollama client. |
| `TravelApp.Configuration` | Shared database configuration loading. |
| `TravelDb.Setup` | Database setup and initialization. |
| `TravelDb.Migrator` | Separate database migration executable. |
| `TravelDb.Scripts` | SQL schema, constraints, database logic, permissions and seed data. |
| `docs` | Additional database documentation and SQL files. |
| `Diagrams` | Project diagrams. |
| `postman` / `.postman` | Postman-related files. |

## Local setup

To make the local setup reproducible, we have developed a C# console application called `TravelDb.Setup`.

It uses Docker Compose to start SQL Server, MongoDB and Neo4j. DbUp then applies the SQL scripts, including tables, constraints, stored objects, indexes, test data and database permissions.

MongoDB collections and Neo4j constraints are initialized by setup. Data is subsequently transferred from SQL Server using `TravelDb.Migrator`.

The projects can be run from Visual Studio, Visual Studio Code or a terminal. Run the commands below from the repository root.

### 1. Prerequisites

Install the tools listed under Requirements before running the project.

Start Docker Desktop and ensure it is using Linux containers.

SQL Server, MongoDB and Neo4j do not need to be installed separately.

Optional database tools include SQL Server Management Studio, DataGrip, MongoDB Compass and Neo4j Browser.

Ollama is only required for generating AI activity recommendations. See the AI section below for instructions.

### 2. Clone the repository

```powershell
git clone https://github.com/hamfrasyd/PBA-Database-RejseOpgave.git
cd PBA-Database-RejseOpgave
```

Keep the terminal in this directory for the following commands.

### 3. Configure local connections

The API, setup and migrator share the same User Secrets ID.

Run the following in PowerShell to store the local database settings. These values match the default credentials in `compose.yaml` and the database user scripts.

```powershell
@'
{
  "ConnectionStrings": {
    "SqlTravelDb": "Server=localhost,14331;Database=TravelDb;User Id=TravelAppApi;Password=TravelDb!Api2026;Encrypt=True;TrustServerCertificate=True;",
    "SqlTravelDbSetup": "Server=localhost,14331;Database=TravelDb;User Id=sa;Password=TravelDB!2026Local;Encrypt=True;TrustServerCertificate=True;",
    "SqlTravelDbMaster": "Server=localhost,14331;Database=master;User Id=sa;Password=TravelDB!2026Local;Encrypt=True;TrustServerCertificate=True;",
    "MongoTravelDb": "mongodb://admin:TravelDB!2026Local@localhost:27018/?authSource=admin&replicaSet=rs0&directConnection=true",
    "Neo4jTravelDb": "bolt://localhost:7687"
  },
  "DatabaseNames": {
    "SqlTravelDb": "TravelDb",
    "MongoTravelDb": "TravelDb",
    "Neo4jTravelDb": "neo4j"
  },
  "Neo4jLogin": {
    "Username": "neo4j",
    "Password": "TravelDB!2026Local"
  }
}
'@ | dotnet user-secrets set --project TravelApp.API
```

The API uses the restricted `TravelAppApi` SQL account. Setup and migration use the administrative connection.

MongoDB uses `directConnection=true` because the application runs outside Docker and connects through the published local port.

These settings are for local development. Keep production credentials separate. Environment variables override values from User Secrets and configuration files.

Environment variables use double underscores instead of colons, for example:

```text
ConnectionStrings__SqlTravelDb
AiRecommendations__Enabled
```

Do not commit user secrets or production credentials.

### 4. Set up the databases

With Docker Desktop running, execute:

```powershell
dotnet run --project TravelDb.Setup/TravelDb.Setup.csproj --launch-profile Development
```

In Development, setup:

1. Starts the three database containers through Docker Compose.
2. Waits for the containers to be ready.
3. Creates the SQL database if it does not exist.
4. Applies pending SQL scripts through DbUp.
5. Creates a full SQL backup inside the SQL Server container.
6. Initializes MongoDB collections and Neo4j constraints.

MongoDB is configured as a single-node replica set to support transactions.

When setup finishes successfully, the SQL database is populated with test data. MongoDB and Neo4j are ready for migration.

The containers use named volumes to preserve data between restarts. Running setup again does not reset the databases. DbUp tracks applied scripts; see “DbUp and existing databases” below for upgrade behavior.

SQL backups are stored inside the SQL Server container:

```text
/var/opt/mssql/backup
```

### 5. Migrate the data

Run the migrator after setup:

```powershell
dotnet run --project TravelDb.Migrator/TravelDb.Migrator.csproj --launch-profile Development
```

The migrator reads the SQL data and transforms it into MongoDB documents and Neo4j nodes and relationships.

This is a one-time migration workflow. Subsequent changes made through one database provider are not automatically synchronized with the other databases.

### 5a. Restore database dumps (alternative to migration)

As an alternative to running `TravelDb.Migrator`, MongoDB and Neo4j can be restored using the supplied database dumps.

The dump files are located in the [database-dumps](./database-dumps) folder:

- `mongodb.archive.gz`
- `neo4j.dump`

Complete steps 1–4 before restoring the databases. Run the following commands in PowerShell from the repository root.

> **Warning:** Restoring the dumps overwrites existing data in the affected MongoDB collections and the Neo4j database. Back up any data you want to preserve.

#### Restore MongoDB

Copy the dump into the Docker container:

```powershell
docker cp ./database-dumps/mongodb.archive.gz travel-mongodb:/tmp/mongodb.archive.gz
```

Restore the database:

```powershell
docker exec -it travel-mongodb mongorestore `
    --username admin `
    --authenticationDatabase admin `
    --archive=/tmp/mongodb.archive.gz `
    --gzip `
    --nsInclude="TravelDb.*" `
    --drop
```

Enter the local MongoDB password specified in step 3 when prompted.
**Password for MongoDB**
```txt
TravelDB!2026Local
```

The restored collections can be inspected using MongoDB Compass.

#### Restore Neo4j

Stop Neo4j before restoring the database:

```powershell
docker compose stop neo4j
```

Restore the dump using a temporary container:

```powershell
$dumpDirectory = (Resolve-Path "./database-dumps").Path

docker compose run --rm --no-deps `
    -v "${dumpDirectory}:/backups:ro" `
    neo4j neo4j-admin database load neo4j `
    --from-path=/backups `
    --overwrite-destination=true
```

Once the restore completes successfully, start Neo4j again:

```powershell
docker compose up -d neo4j
```

Open [Neo4j Browser](http://localhost:7474) and verify the restored data:

```cypher
MATCH (n)
RETURN labels(n) AS Labels, count(n) AS Total;
```

Once both databases have been restored, continue to step 6. Running `TravelDb.Migrator` is not required.

### 6. Connect to the databases

Use the following addresses when connecting from your computer:

| Database or tool | Address | Username | Password |
| --- | --- | --- | --- |
| SQL Server | `localhost,14331` | `sa` | `TravelDB!2026Local` |
| MongoDB | `localhost:27018` | `admin` | `TravelDB!2026Local` |
| Neo4j Browser | `http://localhost:7474` | `neo4j` | `TravelDB!2026Local` |
| Neo4j Bolt | `bolt://localhost:7687` | `neo4j` | `TravelDB!2026Local` |

For SQL Server, select **SQL Server Authentication** and open the `TravelDb` database. If required by your client, enable **Trust server certificate** for the local connection.

For MongoDB Compass, use:

```text
mongodb://admin:TravelDB!2026Local@localhost:27018/?authSource=admin&replicaSet=rs0&directConnection=true
```

The local MongoDB database is named `TravelDb`. The Neo4j database is named `neo4j`.

### 7. Run the API

Run the API from the repository root:

```powershell
dotnet run --project TravelApp.API/TravelApp.API.csproj --launch-profile https
```

The HTTPS profile uses the Development environment.

- API: https://localhost:7274
- Swagger: https://localhost:7274/swagger/index.html

If the local HTTPS certificate is not trusted, run:

```powershell
dotnet dev-certs https --trust
```

Use Swagger or Postman to call the endpoints. See the authentication section below for login instructions.

## Authentication

### Demo users

The setup creates two application accounts:

| Username | Password | Application role |
| --- | --- | --- |
| `oliver.test` | `TravelDemo!Oliver2026` | `Admin` |
| `anna.test` | `TravelDemo!Anna2026` | `User` |

These are application roles, separate from the SQL database roles.

### Log in

Log in using an existing account:

```http
POST https://localhost:7274/api/auth/login
Content-Type: application/json
```

```json
{
  "userName": "<your username>",
  "password": "<your password>"
}
```

Use the returned `accessToken` for protected endpoints:

```http
Authorization: Bearer <accessToken>
```

In Postman, choose **Authorization → Bearer Token** and paste only the token into the Token field.

In Development, a JWT signing key is generated at startup if none is configured. Tokens issued with that generated key become invalid when the API restarts; log in again.

## Local AI activity recommendations

The AI feature currently supports SQL only.

It generates one recommendation from activities already stored for the requested city. Its input contains:

- The user's age, calculated from the stored birthday.
- Candidate activities for the requested city.
- Activity history aggregated from completed trips in which the user participated.

The history includes the number of completed trips associated with each activity. It does not prove that the user personally performed or liked an activity.

The model selects a candidate and produces a short Danish explanation. The application validates the result and stores it in `dbo.ActivityRecommendation`.

Stored data includes the user, city, activity, explanation, age at generation, creation time, model name and prompt version.

### Install and start Ollama

Install Ollama on Windows using PowerShell:

```powershell
irm https://ollama.com/install.ps1 | iex
```

After installation, open a new terminal and download the model:

```powershell
ollama pull qwen3:4b-instruct
```

Ollama normally runs in the background on Windows. If it is not running, start it with:

```powershell
ollama serve
```

The application connects to Ollama at `http://localhost:11434`.

### Enable generation locally

The base configuration in `TravelApp.API/appsettings.json` disables generation:

```json
"AiRecommendations": {
  "Enabled": false,
  "Model": "qwen3:4b-instruct"
}
```

The Development configuration enables it:

```json
"AiRecommendations": {
  "Enabled": true
}
```

Generation requires both the Development environment and `AiRecommendations:Enabled` set to `true`.

### Generate and save a recommendation

Send an authenticated request with an empty body:

```http
POST https://localhost:7274/api/cities/1/activity-recommendations
Authorization: Bearer <accessToken>
```

Replace `1` with an existing city ID containing activities.

A successful request returns **201 Created** with the saved recommendation.

The user is identified through the token. No user ID or age is supplied in the request.

### Get the latest saved recommendation

```http
GET https://localhost:7274/api/cities/1/activity-recommendations/latest
Authorization: Bearer <accessToken>
```

Returns **200 OK** with the current user's latest saved recommendation for that city.

This endpoint reads from SQL without calling Ollama. It works when Ollama is stopped or AI generation is disabled.

### Error responses

| Status | Example |
| --- | --- |
| `400 Bad Request` | The city ID is zero or negative, or the city has no candidate activities. |
| `401 Unauthorized` | The request has no valid access token. |
| `404 Not Found` | The requested city does not exist during generation, or no saved recommendation exists during retrieval. |
| `503 Service Unavailable` | Generation is disabled, Ollama is unavailable or the AI request times out. |

## SQL scripts

SQL scripts are organized under `TravelDb.Scripts`:

| Folder | Contents |
| --- | --- |
| `01_Setup` | Tables and user-defined types. |
| `02_Constrains` | Nullability, keys and other constraints. |
| `03_StoredProcedures` | Database operations. |
| `04_StoredFunctions` | Reusable database functions. |
| `05_Triggers` | Automatic reactions to data changes. |
| `06_Views` | Views for common queries. |
| `07_Indexes` | Database indexes. |
| `08_InsertData` | Reference data and sample data. |
| `09_DatabaseUsersAndRoles` | Database users and roles. |
| `10_DatabasePermissions` | Database permissions. |
| `11_Events` | Scheduled jobs. |

The AI recommendation table follows the existing structure: table creation, constraints, indexes and permissions are placed in their corresponding folders.

Use `TravelDb.Setup` for the current database setup.

### DbUp and existing databases

DbUp records successfully executed SQL scripts in `dbo.SchemaVersions`.

```sql
SELECT ScriptName, Applied
FROM dbo.SchemaVersions
ORDER BY Applied, ScriptName;
```

DbUp tracks script names, not changes to their contents:

| Change | Result |
| --- | --- |
| Add a new embedded SQL script | DbUp runs it on the next setup execution. |
| Edit an already executed script | DbUp does not rerun it. |
| Rename or move a script | DbUp may treat it as a new script. |
| Delete a script | Existing database changes are not undone. |

Some SQL files are explicitly excluded from the setup project's embedded resources. Check `TravelDb.Setup.csproj` when verifying which scripts are included.

Changes to the initial setup scripts apply to fresh databases. Existing databases require an explicit upgrade script for changes in scripts already recorded by DbUp.

Do not clear `SchemaVersions` to force a normal upgrade.

## Development and Production

| Area | Development | Production |
| --- | --- | --- |
| Databases | Local Docker services | Azure SQL, MongoDB Atlas and Neo4j Aura |
| Setup | Starts Docker and creates a local SQL backup | Uses cloud databases without local Docker or `.bak` backup |
| AI generation | Available when enabled and Ollama is running | Disabled by the application |
| Saved recommendations | Retrieved from SQL | Can be retrieved from SQL if present |

Production requires the database configuration and JWT settings to be provided through the deployment configuration.

## Manual verification of the AI feature

The following scenarios have been manually checked using Postman:

| Scenario | Observed result |
| --- | --- |
| Generate and save a recommendation | The recommendation is saved and returned. |
| Retrieve the saved recommendation | `200 OK` with the saved ID and content. |
| Retrieve while Ollama is stopped | `200 OK`. |
| Call without a token | `401 Unauthorized`. |
| Retrieve when no recommendation exists for the current user and city | `404 Not Found`. |
| Generate for an unknown city | `404 Not Found`. |
| Generate with city ID `0` | `400 Bad Request`. |
| Generate while Ollama is unavailable | `503 Service Unavailable`. |
| Generate while AI is disabled | `503 Service Unavailable`. |
| Retrieve a saved recommendation while AI is disabled | `200 OK`. |

These checks cover the tested scenarios. Timeout handling is implemented but has not yet been verified with a deliberate timeout test.
