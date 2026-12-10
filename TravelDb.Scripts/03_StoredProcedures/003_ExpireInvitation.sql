-- Sletter ubesvarede invitationer, når rejsens startdato er i dag eller tidligere i UTC.

CREATE OR ALTER PROCEDURE dbo.ExpireInvitations
    @AsOfUtc DATETIME2 = NULL,
    @ExpiredCount INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @AsOfUtc IS NULL
        SET @AsOfUtc = SYSUTCDATETIME();

    DECLARE @TomorrowUtc DATE =
        DATEADD(DAY, 1, CONVERT(DATE, @AsOfUtc));

    DELETE invitation
    FROM dbo.Invite AS invitation
    INNER JOIN dbo.Trip AS trip
        ON trip.Id = invitation.Trip_Id
    WHERE invitation.IsAccepted IS NULL
      AND trip.StartDate IS NOT NULL
      AND trip.StartDate < @TomorrowUtc;

    SET @ExpiredCount = @@ROWCOUNT;
END;