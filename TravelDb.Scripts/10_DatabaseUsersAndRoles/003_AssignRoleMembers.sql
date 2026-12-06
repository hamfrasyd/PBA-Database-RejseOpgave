ALTER ROLE [traveldb_reader] ADD MEMBER [TravelDbRestrictedReader];
ALTER ROLE [traveldb_readonly] ADD MEMBER [TravelDbReadOnly];
ALTER ROLE [traveldb_backend] ADD MEMBER [TravelAppApi];

ALTER ROLE db_owner ADD MEMBER [TravelDbAdmin];

ALTER ROLE db_owner ADD MEMBER [kewa1000@stud.ek.dk];
ALTER ROLE db_owner ADD MEMBER [ceha1004@stud.ek.dk];
ALTER ROLE db_owner ADD MEMBER [jaan1009@stud.ek.dk];
ALTER ROLE db_owner ADD MEMBER [laal1000@stud.ek.dk];
