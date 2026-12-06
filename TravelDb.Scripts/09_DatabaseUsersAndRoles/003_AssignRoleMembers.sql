-- Local Docker and Production. Roles for the password users created in 001.

ALTER ROLE [traveldb_reader] ADD MEMBER [TravelDbRestrictedReader];
ALTER ROLE [traveldb_readonly] ADD MEMBER [TravelDbReadOnly];
ALTER ROLE [traveldb_backend] ADD MEMBER [TravelAppApi];
ALTER ROLE db_owner ADD MEMBER [TravelDbAdmin];

-- Production only. Same Azure check as 001_CreateDatabaseUsers.sql.
-- Local Docker skips this block because those users were not created.
IF SERVERPROPERTY('EngineEdition') = 5
BEGIN
    ALTER ROLE db_owner ADD MEMBER [kewa1000@stud.ek.dk];
    ALTER ROLE db_owner ADD MEMBER [ceha1004@stud.ek.dk];
    ALTER ROLE db_owner ADD MEMBER [jaan1009@stud.ek.dk];
    ALTER ROLE db_owner ADD MEMBER [laal1000@stud.ek.dk];
END
