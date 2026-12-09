# TravelApp – PBA Database Exam Project

TravelApp is a travel application built with ASP.NET Core and three database technologies:

- SQL Server for relational data.
- MongoDB for document data.
- Neo4j for graph data.

The repository contains the API, business logic, database repositories, SQL scripts and database setup tools.

A local AI feature generates and stores a personal activity recommendation based on a requested city, the user's age and activity history from completed trips.

## Requirements

- .NET 10 SDK.
- Docker Desktop or Docker Engine with Docker Compose.
- Available ports for the local databases.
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

## Configuration

The API uses ASP.NET Core configuration, including:

- `TravelApp.API/appsettings.json`
- `TravelApp.API/appsettings.Development.json` in Development
- .NET user secrets in Development
- Environment variables

Database setup loads the shared base `appsettings.json`, Development user secrets and environment variables through `TravelApp.Configuration`.

The API and setup project use the same user secrets ID.

Configure local values before running setup. To open the secrets file:

```powershell
dotnet user-secrets edit --project TravelApp.API
```

The database setup requires these settings:

| Configuration key | Purpose |
| --- | --- |
| `ConnectionStrings:SqlTravelDb` | SQL connection used by the application. |
| `ConnectionStrings:SqlTravelDbSetup` | SQL connection with setup and migration permissions. |
| `ConnectionStrings:SqlTravelDbMaster` | SQL master connection used during database creation. |
| `ConnectionStrings:MongoTravelDb` | MongoDB connection. |
| `ConnectionStrings:Neo4jTravelDb` | Neo4j connection URI. |
| `DatabaseNames:SqlTravelDb` | SQL database name. |
| `DatabaseNames:MongoTravelDb` | MongoDB database name. |
| `DatabaseNames:Neo4jTravelDb` | Neo4j database name. |
| `Neo4jLogin:Username` | Neo4j username. |
| `Neo4jLogin:Password` | Neo4j password. |

Use values matching `compose.yaml` for local development. The application SQL connection and the setup SQL connection have different responsibilities and may use different credentials.

Environment variables use double underscores instead of colons, for example:

```text
ConnectionStrings__SqlTravelDb
AiRecommendations__Enabled
```

Do not commit user secrets or production credentials.

## Local database setup

Start Docker, then run this command from the repository root:

```powershell
dotnet run --project TravelDb.Setup/TravelDb.Setup.csproj
```

In Development, setup:

1. Starts the database services in `compose.yaml`.
2. Waits for SQL Server.
3. Creates the SQL database if it does not exist.
4. Applies pending SQL scripts through DbUp.
5. Creates a SQL `.bak` backup inside the SQL container.
6. Initializes MongoDB and Neo4j.

Local connection addresses:

| Service | Address |
| --- | --- |
| SQL Server | `localhost,14331` |
| MongoDB | `localhost:27018` |
| Neo4j Browser | `http://localhost:7474` |
| Neo4j Bolt | `bolt://localhost:7687` |

The Compose configuration uses named volumes to preserve database data. Running setup again does not reset existing data.

Local SQL backups are stored inside the SQL container under:

```text
/var/opt/mssql/backup
```

## Run the API

From the repository root:

```powershell
dotnet run --project TravelApp.API/TravelApp.API.csproj --launch-profile https
```

The HTTPS profile uses the Development environment.

- API: `https://localhost:7274`
- Swagger: `https://localhost:7274/swagger/index.html`

If the local HTTPS certificate is not trusted:

```powershell
dotnet dev-certs https --trust
```

## Authentication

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

### Start Ollama

Install Ollama, then download the model:

```powershell
ollama pull qwen3:4b-instruct
```

Ensure Ollama is running at:

```text
http://localhost:11434
```

If it is not already running:

```powershell
ollama serve
```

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

Use `TravelDb.Setup` for the current database setup. The combined file in `docs/One-Full-DB-Schema.sql` does not currently include the AI recommendation table.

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