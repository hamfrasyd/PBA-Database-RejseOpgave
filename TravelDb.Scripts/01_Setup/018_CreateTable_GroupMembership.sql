CREATE TABLE dbo.GroupMembership (
    User_Id INT,
    Group_Id INT,
    Role TINYINT NOT NULL DEFAULT 0 CHECK (Role BETWEEN 0 AND 2)
);