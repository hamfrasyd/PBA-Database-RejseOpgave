-- Contained database users. Replace the admin and API passwords before sharing the database.

CREATE USER [TravelDbAdmin] WITH PASSWORD = 'TravelDb!Admin2026';
CREATE USER [TravelAppApi] WITH PASSWORD = 'TravelDb!Api2026';
CREATE USER [TravelDbReadOnly] WITH PASSWORD = 'Cloud!ReadOnly';
CREATE USER [TravelDbRestrictedReader] WITH PASSWORD = 'Cloud!ResReader';

CREATE USER [kewa1000@stud.ek.dk] FROM EXTERNAL PROVIDER;
CREATE USER [ceha1004@stud.ek.dk] FROM EXTERNAL PROVIDER;
CREATE USER [jaan1009@stud.ek.dk] FROM EXTERNAL PROVIDER;
CREATE USER [laal1000@stud.ek.dk] FROM EXTERNAL PROVIDER;
