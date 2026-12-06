# Neo4j Aura

Grafdatabasen i skyen er en Aura Free-instans. Lokal udvikling bruger Docker og brugeren `neo4j`. Aura bruger ikke det brugernavn og ikke databasenavnet `neo4j`.

## Instans

1. Gå til [https://console.neo4j.io](https://console.neo4j.io) og log ind.
2. **Create instance**, eller åbn den eksisterende.
3. Vælg **AuraDB Free**.
4. Giv instansen et navn og opret den.
5. Aura viser kodeordet **én gang**. Kopiér det, før vinduet lukkes. Et nyt kodeord kræver reset på instansen.

Når instansen er **Running**, åbn den og find forbindelsesoplysningerne. For denne instans er de:

| Felt | Værdi |
|---|---|
| URI | `neo4j+s://<someNeo4jUsername>.databases.neo4j.io` |
| Username | `<someNeo4jUsername>` |
| Database name | `<someNeo4jUsername>` |
| Password | `<somePassword>` |

Brugernavn og databasenavn er instans-id'et. De er ikke `neo4j`. URI'en bruger `neo4j+s`, som er krypteret Bolt. Den lokale Docker-URI `bolt://localhost:7687` dur ikke mod Aura.

Free-planen har ingen ekstra database-roller, intet IP-filter og ingen planlagte snapshots. En klassekammerat skal inviteres til Aura-projektet for at se instansen i konsollen. Invitationen ændrer ikke brugernavnet `<someNeo4jUsername>`, som Setup og Migrator logger ind med. Aura finder på det id, når instansen oprettes. En ny instans får et andet.

## Hvor værdierne bor

Setup og Migrator læser fire nøgler. API'en læser kun URI'en ved opstart. Login og databasenavn bruges, når Setup kalder `InitializeAsync` og når Migrator åbner driveren med `AuthTokens.Basic`.

Lokal Docker, i dotnet user secrets:

| Nøgle | Værdi |
|---|---|
| `ConnectionStrings:Neo4jTravelDb` | `bolt://localhost:7687` |
| `Neo4jLogin:Username` | `neo4j` |
| `Neo4jLogin:Password` | `<somePassword>`, samme som `NEO4J_AUTH` i [compose.yaml](../compose.yaml) |
| `DatabaseNames:Neo4jTravelDb` | `neo4j` |

Browseren på den lokale instans er `http://localhost:7474`. Bolt-porten er `7687`.

CD, som GitHub-secrets. Workflowet mapper dem til miljøvariabler:

| GitHub-secret | Bliver til | Værdi |
|---|---|---|
| `NEO4J_TRAVELDB` | `ConnectionStrings__Neo4jTravelDb` | `neo4j+s://<someNeo4jUsername>.databases.neo4j.io` |
| `NEO4J_USERNAME` | `Neo4jLogin__Username` | `<someNeo4jUsername>` |
| `NEO4J_PASSWORD` | `Neo4jLogin__Password` | `<somePassword>` |
| `NEO4J_DATABASE_NAME` | `DatabaseNames__Neo4jTravelDb` | `<someNeo4jUsername>` |

Den kørende API på Azure behøver kun URI'en:

| Azure app setting | Værdi |
|---|---|
| `ConnectionStrings__Neo4jTravelDb` | `neo4j+s://<someNeo4jUsername>.databases.neo4j.io` |

`Neo4jLogin__Username` og `Neo4jLogin__Password` sættes ikke på webappen. API'en læser dem ikke, når den starter. De skal stadig ligge i GitHub, fordi CD kører Setup og Migrator der.
