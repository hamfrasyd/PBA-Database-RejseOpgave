-- ReviewId has no foreign key, so the audit row remains after the review is deleted.
CREATE TABLE dbo.ReviewAudit (
    Id BIGINT IDENTITY(1,1),
    ReviewId INT,
    ActionName VARCHAR(6),
    ChangedAtUtc DATETIME2(7),
    LoginName SYSNAME,
    OldStars TINYINT,
    NewStars TINYINT
);
