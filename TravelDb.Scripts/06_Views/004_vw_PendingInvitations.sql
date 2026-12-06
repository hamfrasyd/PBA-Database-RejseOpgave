CREATE OR ALTER VIEW dbo.vw_PendingInvitations AS
SELECT i.Id AS InviteId, i.Trip_Id AS TripId, t.StartDate AS TripStartDate,
    sender.FirstName + N' ' + sender.LastName AS SenderName,
    receiver.FirstName + N' ' + receiver.LastName AS ReceiverName,
    i.SendDate, i.ExpiresAt, DATEDIFF(DAY, SYSUTCDATETIME(), i.ExpiresAt) AS DaysUntilExpiry
FROM dbo.Invite i JOIN dbo.Trip t ON i.Trip_Id = t.Id
JOIN dbo.[User] sender ON sender.Id = i.Sender_Id JOIN dbo.[User] receiver ON receiver.Id = i.Receiver_Id
WHERE i.Status = 0 AND i.ExpiresAt > SYSUTCDATETIME() AND (t.StartDate IS NULL OR t.StartDate > SYSUTCDATETIME()) AND t.Status = 0;
