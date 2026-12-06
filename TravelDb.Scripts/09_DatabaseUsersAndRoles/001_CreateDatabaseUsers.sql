-- Local Docker and Production. Password users for the API, the admin account, and the two readers.

CREATE USER [TravelDbAdmin] WITH PASSWORD = 'TravelDb!Admin2026';
CREATE USER [TravelAppApi] WITH PASSWORD = 'TravelDb!Api2026';
CREATE USER [TravelDbReadOnly] WITH PASSWORD = 'Cloud!ReadOnly';
CREATE USER [TravelDbRestrictedReader] WITH PASSWORD = 'Cloud!ResReader';

-- Production only. EngineEdition 5 is Azure SQL Database.
-- Local Docker skips this block. FROM EXTERNAL PROVIDER does not exist there.
IF SERVERPROPERTY('EngineEdition') = 5
BEGIN
    CREATE USER [kewa1000@stud.ek.dk] FROM EXTERNAL PROVIDER;
    CREATE USER [ceha1004@stud.ek.dk] FROM EXTERNAL PROVIDER;
    CREATE USER [jaan1009@stud.ek.dk] FROM EXTERNAL PROVIDER;
    CREATE USER [laal1000@stud.ek.dk] FROM EXTERNAL PROVIDER;
END
