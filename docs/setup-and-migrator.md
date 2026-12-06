# Setup og Migrator

Begge konsolprogrammer læser den samme konfiguration gennem [AppConfiguration.Load](../TravelApp.Configuration/AppConfiguration.cs). `dotnet run` uden miljøvariabel er Development og bruger Docker. CD sætter `DOTNET_ENVIRONMENT=Production` og rammer Azure SQL, Atlas og Aura.

User secrets indlæses kun i Development. En lokal Production-kørsel læser dem ikke. `appsettings.Production.json` er tom, så værdierne sættes som miljøvariabler på den ene proces. Sæt dem ikke som permanente Windows-variabler. De ville også gælde for Development, fordi miljøvariabler læses til sidst.

```mermaid
flowchart TD
  load[AppConfiguration.Load]
  load --> dev{Miljoe er Development}
  dev -->|ja| docker[Start Docker og vent paa SQL]
  docker --> contained[Opret contained database]
  contained --> dbupLocal[DbUp som sa]
  dbupLocal --> bak[Skriv .bak i containeren]
  dev -->|nej Production| skip{SKIP_AZURE_SQL_MASTER}
  skip -->|nej| master[Aabn master med Active Directory Default]
  master --> createDb[Opret TravelDb hvis sys.databases mangler den]
  skip -->|ja| waitDb[Vent paa TravelDb]
  createDb --> waitDb
  waitDb --> dbupAzure[DbUp som TravelDbAdmin]
  bak --> mongo[Klargør Mongo]
  dbupAzure --> mongo
  mongo --> neo[Klargør Neo4j]
```

## Setup i Development

Kør fra solution-roden, efter at user secrets er sat, som i [configuration.md](configuration.md). Docker Desktop skal køre.

```powershell
dotnet run --project TravelDb.Setup/TravelDb.Setup.csproj
```

[TravelDb.Setup/Program.cs](../TravelDb.Setup/Program.cs) gør derefter:

1. Starter containerne fra [compose.yaml](../compose.yaml).
2. Venter på lokal SQL via `SqlTravelDbMaster`, op til 3 minutter. Første opstart kopierer `master` og kan se død ud, mens den stadig arbejder.
3. Opretter `TravelDb`, hvis den mangler, med `CONTAINMENT = PARTIAL`, og slår contained database authentication til. `CREATE USER WITH PASSWORD` kræver det på lokal SQL. Azure SQL er allerede contained, så den gren findes kun her.
4. Kører DbUp med `SqlTravelDbSetup`. Lokalt er det `sa` mod `localhost,14331`.
5. Skriver en `.bak` inde i containeren `travel-mssql` under `/var/opt/mssql/backup/`. Filnavnet er `TravelDb` plus tidsstempel. Der tages ikke backup af Mongo eller Neo4j her.
6. Klargør Mongo og Neo4j med de lokale connection strings.

Værtsporten er `14331`, mappet til `1433` i containeren. Windows-tjenesten `MSSQLSERVER` ejer allerede `1433` på pc'en. En streng mod `localhost,1433` rammer den tjeneste og fejler login for `sa`, også når Docker-login virker inde i containeren. Volumen `travel-mssql-data` beholdes, når containeren oprettes igen.

Mongo på værten er `localhost:27018`. Neo4j Bolt er `localhost:7687`.

## Setup i Production

Der startes ingen Docker, og der skrives ingen `.bak`. Azure tager sin egen backup af SQL. Atlas Free og Aura Free har ingen planlagt backup i denne opsætning.

Første gang, på pc'en, mens Visual Studio er logget ind som `<someEntraAdmin>`:

1. Lad `SKIP_AZURE_SQL_MASTER` være usat.
2. Sæt Production-connection strings som miljøvariabler for den ene proces, med de navne der står i [configuration.md](configuration.md).
3. Sæt `DOTNET_ENVIRONMENT=Production`.
4. Kør Setup.

Så åbner programmet `master` med `Authentication=Active Directory Default`, opretter `TravelDb` hvis `sys.databases` ikke allerede har den, venter på at selve databasen tager imod forbindelser, og kører DbUp som den bruger, der står i `SqlTravelDbSetup`. Det skal være et login, der må oprette Entra-brugere. `DB_ID()` returnerer NULL i Azure `master` for alle databaser undtagen `master`, derfor bruges `sys.databases`.

