CREATE TABLE dbo.UserAccount (
    TravelUserId INT,
    UserName NVARCHAR(128),
    NormalizedUserName NVARCHAR(128),
    PasswordHash NVARCHAR(512),
    Role NVARCHAR(16),
    IsActive BIT
);
