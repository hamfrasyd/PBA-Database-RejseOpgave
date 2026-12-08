-- Understøtter hentning af en brugers aktivitetsforslag i en bestemt by.
-- De nyeste forslag vises først, med Id som ekstra sortering ved ens tidspunkter.
CREATE NONCLUSTERED INDEX IX_ActivityRecommendation_User_City_CreatedAt
ON dbo.ActivityRecommendation (
    User_Id,
    City_Id,
    CreatedAtUtc DESC,
    Id DESC
);