Free serverless kan svare på `master` og stadig være ved at vågne på `TravelDb`. Derfor ventes der på setup-forbindelsen, før DbUp starter, og timeout er 120 sekunder.

Når brugerne findes, kører CD den samme Production-gren med `SKIP_AZURE_SQL_MASTER=true`. Den logger ind som `TravelDbAdmin`, som kun findes inde i `TravelDb`, springer `master` over og kører de scripts, der endnu ikke står i `dbo.SchemaVersions`.

Mongo og Neo4j klargøres efter SQL i begge miljøer. I Production er det Atlas og Aura.

## Migrator

```powershell
dotnet run --project TravelDb.Migrator/TravelDb.Migrator.csproj
```

Kør Setup først, så databaserne findes. [TravelDb.Migrator/Program.cs](../TravelDb.Migrator/Program.cs) har det samme Development/Production-if, og det if ændrer kun teksten i konsollen. Selve arbejdet er én sti:

1. Registrér Entra-provideren `ActiveDirectoryDefault`, før der åbnes en forbindelse. SqlClient 7 har den i pakken `Microsoft.Data.SqlClient.Extensions.Azure`. Uden registreringen fejler Production med, at provideren ikke findes.
2. Læs et snapshot fra SQL via `SqlTravelDbSetup`.
3. Map rækkerne til Mongo-dokumenter og skriv dem til `DatabaseNames:MongoTravelDb`.
4. Validér Mongo mod snapshotet.
5. Skriv grafen til Neo4j med URI, brugernavn, kodeord og databasenavn.

Development læser Docker-SQL og skriver til Docker-Mongo og Docker-Neo4j. Production læser Azure SQL og skriver til Atlas og Aura.

## DbUp

[TravelDb.Setup/TravelDb.Setup.csproj](../TravelDb.Setup/TravelDb.Setup.csproj) indlejrer alle `.sql`-filer under `TravelDb.Scripts`, undtagen:

- `01_Setup/015_CreateTable_InvitationStatus.sql`
- `03_StoredProcedures/003_ExpireInvitation.sql`
- `06_Views/004_vw_PendingInvitations.sql`
- `08_InsertData/002_InsertStatus.sql`

DbUp kører et script én gang og skriver det fulde scriptnavn i `dbo.SchemaVersions`. Et ændret indhold køres ikke igen. Et omdøbt eller flyttet script ser nyt ud og køres igen. Et slettet script rulles ikke tilbage.

Mapperne i den rækkefølge, de hører til:

```text
01_Setup
02_Constrains
03_StoredProcedures
04_StoredFunctions
05_Triggers
06_Views
07_Indexes
08_InsertData
09_DatabaseUsersAndRoles
10_DatabasePermissions
11_Events
```

`11_Events/001_ExpireInvitationsJob.sql` ligger sidst. Jobbet oprettes kun, når `EngineEdition` ikke er 5. Azure SQL Database er EngineEdition 5, har ingen SQL Agent og ingen `msdb`, så scriptet journaliseres der som en no-op. Invitationer udløber derfor ikke på den hostede database. Lokalt oprettes jobbet `TravelDb - Expire invitations`. Trinnet kalder `dbo.ExpireInvitations`, og den procedure er en af de filer, der ikke indlejres, så trinnet kan fejle kl. 02:00, indtil proceduren passer til tabellen `Invite`.

`09_DatabaseUsersAndRoles` opretter altid de fire password-brugere. Skolemailene oprettes kun, når `EngineEdition` er 5, med `CREATE USER ... FROM EXTERNAL PROVIDER`. Den sætning kan ikke køres af en SQL-password-bruger. Derfor skal første Production-kørsel være den lokale, der er logget ind som Entra-admin.

En ældre kopi af de samme scripts, med de gamle mappenavne `08_Events`, `09_InsertData`, `10_DatabaseUsersAndRoles` eller `11_DatabasePermissions`, bliver også indlejret, hvis den stadig ligger i træet. DbUp ser det som et nyt script. Det andet bruger-script fejler med, at `TravelDbAdmin` allerede findes.
