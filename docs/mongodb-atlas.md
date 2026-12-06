# MongoDB Atlas

Mongo i skyen er et Atlas-cluster. Lokal udvikling bruger Docker fra [compose.yaml](../compose.yaml) og rører ikke Atlas. Setup opretter database-navnet, hvis det mangler. Migrator læser SQL og skriver dokumenterne. DbUp opretter ingen Atlas-brugere.

## Cluster

1. Gå til [https://cloud.mongodb.com](https://cloud.mongodb.com) og log ind.
2. **Create** en ny cluster, eller åbn den eksisterende.
3. Cluster-navnet er `travelapp-cluster`.
4. Vælg **Free** (M0), hvis det er en ny cluster.
5. Vent til status er **Active**.

Atlas viser hostnavnet under **Connect**. Det ser ud som `travelapp-cluster.<someAtlasHost>.mongodb.net` og er ikke det cluster-navn, du tastede. I strengene nedenfor hedder det `<someMongoHost>`. Databasen hedder `TravelDb`. Det navn skal ikke oprettes i hånden. Setup kalder `InitializeAsync` med navnet, og Mongo opretter databasen, når der skrives til den.

## Databasebruger

En invitation til Atlas-websitet giver ikke adgang til databasen. Der skal være en database user.

1. I venstre menu: **Database Access**, eller **Security** → **Database Access**.
2. **Add New Database User**.
3. Authentication Method: **Password**.
4. Username: `TravelAppMigrator`.
5. Password: lad Atlas generere et, eller skriv et selv. Gem det med det samme. Det skal ind i GitHub og Azure, ikke i en fil i repoet.
6. Database User Privileges: **Specific Privileges** → `readWrite` på databasen `TravelDb`.
7. **Add User**.

`TravelAppApi` skal ikke have `readWriteAnyDatabase` på `admin`. API'en læser Mongo-strengen, men den bruger, der står i strengen, er `TravelAppMigrator`.

## Connection string

1. På clusteren: **Connect**.
2. Vælg **Drivers**.
3. Driver: den nyeste, og kompas-strengen er den samme `mongodb+srv`.
4. Kopiér strengen. Den har formen:

```text
mongodb+srv://TravelAppMigrator:<somePassword>@<someMongoHost>/
```

5. Erstat `<somePassword>` med brugerens kodeord. Hvis kodeordet indeholder `@`, `:`, `/` eller `#`, skal de tegn URL-encodes. Ellers klipper driveren strengen forkert over.

Databasenavnet `TravelDb` står ikke nødvendigvis i URI'en. Det ligger i sin egen nøgle, `DatabaseNames:MongoTravelDb`.

## Network Access

1. **Security** → **Network Access**.
2. **Add IP Address**.

Aura Free har intet IP-filter. Atlas har. En pc virker først, når dens offentlige IP er på listen, eller når listen har `0.0.0.0/0` (**Allow Access from Anywhere**).

GitHub-hostede runners skifter IP. Deres adresse er ikke bekræftet i denne opsætning. Hvis CD fejler med en Mongo-timeout eller `IP not allowed`, er det denne liste. `0.0.0.0/0` lader runneren igennem. En fast IP på listen gør det ikke.

## Hvor værdierne bor

| Værdi | Hvor | Nøgle |
|---|---|---|
| Lokal Docker, port `27018`, bruger `admin` | dotnet user secret på pc'en | `ConnectionStrings:MongoTravelDb` |
| Lokalt databasenavn `TravelDb` | dotnet user secret | `DatabaseNames:MongoTravelDb` |
| Atlas-strengen, når Setup og Migrator kører i CD | GitHub-secret | `MONGO_TRAVELDB` |
| Atlas-databasenavnet i CD | GitHub-secret | `MONGO_DATABASE_NAME` med værdien `TravelDb` |
| Atlas-strengen til den kørende API | Azure app setting | `ConnectionStrings__MongoTravelDb` |

Den lokale secret peger på Docker:

```text
mongodb://admin:<somePassword>@localhost:27018/?authSource=admin
```

Kodeordet er det samme som `MONGO_INITDB_ROOT_PASSWORD` i [compose.yaml](../compose.yaml). Porten på værten er `27018`. Inde i containeren er den `27017`.

Produktionsstrengen med kodeordet sættes kun i GitHub-secret `MONGO_TRAVELDB` og i Azure app setting `ConnectionStrings__MongoTravelDb`. De to værdier er den samme Atlas-streng. De ligger i to lagre, fordi CD og webappen ikke deler hemmeligheder.
