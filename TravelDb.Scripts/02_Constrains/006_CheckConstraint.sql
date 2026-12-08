-- Hvis begge datoer findes, må slutdatoen ikke være før startdatoen.
ALTER TABLE dbo.Trip
ADD CONSTRAINT CK_Trip_DateRange
CHECK (StartDate IS NULL OR EndDate IS NULL OR EndDate >= StartDate);

-- Review-rating skal være mellem 1 og 6.
ALTER TABLE dbo.Review
ADD CONSTRAINT CK_Review_Stars
CHECK (Stars BETWEEN 1 AND 6);

-- En bruger kan ikke være ven med sig selv.
ALTER TABLE dbo.Friendship
ADD CONSTRAINT CK_Friendship_DifferentUsers
CHECK (UserA_Id <> UserB_Id);

-- En bruger kan ikke sende en invitation til sig selv.
ALTER TABLE dbo.Invite
ADD CONSTRAINT CK_Invite_DifferentUsers
CHECK (Sender_Id <> Receiver_Id);

ALTER TABLE dbo.UserAccount
ADD CONSTRAINT CK_UserAccount_Role
CHECK (Role IN (N'User', N'Admin'));

-- Tillader kun 'INSERT', 'UPDATE', og 'DELETE'.
ALTER TABLE dbo.ReviewAudit
ADD CONSTRAINT CK_ReviewAudit_ActionName
CHECK (ActionName IN ('INSERT', 'UPDATE', 'DELETE'));

-- Brugerens alder ved genereringen skal være mellem 0 og 130 år.
ALTER TABLE dbo.ActivityRecommendation
ADD CONSTRAINT CK_ActivityRecommendation_Age
CHECK (AgeAtGeneration BETWEEN 0 AND 130);

-- AI'ens begrundelse må ikke være tom eller kun indeholde mellemrum.
ALTER TABLE dbo.ActivityRecommendation
ADD CONSTRAINT CK_ActivityRecommendation_Reason
CHECK (LEN(LTRIM(RTRIM(Reason))) > 0);

-- Navnet på den anvendte AI-model skal være udfyldt.
ALTER TABLE dbo.ActivityRecommendation
ADD CONSTRAINT CK_ActivityRecommendation_ModelName
CHECK (LEN(LTRIM(RTRIM(ModelName))) > 0);

-- Promptversionen skal være udfyldt, så genereringens instruktion kan identificeres.
ALTER TABLE dbo.ActivityRecommendation
ADD CONSTRAINT CK_ActivityRecommendation_PromptVersion
CHECK (LEN(LTRIM(RTRIM(PromptVersion))) > 0);