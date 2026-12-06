CREATE TABLE dbo.TripStop (
    City_Id INT,
    Trip_Id INT,
    Position INT NOT NULL DEFAULT 0 CHECK (Position >= 0)
);