CREATE TABLE dbo.SocialRequest (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    SenderId INT NOT NULL,
    ReceiverId INT NOT NULL,
    GroupId INT NULL,
    Status TINYINT NOT NULL DEFAULT 0 CHECK (Status IN (0,1,2,4)),
    CreatedAt DATETIME2 NOT NULL,
    RespondedAt DATETIME2 NULL,
    CHECK (SenderId <> ReceiverId),
    UserLow AS (CASE WHEN SenderId < ReceiverId THEN SenderId ELSE ReceiverId END) PERSISTED,
    UserHigh AS (CASE WHEN SenderId > ReceiverId THEN SenderId ELSE ReceiverId END) PERSISTED
);
