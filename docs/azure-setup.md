# Azure SQL og webapp

Denne guide er den kliksti, der blev brugt fra et tomt student-abonnement til SQL-databasen `TravelDb` og webappen `pba-travel-api`. Kodeordene står ikke her. De bor i dotnet user secrets, GitHub-secrets og Azure-miljøvariabler. Kataloget over nøglerne er [configuration.md](configuration.md).

Log ind på [https://portal.azure.com](https://portal.azure.com) med skolekontoen `<someEntraAdmin>`. Vælg dit student-abonnement.

## Resource group

1. Søg efter **Resource groups**.
2. Vælg **Create**.
3. Subscription: student-abonnementet ovenfor.
4. Resource group: `RG-TravelApp`.
5. Vælg **Review + create**, og derefter **Create**.

SQL-serveren og webappen ligger begge i `RG-TravelApp`. De ligger i to forskellige regioner. Det er i orden. En resource group låser ikke regionen for de ressourcer, der oprettes i den.

## SQL-server

1. Søg efter **Azure SQL**.
2. Vælg **Create**.
3. Under **SQL databases** vælg **Single database** og **Create**.
4. Resource group: `RG-TravelApp`.
5. Database name: `TravelDb`.
6. Server: **Create new**.

På server-bladet:

1. Server name: `pba-travel-server`. Det fulde navn bliver `pba-travel-server.database.windows.net`.
2. Location: **Germany West Central**.
3. Authentication method: både SQL-authentication og Microsoft Entra. Lad **Microsoft Entra-only authentication** være slået fra. API'en og CD logger ind med SQL-brugere inde i databasen. Entra-only ville afvise de logins.
4. Set Microsoft Entra admin: `<someEntraAdmin>`. Det er den skolekonto, du er logget ind med. Det er serverens Entra-administrator, og det er ikke den bruger, API'en bruger til daglig.
5. Hvis bladet også beder om et SQL-administratorlogin, er det et server-login. API'en bruger det ikke. `TravelDbAdmin` og `TravelAppApi` oprettes senere inde i `TravelDb` af Setup.
6. Vælg **OK**.

### Firewall

På samme oprettelse, under **Networking**, eller bagefter på serveren under **Security** → **Networking**:

1. Connectivity: **Public endpoint**.
2. Firewall rule name: `AllowAll`.
3. Start IP: `0.0.0.0`.
4. End IP: `255.255.255.255`.
5. Gem reglen.

Reglen er åben, så skole-pc'en, SSMS og GitHub-runneren kan nå serveren. Afkrydsningsfeltet **Allow Azure services** dækker ikke en runner hos GitHub og ikke en pc derhjemme.

### Database

Tilbage på database-bladet:

1. Database name står som `TravelDb`.
2. Compute + storage: **Serverless**. Vælg free-tilbuddet, hvis det vises. Databasen pauser sig selv, når den ikke bruges.
3. Backup: Azure tager selv point-in-time-backup. Setup skriver ikke en `.bak` mod Azure.
4. Vælg **Review + create**, og derefter **Create**.

Free serverless kan bruge over 30 sekunder på at vågne efter en pause. Derfor har connection strings `Connection Timeout=120`.

## Hvor servernavnet og connection string findes

1. Åbn resource group `RG-TravelApp`.
2. Åbn SQL-serveren `pba-travel-server`.
3. På **Overview** står **Server name**: `pba-travel-server.database.windows.net`.
4. Åbn databasen `TravelDb`.
5. Gå til **Settings** → **Connection strings**.
6. Fanen **ADO.NET** viser en skabelon med server, database og kryptering.

Skabelonen i portalen er ikke den streng, appen skal have. Den peger på administratoren. De strenge, der faktisk bruges, samles sådan. Kodeordet til de to SQL-brugere står i [001_CreateDatabaseUsers.sql](../TravelDb.Scripts/09_DatabaseUsersAndRoles/001_CreateDatabaseUsers.sql).

API'en, Azure app setting `ConnectionStrings__SqlTravelDb` og GitHub-secret `SQL_TRAVELDB`:

```text
Server=pba-travel-server.database.windows.net;Database=TravelDb;User ID=TravelAppApi;Password=<somePassword>;Connection Timeout=120;
```

Setup og Migrator i CD, GitHub-secret `SQL_TRAVELDB_SETUP`:

```text
Server=pba-travel-server.database.windows.net;Database=TravelDb;User ID=TravelDbAdmin;Password=<somePassword>;Connection Timeout=120;
```

Første lokale Production-kørsel, GitHub-secret `SQL_TRAVELDB_MASTER`:

```text
Server=pba-travel-server.database.windows.net;Database=master;Authentication=Active Directory Default;Connection Timeout=120;
```

Master-strengen har intet kodeord. Den bruger den skolekonto, Visual Studio er logget ind med.

## Hvem er admin

| Hvem | Hvor | Hvad de må |
|---|---|---|
| `<someEntraAdmin>` | Entra-admin på serveren, og `db_owner` inde i `TravelDb` | Oprette databasen og køre `CREATE USER FROM EXTERNAL PROVIDER` |
| Skolemailene i [001_CreateDatabaseUsers.sql](../TravelDb.Scripts/09_DatabaseUsersAndRoles/001_CreateDatabaseUsers.sql) | Kun inde i `TravelDb`, kun på Azure | `db_owner`, så de kan åbne databasen i SSMS med deres egen skolemail |
| `TravelDbAdmin` | Contained user inde i `TravelDb` | `db_owner`. CD logger ind som denne bruger. Den kan ikke åbne `master` |
| `TravelAppApi` | Contained user inde i `TravelDb` | Rollen `traveldb_backend`: læse og skrive tabellerne, uden DDL |
| `TravelDbReadOnly` | Contained user | Rollen `traveldb_readonly`: `SELECT` |
| `TravelDbRestrictedReader` | Contained user | Rollen `traveldb_reader`: kun udvalgte views |

Brugerne oprettes ikke i portalen. Setup kører scriptet, når Production køres første gang. Den kørsel skal ske på den pc, hvor Visual Studio er logget ind som `<someEntraAdmin>`. GitHub-runneren er ikke logget ind som den konto, og `TravelDbAdmin` findes kun inde i `TravelDb`, så runneren kan ikke oprette Entra-brugerne. Når brugerne findes, sætter CD `SKIP_AZURE_SQL_MASTER=true` og springer `master` over.

Klassekammerater logger på Azure SQL i SSMS med deres egen skolemail. De bruger ikke `sa` og ikke `TravelAppApi`.

## Webapp

Free F1 i Germany West Central fejlede med kvote 0. Appen blev derfor oprettet i Belgium Central.

1. Søg efter **App Services**.
2. Vælg **Create** → **Web App**.
3. Resource group: `RG-TravelApp`.
4. Name: `pba-travel-api`.
5. Publish: **Code**.
6. Runtime stack: **.NET 10**.
7. Operating system: **Linux**.
8. Region: **Belgium Central**.
9. Pricing plan: start med **Free F1**, hvis regionen tillader det.
10. Vælg **Review + create**, og derefter **Create**.

Appen blev senere skaleret op:

1. Åbn `pba-travel-api`.
2. **Settings** → **Scale up (App Service plan)**.
3. Vælg **Basic B1** og gem.

Azure navngiver planen selv, for eksempel `ASP-RGTravelApp-<someAppServicePlan>`. Den ligger i Belgium Central. B1 koster omkring 13 USD om måneden og trækkes på student-kreditten.

### Miljøvariabel med det samme

1. På webappen: **Settings** → **Environment variables**. I ældre portal-layout hedder bladet **Configuration** → **Application settings**.
2. **Add**.
3. Name: `ASPNETCORE_ENVIRONMENT`.
4. Value: `Production`.
5. Lad **Deployment slot setting** være slået fra. Free-planen har ingen slots, og afkrydsningen skal blive fra, også efter skalering til B1.
6. **Apply** og **Confirm**. Webappen genstarter.

Resten af app settings står i [configuration.md](configuration.md). Uden `Jwt__SigningKey` stopper processen under opstart, og portalen viser container exit code 134.

### Publish-profil

Skolens tenant blokerer Entra app registrations, så GitHub kan ikke logge ind med OIDC. CD bruger i stedet publish-profilen.

Knappen **Download publish profile** på **Overview** er låst, indtil basic auth for SCM er slået til. Tooltip siger, at download kræver SCM eller FTP basic authentication.

1. **Settings** → **Configuration** → **General settings**.
2. **SCM Basic Auth Publishing Credentials**: **On**.
3. **FTP Basic Auth Publishing Credentials** kan blive **Off**.
4. **Save**.
5. Tilbage på **Overview**: **Download publish profile**. Filen er XML.
6. På GitHub: repoet → **Settings** → **Secrets and variables** → **Actions** → **New repository secret**.
7. Name: `AZURE_WEBAPP_PUBLISH_PROFILE`.
8. Secret: hele XML-filens indhold.

Brug ikke **Deployment Center** → **Choose source**. Kilden er workflow-filerne i repoet.

## Adresser

- `https://pba-travel-api.azurewebsites.net`, ud fra det navn, du gav webappen
- `https://<someWebAppHost>`, den regionale adresse på **Overview**. Azure finder på den, når appen oprettes

Rod-URL'en sender videre til `/swagger/index.html`, når den version af `Program.cs` er deployet. Indtil da viser sitet Azures egen startside eller en fejl, hvis en påkrævet app setting mangler.

## Hvor værdierne bor

| Værdi | Hvor |
|---|---|
| Lokal Docker-SQL | dotnet user secrets på den enkelte pc |
| `TravelAppApi`-strengen til den kørende API | Azure app setting `ConnectionStrings__SqlTravelDb` |
| Samme streng, når CD kun skal kende den | GitHub-secret `SQL_TRAVELDB` |
| `TravelDbAdmin`-strengen til Setup og Migrator | GitHub-secret `SQL_TRAVELDB_SETUP` |
| Active Directory-strengen til `master` | GitHub-secret `SQL_TRAVELDB_MASTER` |
| Publish-profilen | GitHub-secret `AZURE_WEBAPP_PUBLISH_PROFILE` |
| `ASPNETCORE_ENVIRONMENT` | Azure app setting, værdien `Production` |
