-- Least privilege for the API. No DDL, and no right to rewrite the audit log.

-- Regular Tables
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Continent TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Country TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.City TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Activity TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Trip TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.[User] TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Review TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Post TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Friendship TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Achievement TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Invite TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.TripParticipant TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.TripStop TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.TripActivity TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.EarnedAchievement TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.[Group] TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.GroupMembership TO [traveldb_backend];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.GroupTrip TO [traveldb_backend];

-- UserAccounts,delete not allowed.
GRANT SELECT, INSERT, UPDATE ON OBJECT::dbo.UserAccount TO [traveldb_backend];

-- ReviewAudit, insert only.
GRANT SELECT, INSERT ON OBJECT::dbo.ReviewAudit TO [traveldb_backend];
DENY UPDATE, DELETE ON OBJECT::dbo.ReviewAudit TO [traveldb_backend];

-- Views
GRANT SELECT ON OBJECT::dbo.vw_DestinationStats TO [traveldb_backend];
GRANT SELECT ON OBJECT::dbo.vw_UserProfile TO [traveldb_backend];
GRANT SELECT ON OBJECT::dbo.vw_TripOverview TO [traveldb_backend];

-- Backend kan gemme og hente aktivitetsforslag.
GRANT SELECT, INSERT
ON OBJECT::dbo.ActivityRecommendation
TO [traveldb_backend];