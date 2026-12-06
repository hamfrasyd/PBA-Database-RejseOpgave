# Configuration

`appsettings.json` indeholder kun logging og `AllowedHosts`. `appsettings.Development.json` og `appsettings.Production.json` er tomme `{}`. Alle database- og JWT-værdier ligger uden for git, i ét af tre lagre. Nøglen hedder det samme alle steder. Kun tegnet mellem leddene skifter.

| Lager | Hvornår | Tegn |
|---|---|---|
| dotnet user secrets | Development på en pc | kolon, `ConnectionStrings:SqlTravelDb` |
| Miljøvariabel | Azure og GitHub Actions | to understreg, `ConnectionStrings__SqlTravelDb` |
| GitHub-secret | kun navnet på secreten | `SQL_TRAVELDB`, som CD kopierer over i miljøvariablen |

## Rækkefølge

[AppConfiguration.Load](../TravelApp.Configuration/AppConfiguration.cs) læser i denne rækkefølge:

1. `DOTNET_ENVIRONMENT`, ellers `ASPNETCORE_ENVIRONMENT`, ellers `Development`.
2. `appsettings.json`.
3. `appsettings.{miljø}.json`. Begge filer skal findes. De må være tomme.
4. User secrets, kun når miljøet er `Development`.
5. Miljøvariabler. De vinder over JSON og over user secrets.

UserSecretsId `7f4c2a91-6e38-4b15-9d70-c1a8e5f24b63` står i API-, Setup- og Migrator-projektet. Id'et er ikke hemmeligt og må ligge i git. Det navngiver mappen på den enkelte pc:

```text
%APPDATA%\Microsoft\UserSecrets\7f4c2a91-6e38-4b15-9d70-c1a8e5f24b63\secrets.json
```

`dotnet user-secrets set` skriver kun til den fil. Et push sender den ikke med. En klassekammerat får den samme id og en tom mappe og skal køre kommandoerne selv.

Sæt ikke produktionsværdier som permanente Windows-miljøvariabler. De læses til sidst og overskriver Development, også når user secrets er sat.

API'en indlæser selv user secrets i Development, fordi web-SDK'et gør det, når `UserSecretsId` er sat. Setup og Migrator gør det gennem `AppConfiguration`.

## Hvem læser hvad

| .NET-nøgle | Miljøvariabel | GitHub-secret | Azure app setting | Hvem |
|---|---|---|---|---|
| `ConnectionStrings:SqlTravelDb` | `ConnectionStrings__SqlTravelDb` | `SQL_TRAVELDB` | samme miljøvariabel | API, og Setup kræver den |
| `ConnectionStrings:SqlTravelDbSetup` | `ConnectionStrings__SqlTravelDbSetup` | `SQL_TRAVELDB_SETUP` | sættes ikke | Setup og Migrator |
| `ConnectionStrings:SqlTravelDbMaster` | `ConnectionStrings__SqlTravelDbMaster` | `SQL_TRAVELDB_MASTER` | sættes ikke | Setup. CD springer brugen over, men `Load()` kræver stadig nøglen |
| `ConnectionStrings:MongoTravelDb` | `ConnectionStrings__MongoTravelDb` | `MONGO_TRAVELDB` | samme miljøvariabel | Setup, Migrator og API |
| `ConnectionStrings:Neo4jTravelDb` | `ConnectionStrings__Neo4jTravelDb` | `NEO4J_TRAVELDB` | samme miljøvariabel | Setup, Migrator og API |
| `DatabaseNames:SqlTravelDb` | `DatabaseNames__SqlTravelDb` | `SQL_DATABASE_NAME` | sættes ikke | Setup og Migrator |
| `DatabaseNames:MongoTravelDb` | `DatabaseNames__MongoTravelDb` | `MONGO_DATABASE_NAME` | sættes ikke | Setup og Migrator |
| `DatabaseNames:Neo4jTravelDb` | `DatabaseNames__Neo4jTravelDb` | `NEO4J_DATABASE_NAME` | sættes ikke | Setup og Migrator |
| `Neo4jLogin:Username` | `Neo4jLogin__Username` | `NEO4J_USERNAME` | sættes ikke | Setup og Migrator |
| `Neo4jLogin:Password` | `Neo4jLogin__Password` | `NEO4J_PASSWORD` | sættes ikke | Setup og Migrator |
| `Jwt:Issuer` | `Jwt__Issuer` | sættes ikke | `Jwt__Issuer` | API |
| `Jwt:Audience` | `Jwt__Audience` | sættes ikke | `Jwt__Audience` | API |
| `Jwt:SigningKey` | `Jwt__SigningKey` | sættes ikke | `Jwt__SigningKey` | API. I Development laves nøglen i koden, hvis den mangler |
| | `ASPNETCORE_ENVIRONMENT` | sættes ikke | `Production` | API på Azure |
| | `DOTNET_ENVIRONMENT` | sat i workflowet til `Production` | sættes ikke | Setup og Migrator i CD |
| | `SKIP_AZURE_SQL_MASTER` | sat i workflowet til `true` | sættes ikke | Setup i CD |
| | | `AZURE_WEBAPP_PUBLISH_PROFILE` | sættes ikke | kun deploy-trinnet |

`SQL_TRAVELDB_MASTER` skal findes i GitHub, selv om CD sætter `SKIP_AZURE_SQL_MASTER=true`. `Load()` kaster, hvis nøglen er tom, før Setup når frem til det if.

