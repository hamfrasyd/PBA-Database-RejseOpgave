# CI og CD

Begge workflows ligger i repoet. De oprettes ikke i webappens **Deployment Center**.

- CI: [.github/workflows/ci.yml](../.github/workflows/ci.yml)
- CD: [.github/workflows/cd.yml](../.github/workflows/cd.yml)

```mermaid
flowchart TD
  pushDev[Push eller PR til dev] --> ci[CI build og publish]
  pushMaster[Push til master] --> ci
  prMaster[PR mod master] --> ci
  ci --> artifacts[Artifacts travel-api travel-setup travel-migrator]
  artifacts --> cdGate{CI success og push til master}
  cdGate -->|nej| stopNode[CD koerer ikke]
  cdGate -->|ja| setup[dotnet TravelDb.Setup.dll]
  setup --> migrator[dotnet TravelDb.Migrator.dll]
  migrator --> deploy[Deploy artifact til pba-travel-api]
```

Et push til `dev` bygger og uploader artifacts. Det deployer ikke. En pull request mod `dev` eller `master` gør det samme. Kun et push direkte til `master`, hvor CI er grøn, starter CD. CD venter på CI. De kører ikke ved siden af hinanden. Triggeren er `workflow_run` på workflowet, der hedder `CI`.

`workflow_run` bliver først aktiv, når filen `cd.yml` findes på default-branchen `master`. En CD-fil, der kun ligger på en feature-branch, starter ikke.

## CI

Trigger i `ci.yml`:

- `push` til `dev` og `master`
- `pull_request` mod `dev` og `master`

Jobbet `build` kører på `ubuntu-latest`:

1. Check out koden.
2. Installer .NET 10.
3. `dotnet build PBA-Database-Travel-Assignment.slnx --configuration Release`. Solution-filen er `.slnx`. Der findes ingen `.sln`. Builden dækker Configuration, API, BusinessLogic, DataAccess, Setup og Migrator.
4. `dotnet publish` af API, Setup og Migrator til hver sin mappe. Publish er framework-dependent. Webappen har .NET 10 som runtime, så der pakkes ikke en self-contained build.
5. Upload tre artifacts med `actions/upload-artifact`: `travel-api`, `travel-setup` og `travel-migrator`. De gemmes i 14 dage.

Der er ingen testprojekter, så CI kører ingen tests. En rød build uploader ikke artifacts og kan ikke starte en deploy.

## CD

Trigger: workflowet `CI` er `completed`. Jobbet `deploy` har denne betingelse, og alle tre led skal være sande:

- `github.event.workflow_run.conclusion == 'success'`
- `github.event.workflow_run.event == 'push'`
- `github.event.workflow_run.head_branch == 'master'`

Et grønt CI på en PR, eller et grønt CI på `dev`, stopper her.

Jobbet checker ikke kildekoden ud. Det henter de tre artifacts fra det CI-run, der lige blev færdigt (`actions/download-artifact` med `run-id` fra `workflow_run`). Derfor skal jobbet have `permissions: actions: read`.

Miljøet på jobbet:

| Variabel | Værdi |
|---|---|
| `DOTNET_ENVIRONMENT` | `Production` |
| `SKIP_AZURE_SQL_MASTER` | `true` |
| `ConnectionStrings__*` og `DatabaseNames__*` og `Neo4jLogin__*` | fra GitHub-secrets, se [configuration.md](configuration.md) |

Trinene, i rækkefølge:

1. Installer .NET 10.
2. Download `travel-setup` til `setup/`.
3. Download `travel-migrator` til `migrator/`.
4. Download `travel-api` til `api/`.
5. I `setup/`: `dotnet TravelDb.Setup.dll`.
6. I `migrator/`: `dotnet TravelDb.Migrator.dll`.
7. `azure/webapps-deploy` med app-navnet `pba-travel-api`, secreten `AZURE_WEBAPP_PUBLISH_PROFILE` og mappen `api/`.

Deploy-trinnet kører kun, hvis Setup og Migrator er gået igennem. CD bygger ikke igen. Den kører de dll'er, CI allerede har publish'et.

`SKIP_AZURE_SQL_MASTER` er sat, fordi runneren ikke er logget ind som `<someEntraAdmin>` og derfor ikke kan åbne Azure SQL `master`. Den logger ind som `TravelDbAdmin` inde i `TravelDb`. Den første Production-kørsel, den der opretter Entra-brugerne, skal ske lokalt. Den er beskrevet i [setup-and-migrator.md](setup-and-migrator.md).

Publish-profilen bruges, fordi skolens tenant svarer 401 på Entra app registrations. OIDC og en service principal er ikke mulige. Sådan lægges profilen ind, står i [azure-setup.md](azure-setup.md).

Node-advarsler fra `azure/webapps-deploy` om punycode og `url.parse` er støj. En fejl der betyder noget, står som `Site Disabled`, `ContainerStartupFailure` eller en .NET-exception i webappens log.
