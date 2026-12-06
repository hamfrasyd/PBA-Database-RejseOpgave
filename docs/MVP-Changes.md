# TravelDB — MVP revision

This revision builds on the database assignment. The target is a readable, functional exam MVP, not enterprise production readiness.

## Changes

- Microsoft OpenAPI and Scalar (`/scalar/v1`), available in Development and Production. JWT bearer authentication is retained. The global role is named `SystemAdmin`, separate from trip and group roles.
- Authenticated password change and SystemAdmin-mediated password reset. No refresh tokens or anonymous reset flow. Existing demo accounts are retained.
- SQL Unit of Work with an injected EF Core DbContext factory; shared repository contracts remain the boundary for future providers. Existing SQL-only account persistence remains a separate implementation and is not yet provider-independent.
- Shared domain rules, trip status (Planned, Started, Completed, Cancelled), titles, privacy, participant roles, ownership transfer, ordered destinations, historical trips, external city search/import, home-city change, travel history and statistics.
- Trip invitations use Pending/Accepted/Rejected/Expired/Cancelled. The expiry is the earlier of creation + 14 days and trip start. The API checks expiry and the local database event remains for demonstration.
- Friend and group invitations share a SocialRequest table; a null GroupId denotes a friend request. Friendship requests have no expiry. Membership is established on acceptance, not when a request is sent. Group roles are Owner/Moderator/Member. Trip roles are Owner/Admin/Participant.
- Reviews are restricted to completed trips and participants, ratings 1–6, one review per user/trip, timestamps, and existing audit triggers. SQL audit identity is the database principal, not the application user.
- User deletion removes dependent account, review and other user data; shared resources require ownership transfer first. SQL constraints and cleanup handle multiple foreign-key paths.
- SQL migrations and MongoDB/Neo4j snapshot mappings updated for the changed schema, including roles, invitations, city IDs, review timestamps and account/request data. Mongo account and social request collections are included in ID validation.
- Consistent API error responses using ProblemDetails, selected pagination and query filtering; no wholesale cancellation-token or enterprise resilience refactor.

## Development and deployment

This is a source revision, not a verified release. The editing environment had no .NET SDK or running database servers. No build, live schema setup, API test, migration execution or cloud deployment was performed. Use a disposable fresh database for the first run; the baseline DbUp scripts were edited deliberately, per the project owner's reset policy. Existing databases with recorded DbUp history will not reapply edited scripts. Do not reset a database containing data you need to keep.

Run from the solution root with .NET 10 and the existing user secrets:

```powershell
dotnet restore PBA-Database-Travel-Assignment.slnx
dotnet build PBA-Database-Travel-Assignment.slnx
# With fresh disposable SQL/MongoDB/Neo4j targets and Docker running:
dotnet run --project TravelDb.Setup
dotnet run --project TravelDb.Migrator
dotnet run --project TravelApp.API
```

Existing CI/CD, secrets configuration and Docker Compose were preserved. The migrator is intended for initial snapshots; use empty target databases when resetting the demo schema. It does not continuously synchronize or reliably remove all old graph nodes/relationships. Existing deployment documentation may still refer to Swagger or the old invitation schema; this revision uses Scalar and re-enables the invitation procedure/view. Diagrams may also need updating to match the new schema.

## Explicit scope limits / follow-up

- MongoDB and Neo4j repositories, including provider-specific account authentication, are not implemented. Shared handler and repository contracts and migrated models are a starting point.
- AI trip review summary is deferred by request. Integration tests and CI/CD changes are not included. These remain relevant to the final exam requirements.
- Pagination/filtering has been added selectively, not comprehensively across every existing collection. No claim is made that every legacy handler, DTO, authorization path or cookbook convention has been audited or fully normalized. Verify role access, deletion, stored procedure/view compatibility, and migration equivalence in the local environment before deployment.
- No refresh tokens, notifications, advanced concurrency, API versioning, or new production infrastructure.
