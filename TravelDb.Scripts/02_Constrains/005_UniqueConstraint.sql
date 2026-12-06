-- Både (5,10) og (10,5) bliver normaliseret til (5,10), grundet Computed Column.
-- Derfor kan det samme venskab kun gemmes én gang.
ALTER TABLE dbo.Friendship
ADD CONSTRAINT UQ_Friendship_NormalizedUsers
UNIQUE (UserLow_Id, UserHigh_Id);

-- Unik navn for achievement.
ALTER TABLE dbo.Achievement
ADD CONSTRAINT UQ_Achievement_Name
UNIQUE (Name);

ALTER TABLE dbo.UserAccount
ADD CONSTRAINT UQ_UserAccount_NormalizedUserName
UNIQUE (NormalizedUserName);
ALTER TABLE dbo.Review ADD CONSTRAINT UQ_Review_User_Trip UNIQUE (User_Id, Trip_Id);
