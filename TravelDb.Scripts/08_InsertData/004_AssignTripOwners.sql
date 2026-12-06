-- Assign one owner per seeded trip and order its stops.
;WITH Owners AS (SELECT Trip_Id, User_Id, ROW_NUMBER() OVER (PARTITION BY Trip_Id ORDER BY User_Id) AS rn FROM dbo.TripParticipant)
UPDATE p SET Role = 2 FROM dbo.TripParticipant p JOIN Owners o ON o.Trip_Id = p.Trip_Id AND o.User_Id = p.User_Id WHERE o.rn = 1 AND NOT EXISTS (SELECT 1 FROM dbo.TripParticipant existing WHERE existing.Trip_Id = p.Trip_Id AND existing.Role = 2);
;WITH Stops AS (SELECT Trip_Id, City_Id, ROW_NUMBER() OVER (PARTITION BY Trip_Id ORDER BY City_Id) AS rn FROM dbo.TripStop)
UPDATE p SET Position = o.rn FROM dbo.TripStop p JOIN Stops o ON o.Trip_Id = p.Trip_Id AND o.City_Id = p.City_Id;

;WITH Owners AS (SELECT Group_Id, User_Id, ROW_NUMBER() OVER (PARTITION BY Group_Id ORDER BY User_Id) AS rn FROM dbo.GroupMembership)
UPDATE p SET Role = 2 FROM dbo.GroupMembership p JOIN Owners o ON o.Group_Id = p.Group_Id AND o.User_Id = p.User_Id WHERE o.rn = 1 AND NOT EXISTS (SELECT 1 FROM dbo.GroupMembership existing WHERE existing.Group_Id = p.Group_Id AND existing.Role = 2);
