-- Gemmer ét personligt aktivitetsforslag til en bruger i en bestemt by.
-- Indeholder AI'ens begrundelse samt oplysninger om genereringen.
CREATE TABLE dbo.ActivityRecommendation (
    Id INT IDENTITY(1,1),
    User_Id INT,
    City_Id INT,
    Activity_Id INT,
    Reason NVARCHAR(1024),
    AgeAtGeneration INT,
    CreatedAtUtc DATETIME2,
    ModelName NVARCHAR(128),
    PromptVersion NVARCHAR(32)
);