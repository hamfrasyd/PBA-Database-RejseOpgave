CREATE TABLE dbo.TripParticipant (
    User_Id INT,
    Trip_Id INT,
    Role TINYINT NOT NULL DEFAULT 0 CHECK (Role BETWEEN 0 AND 2)
);