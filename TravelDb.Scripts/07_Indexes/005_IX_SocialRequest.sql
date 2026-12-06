CREATE UNIQUE INDEX UX_SocialRequest_Friend ON dbo.SocialRequest(UserLow, UserHigh) WHERE GroupId IS NULL AND Status = 0;
CREATE UNIQUE INDEX UX_SocialRequest_Group ON dbo.SocialRequest(GroupId, ReceiverId) WHERE GroupId IS NOT NULL AND Status = 0;
CREATE INDEX IX_SocialRequest_Receiver ON dbo.SocialRequest(ReceiverId, Status);