## Development på en pc

Kør fra solution-roden, der hvor mappen `TravelApp.API` ligger. `<solutionRoot>` er stien til din egen klon:

```powershell
cd <solutionRoot>
```

```powershell
dotnet user-secrets set "ConnectionStrings:SqlTravelDb" "Server=localhost,14331;Database=TravelDb;User Id=sa;Password=<somePassword>;TrustServerCertificate=True;Encrypt=False;" --project TravelApp.API
dotnet user-secrets set "ConnectionStrings:SqlTravelDbSetup" "Server=localhost,14331;Database=TravelDb;User Id=sa;Password=<somePassword>;TrustServerCertificate=True;Encrypt=False;" --project TravelApp.API
dotnet user-secrets set "ConnectionStrings:SqlTravelDbMaster" "Server=localhost,14331;Database=master;User Id=sa;Password=<somePassword>;TrustServerCertificate=True;Encrypt=False;" --project TravelApp.API
dotnet user-secrets set "ConnectionStrings:MongoTravelDb" "mongodb://admin:<somePassword>@localhost:27018/?authSource=admin" --project TravelApp.API
dotnet user-secrets set "ConnectionStrings:Neo4jTravelDb" "bolt://localhost:7687" --project TravelApp.API
dotnet user-secrets set "DatabaseNames:SqlTravelDb" "TravelDb" --project TravelApp.API
dotnet user-secrets set "DatabaseNames:MongoTravelDb" "TravelDb" --project TravelApp.API
dotnet user-secrets set "DatabaseNames:Neo4jTravelDb" "neo4j" --project TravelApp.API
dotnet user-secrets set "Neo4jLogin:Username" "neo4j" --project TravelApp.API
dotnet user-secrets set "Neo4jLogin:Password" "<somePassword>" --project TravelApp.API
dotnet user-secrets set "Jwt:Issuer" "TravelApp.API" --project TravelApp.API
dotnet user-secrets set "Jwt:Audience" "TravelApp.Client" --project TravelApp.API
```

De lokale kodeord er de samme som i [compose.yaml](../compose.yaml). `Jwt:SigningKey` sættes ikke. API'en laver en tilfældig nøgle, når miljøet er Development.

Tjek med:

```powershell
dotnet user-secrets list --project TravelApp.API
```

## GitHub

Repo → **Settings** → **Secrets and variables** → **Actions** → **New repository secret**.

| Name | Value |
|---|---|
| `AZURE_WEBAPP_PUBLISH_PROFILE` | hele XML-filen fra webappens **Download publish profile** |
| `SQL_TRAVELDB` | `Server=pba-travel-server.database.windows.net;Database=TravelDb;User ID=TravelAppApi;Password=<somePassword>;Connection Timeout=120;` |
| `SQL_TRAVELDB_SETUP` | samme server og database, `User ID=TravelDbAdmin` |
| `SQL_TRAVELDB_MASTER` | `Server=pba-travel-server.database.windows.net;Database=master;Authentication=Active Directory Default;Connection Timeout=120;` |
| `MONGO_TRAVELDB` | `mongodb+srv://TravelAppMigrator:<somePassword>@<someMongoHost>/` |
| `NEO4J_TRAVELDB` | `neo4j+s://<someNeo4jUsername>.databases.neo4j.io` |
| `NEO4J_USERNAME` | `<someNeo4jUsername>` |
| `NEO4J_PASSWORD` | `<somePassword>` |
| `SQL_DATABASE_NAME` | `TravelDb` |
| `MONGO_DATABASE_NAME` | `TravelDb` |
| `NEO4J_DATABASE_NAME` | `<someNeo4jUsername>` |

SQL-kodeordene står i [001_CreateDatabaseUsers.sql](../TravelDb.Scripts/09_DatabaseUsersAndRoles/001_CreateDatabaseUsers.sql). `<somePassword>`, `<someMongoHost>` og `<someNeo4jUsername>` kopieres fra Atlas og Aura, når ressourcen oprettes. En ny instans får andre værdier. `<someEntraAdmin>` er den skolekonto, der er sat som Entra-admin. Se [mongodb-atlas.md](mongodb-atlas.md) og [neo4j-aura.md](neo4j-aura.md).

## Azure

Webappen `pba-travel-api` → **Settings** → **Environment variables**. Lad **Deployment slot setting** være slået fra. **Apply** genstarter siden.

| Name | Value |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__SqlTravelDb` | samme `TravelAppApi`-streng som `SQL_TRAVELDB` |
| `ConnectionStrings__MongoTravelDb` | samme Atlas-streng som `MONGO_TRAVELDB` |
| `ConnectionStrings__Neo4jTravelDb` | `neo4j+s://<someNeo4jUsername>.databases.neo4j.io` |
| `Jwt__Issuer` | `TravelApp.API` |
| `Jwt__Audience` | `TravelApp.Client` |
| `Jwt__SigningKey` | en ny Base64-værdi, mindst 32 bytes |

Nøglen laves i PowerShell og indsættes som værdien. Gem den ikke i repoet.

```powershell
[Convert]::ToBase64String((1..64 | ForEach-Object { Get-Random -Maximum 256 }))
```

Uden `Jwt__SigningKey` kaster API'en `Jwt:SigningKey mangler` og Linux-containeren stopper med exit code 134.
