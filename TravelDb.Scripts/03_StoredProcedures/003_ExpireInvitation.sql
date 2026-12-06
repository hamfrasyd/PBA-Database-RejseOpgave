CREATE OR ALTER PROCEDURE dbo.ExpireInvitations
    @AsOfUtc datetime2 = NULL,
    @ExpiredCount int = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @AsOfUtc = COALESCE(@AsOfUtc, SYSUTCDATETIME());
    UPDATE i SET Status = 3 FROM dbo.Invite i JOIN dbo.Trip t ON t.Id = i.Trip_Id
    WHERE i.Status = 0 AND (i.ExpiresAt <= @AsOfUtc OR t.StartDate <= @AsOfUtc OR t.Status <> 0);
    SET @ExpiredCount = @@ROWCOUNT;
END;
