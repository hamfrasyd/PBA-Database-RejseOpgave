-- Internal support can read travel data, but not password hashes or the audit log.

GRANT SELECT ON OBJECT::dbo.Continent TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.Country TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.City TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.Activity TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.Trip TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.[User] TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.Review TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.Post TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.Friendship TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.Achievement TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.Invite TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.TripParticipant TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.TripStop TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.TripActivity TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.EarnedAchievement TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.[Group] TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.GroupMembership TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.GroupTrip TO [traveldb_readonly];

GRANT SELECT ON OBJECT::dbo.vw_DestinationStats TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.vw_UserProfile TO [traveldb_readonly];
GRANT SELECT ON OBJECT::dbo.vw_TripOverview TO [traveldb_readonly];
